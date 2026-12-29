using System;

namespace NOVA.RobloxFusion.Models
{
    public class LaunchHistoryEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string ProfileId { get; set; } = string.Empty;
        public string ProfileName { get; set; } = string.Empty;
        public DateTime LaunchTime { get; set; } = DateTime.UtcNow;
        public bool Success { get; set; }
        public string? Message { get; set; }
    }
}
