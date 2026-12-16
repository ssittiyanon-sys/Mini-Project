using System.Data;
using System.Security.Cryptography;
using Dapper;
using MatchmakingAPI.Data;
using MatchmakingAPI.Dtos;
using MatchmakingAPI.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MatchmakingAPI.Controllers;

[Authorize]
[ApiController]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly DataContextDapper _dapper;
    private readonly AuthHelper _authHelper;

    public AuthController(DataContextDapper dapper, AuthHelper authHelper)
    {
        _dapper = dapper;
        _authHelper = authHelper;
    }

    [AllowAnonymous]
    [HttpPost("Register")]
    public IActionResult Register(UserForRegistrationDto dto)
    {
        if (dto.Password != dto.PasswordConfirm)
            return BadRequest("Passwords do not match!");

        byte[] passwordSalt = new byte[128 / 8];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            rng.GetNonZeroBytes(passwordSalt);
        }

        byte[] passwordHash = _authHelper.GetPasswordHash(dto.Password, passwordSalt);

        string sql = @"
            INSERT INTO Auth (Email, PasswordHash, PasswordSalt)
            VALUES (@Email, @PasswordHash, @PasswordSalt)";

        var parameters = new DynamicParameters();
        parameters.Add("@Email", dto.Email, DbType.String);
        parameters.Add("@PasswordHash", passwordHash, DbType.Binary);
        parameters.Add("@PasswordSalt", passwordSalt, DbType.Binary);

        if (_dapper.ExecuteSqlWithParameters(sql, parameters))
            return Ok("Registered successfully!");

        return StatusCode(500, "Failed to register user.");
    }

    [AllowAnonymous]
    [HttpPost("Login")]
    public IActionResult Login(UserForLoginDto dto)
    {
        string sql = "SELECT PasswordHash, PasswordSalt FROM Auth WHERE Email = @Email";
        var parameters = new DynamicParameters();
        parameters.Add("@Email", dto.Email, DbType.String);

        UserForLoginConfirmationDto user = _dapper
            .LoadDataSingleWithParameters<UserForLoginConfirmationDto>(sql, parameters);

        byte[] passwordHash = _authHelper.GetPasswordHash(dto.Password, user.PasswordSalt);

        for (int i = 0; i < passwordHash.Length; i++)
        {
            if (passwordHash[i] != user.PasswordHash[i])
                return StatusCode(401, "Incorrect password!");
        }

        return Ok(new Dictionary<string, string>
        {
            { "token", _authHelper.CreateToken(dto.Email) }
        });
    }
}