// Dtos/PlayerJoinDto.cs
namespace MatchmakingAPI.Dtos;

public class PlayerJoinDto
{
    public string Name { get; set; } = "";
    public int MMR { get; set; }
}