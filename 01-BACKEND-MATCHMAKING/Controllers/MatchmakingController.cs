using System.Data;
using Dapper;
using MatchmakingAPI.Data;
using MatchmakingAPI.Dtos;
using MatchmakingAPI.Helpers;
using MatchmakingAPI.Models;
using Microsoft.AspNetCore.Authorization; // <--- [เพิ่มใหม่]
using Microsoft.AspNetCore.Mvc;

namespace MatchmakingAPI.Controllers;

[Authorize] // <--- [เพิ่มใหม่] บังคับแนบ JWT Token ก่อนเรียก API นี้
[ApiController]
[Route("[controller]")]
public class MatchmakingController : ControllerBase
{
    private readonly DataContextDapper _dapper;
    private readonly BoundedCircularQueue<Player> _queue;
    private readonly MatchmakingHelper _helper;

    public MatchmakingController(
        DataContextDapper dapper,
        BoundedCircularQueue<Player> queue,
        MatchmakingHelper helper)
    {
        _dapper = dapper;
        _queue = queue;
        _helper = helper;
    }

    // 1. ผู้เล่นกดเข้าคิว (เสียบหลัง)
    [HttpPost("JoinQueue")]
    public IActionResult JoinQueue(PlayerJoinDto dto)
    {
        // บันทึกลง SQL แล้วดึงข้อมูลที่เพิ่งสร้างกลับมา
        string sql = @"
            INSERT INTO Players (Name, MMR, Status, QueuedAt)
            OUTPUT INSERTED.PlayerId, INSERTED.Name, INSERTED.MMR, INSERTED.Status, INSERTED.QueuedAt
            VALUES (@Name, @MMR, 'InQueue', GETUTCDATE())";

        var parameters = new DynamicParameters();
        parameters.Add("@Name", dto.Name, DbType.String);
        parameters.Add("@MMR", dto.MMR, DbType.Int32);

        Player newPlayer = _dapper.LoadDataSingleWithParameters<Player>(sql, parameters);

        // พยายามเสียบเข้าคิววงกลม (รับได้สูงสุด 10 คน)
        if (!_queue.TryEnqueue(newPlayer))
        {
            return StatusCode(429, "คิวเต็ม (10/10) กรุณารอสักครู่");
        }

        return Ok(new { Message = "เข้าคิวสำเร็จ", CurrentQueue = $"{_queue.Count}/{_queue.Capacity}", Player = newPlayer });
    }

    // 2. ดึงหน้า 10 คนมาแบ่งฝั่ง (5v5) ให้ MMR เฉลี่ยใกล้เคียงกัน
    [HttpPost("CreateMatch")]
    public IActionResult CreateMatch()
    {
        if (!_queue.TryDequeueMatch(10, out List<Player> matchPlayers))
        {
            return BadRequest($"คนยังไม่ครบ 10 คน (ตอนนี้มี {_queue.Count}/10)");
        }

        // แบ่งฝั่งทีม A และ B
        MatchResultDto result = _helper.SplitBalancedTeams(matchPlayers);

        // อัปเดตสถานะทั้ง 10 คนใน SQL เป็น 'InMatch'
        string updateSql = "UPDATE Players SET Status = 'InMatch' WHERE PlayerId IN @Ids";
        var parameters = new DynamicParameters();
        parameters.Add("@Ids", matchPlayers.Select(p => p.PlayerId).ToArray());
        _dapper.ExecuteSqlWithParameters(updateSql, parameters);

        return Ok(result);
    }
}