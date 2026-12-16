using MatchmakingAPI.Dtos;
using MatchmakingAPI.Models;

namespace MatchmakingAPI.Helpers;

public class MatchmakingHelper
{
    public MatchResultDto SplitBalancedTeams(List<Player> players)
    {
        int teamSize = players.Count / 2;
        var teamA = new List<Player>();
        var teamB = new List<Player>();
        int sumA = 0, sumB = 0;

        // 1. เรียง MMR จากมากไปน้อย (ถ้า MMR เท่ากันให้สุ่มลำดับด้วย Guid)
        var sorted = players
            .OrderByDescending(p => p.MMR)
            .ThenBy(_ => Guid.NewGuid())
            .ToList();

        // 2. หย่อนทีละคนเข้าทีมที่แต้มรวมน้อยกว่า (และยังไม่ครบ teamSize)
        foreach (var player in sorted)
        {
            bool canAddA = teamA.Count < teamSize;
            bool canAddB = teamB.Count < teamSize;

            if (canAddA && (!canAddB || sumA <= sumB))
            {
                teamA.Add(player);
                sumA += player.MMR;
            }
            else
            {
                teamB.Add(player);
                sumB += player.MMR;
            }
        }

        return new MatchResultDto
        {
            TeamA = teamA,
            TeamB = teamB,
            TeamAAvgMmr = Math.Round((double)sumA / teamA.Count, 2),
            TeamBAvgMmr = Math.Round((double)sumB / teamB.Count, 2)
        };
    }
}