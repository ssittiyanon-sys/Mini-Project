namespace MatchmakingAPI.Models;

public class Player
{
    public int PlayerId { get; set; }
    public string Name { get; set; } = "";
    public int MMR { get; set; }
    public string Status { get; set; } = "InQueue";
    public DateTime QueuedAt { get; set; }
}