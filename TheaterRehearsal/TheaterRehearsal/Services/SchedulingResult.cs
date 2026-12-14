namespace TheaterRehearsal.Services
{
    public class SchedulingResult
    {
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public List<int> AvailableActorIds { get; set; } = new List<int>();
        public List<string> UnavailableActorNames { get; set; } = new List<string>();

        public static SchedulingResult Success(
            List<int> availableActorIds,
            List<string>? unavailableActorNames = null)
        {
            return new SchedulingResult
            {
                IsSuccess = true,
                AvailableActorIds = availableActorIds,
                UnavailableActorNames = unavailableActorNames ?? new List<string>()
            };
        }

        public static SchedulingResult Failure(string errorMessage)
        {
            return new SchedulingResult
            {
                IsSuccess = false,
                ErrorMessage = errorMessage
            };
        }
    }

    public class SuggestedTimeSlot
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int AvailableActorsCount { get; set; }
        public int TotalInvitedCount { get; set; }
        public bool IsFullCast => AvailableActorsCount == TotalInvitedCount;
        public List<string> UnavailableActorNames { get; set; } = new List<string>();
    }
}