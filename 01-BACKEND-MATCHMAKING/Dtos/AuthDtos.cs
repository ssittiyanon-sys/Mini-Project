namespace MatchmakingAPI.Dtos;

public class UserForRegistrationDto
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string PasswordConfirm { get; set; } = "";
}

public class UserForLoginDto
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public class UserForLoginConfirmationDto
{
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
    public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
}