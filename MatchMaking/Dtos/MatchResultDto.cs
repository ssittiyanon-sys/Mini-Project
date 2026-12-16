// Dtos/MatchResultDto.cs
using MatchmakingAPI.Models;

namespace MatchmakingAPI.Dtos;

public class MatchResultDto
{
    public List<Player> TeamA { get; set; } = new();
    public List<Player> TeamB { get; set; } = new();
    public double TeamAAvgMmr { get; set; }
    public double TeamBAvgMmr { get; set; }
    public double MmrDiff => Math.Abs(TeamAAvgMmr - TeamBAvgMmr);
}