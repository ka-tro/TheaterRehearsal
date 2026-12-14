using TheaterRehearsal.Models;

namespace TheaterRehearsal.Services
{
    public interface IRehearsalSchedulerService
    {
        Task<SchedulingResult> ValidateSlotAsync(
            int directorId,
            DateTime startTime,
            DateTime endTime,
            List<int> invitedActorIds,
            SchedulingMode mode,
            int? minQuorum = null);

        Task<SchedulingResult> ScheduleRehearsalAsync(
            Rehearsal rehearsal,
            List<int> invitedActorIds,
            int? minQuorum = null);

        Task<List<SuggestedTimeSlot>> FindOptimalSlotsAsync(
            int directorId,
            DateTime date,
            int durationMinutes,
            List<int> invitedActorIds,
            SchedulingMode mode,
            int? minQuorum = null);
    }
}