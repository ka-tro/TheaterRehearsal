using TheaterRehearsal.Models;
using TheaterRehearsal.Repositories;

namespace TheaterRehearsal.Services
{
    public class RehearsalSchedulerService : IRehearsalSchedulerService
    {
        public const int MinDurationMinutes = 30;
        public const int MaxDurationMinutes = 240;
        public const int MinDirectorBreakMinutes = 30;
        public const int WorkDayStartHour = 9;
        public const int WorkDayEndHour = 21;

        private readonly IRehearsalRepository _rehearsalRepository;
        private readonly IUnavailabilityRepository _unavailabilityRepository;
        private readonly IDirectorRepository _directorRepository;
        private readonly IActorRepository _actorRepository;

        public RehearsalSchedulerService(
            IRehearsalRepository rehearsalRepository,
            IUnavailabilityRepository unavailabilityRepository,
            IDirectorRepository directorRepository,
            IActorRepository actorRepository)
        {
            _rehearsalRepository = rehearsalRepository;
            _unavailabilityRepository = unavailabilityRepository;
            _directorRepository = directorRepository;
            _actorRepository = actorRepository;
        }

        public async Task<SchedulingResult> ValidateSlotAsync(
            int directorId,
            DateTime startTime,
            DateTime endTime,
            List<int> invitedActorIds,
            SchedulingMode mode,
            int? minQuorum = null)
        {
            if (endTime <= startTime)
            {
                return SchedulingResult.Failure("Час завершення репетиції має бути пізнішим за час початку.");
            }

            double durationMinutes = (endTime - startTime).TotalMinutes;
            if (durationMinutes < MinDurationMinutes)
            {
                return SchedulingResult.Failure(
                    $"Мінімальна тривалість репетиції становить {MinDurationMinutes} хв.");
            }

            if (durationMinutes > MaxDurationMinutes)
            {
                return SchedulingResult.Failure(
                    $"Максимальна тривалість репетиції не може перевищувати {MaxDurationMinutes} хв (4 години).");
            }

            if (invitedActorIds == null || invitedActorIds.Count == 0)
            {
                return SchedulingResult.Failure("Оберіть хоча б одного актора для проведення репетиції.");
            }

            var director = await _directorRepository.GetDirectorByIdAsync(directorId);
            if (director == null)
            {
                return SchedulingResult.Failure("Обраного режисера не знайдено в базі даних.");
            }

            var overlappingUnavailabilities = await _unavailabilityRepository
                .GetOverlappingSlotsAsync(startTime, endTime);

            var nearbyRehearsals = await _rehearsalRepository
                .GetOverlappingRehearsalsAsync(
                    startTime.AddMinutes(-MinDirectorBreakMinutes),
                    endTime.AddMinutes(MinDirectorBreakMinutes));

            var directorBusySlot = overlappingUnavailabilities
                .FirstOrDefault(u => u.DirectorId == directorId);
            if (directorBusySlot != null)
            {
                return SchedulingResult.Failure(
                    $"Режисер {director.Surname} {director.Name} недоступний у цей час (причина: {directorBusySlot.Reason}).");
            }

            var directorDirectOverlap = nearbyRehearsals.FirstOrDefault(r =>
                r.DirectorId == directorId &&
                r.StartTime < endTime &&
                r.EndTime > startTime);
            if (directorDirectOverlap != null)
            {
                return SchedulingResult.Failure(
                    $"Режисер {director.Surname} {director.Name} вже проводить іншу репетицію («{directorDirectOverlap.Title}») у цей час.");
            }

            var directorBreakViolation = nearbyRehearsals.FirstOrDefault(r =>
                r.DirectorId == directorId &&
                r.StartTime < endTime.AddMinutes(MinDirectorBreakMinutes) &&
                r.EndTime > startTime.AddMinutes(-MinDirectorBreakMinutes));
            if (directorBreakViolation != null)
            {
                return SchedulingResult.Failure(
                    $"Між репетиціями режисера {director.Surname} {director.Name} має бути перерва щонайменше {MinDirectorBreakMinutes} хв (конфлікт із «{directorBreakViolation.Title}»).");
            }

            var allActors = await _actorRepository.GetAllActorsAsync();
            var distinctInvitedIds = invitedActorIds.Distinct().ToList();
            var invitedActors = allActors.Where(a => distinctInvitedIds.Contains(a.Id)).ToList();

            if (invitedActors.Count == 0)
            {
                return SchedulingResult.Failure("Жодного з обраних акторів не знайдено в базі даних.");
            }

            var directOverlappingRehearsals = nearbyRehearsals
                .Where(r => r.StartTime < endTime && r.EndTime > startTime)
                .ToList();

            var availableActorIds = new List<int>();
            var unavailableActorNames = new List<string>();

            foreach (var actor in invitedActors)
            {
                string actorFullName = $"{actor.Surname} {actor.Name}";

                bool isInactive = !actor.IsActive;
                bool hasUnavailableSlot = overlappingUnavailabilities.Any(u => u.ActorId == actor.Id);
                bool hasOtherRehearsal = directOverlappingRehearsals.Any(r =>
                    r.RehearsalActors.Any(ra => ra.ActorId == actor.Id));

                if (isInactive || hasUnavailableSlot || hasOtherRehearsal)
                {
                    unavailableActorNames.Add(actorFullName);
                }
                else
                {
                    availableActorIds.Add(actor.Id);
                }
            }

            int totalInvited = invitedActors.Count;
            int availableCount = availableActorIds.Count;
            string missingList = unavailableActorNames.Any()
                ? $" Відсутні: {string.Join(", ", unavailableActorNames)}."
                : string.Empty;

            if (mode == SchedulingMode.Majority)
            {
                if (availableCount * 2 <= totalInvited)
                {
                    return SchedulingResult.Failure(
                        $"Недостатньо вільних акторів для правила більшості (> 50%). Доступно: {availableCount} із {totalInvited}.{missingList}");
                }
            }
            else if (mode == SchedulingMode.Quorum)
            {
                int requiredQuorum = minQuorum ?? 1;

                if (requiredQuorum <= 0 || requiredQuorum > totalInvited)
                {
                    return SchedulingResult.Failure(
                        $"Некоректне значення кворуму ({requiredQuorum}). Вкажіть число від 1 до {totalInvited}.");
                }

                if (availableCount < requiredQuorum)
                {
                    return SchedulingResult.Failure(
                        $"Не зібрано мінімальний кворум ({requiredQuorum} акторів). Доступно: {availableCount} із {totalInvited}.{missingList}");
                }
            }

            return SchedulingResult.Success(availableActorIds, unavailableActorNames);
        }

        public async Task<SchedulingResult> ScheduleRehearsalAsync(
            Rehearsal rehearsal,
            List<int> invitedActorIds,
            int? minQuorum = null)
        {
            var validation = await ValidateSlotAsync(
                rehearsal.DirectorId,
                rehearsal.StartTime,
                rehearsal.EndTime,
                invitedActorIds,
                rehearsal.SchedulingMode,
                minQuorum);

            if (!validation.IsSuccess)
            {
                return validation;
            }

            rehearsal.RehearsalActors = validation.AvailableActorIds
                .Select(actorId => new RehearsalActor
                {
                    ActorId = actorId
                })
                .ToList();

            await _rehearsalRepository.AddAsync(rehearsal);
            return validation;
        }

        public async Task<List<SuggestedTimeSlot>> FindOptimalSlotsAsync(
            int directorId,
            DateTime date,
            int durationMinutes,
            List<int> invitedActorIds,
            SchedulingMode mode,
            int? minQuorum = null)
        {
            var suggestions = new List<SuggestedTimeSlot>();

            if (durationMinutes < MinDurationMinutes ||
                durationMinutes > MaxDurationMinutes ||
                invitedActorIds == null ||
                invitedActorIds.Count == 0)
            {
                return suggestions;
            }

            DateTime workDayStart = date.Date.AddHours(WorkDayStartHour);
            DateTime workDayEnd = date.Date.AddHours(WorkDayEndHour);
            int totalInvited = invitedActorIds.Distinct().Count();

            for (DateTime candidateStart = workDayStart;
                 candidateStart.AddMinutes(durationMinutes) <= workDayEnd;
                 candidateStart = candidateStart.AddHours(1))
            {
                DateTime candidateEnd = candidateStart.AddMinutes(durationMinutes);

                var result = await ValidateSlotAsync(
                    directorId,
                    candidateStart,
                    candidateEnd,
                    invitedActorIds,
                    mode,
                    minQuorum);

                if (result.IsSuccess)
                {
                    suggestions.Add(new SuggestedTimeSlot
                    {
                        StartTime = candidateStart,
                        EndTime = candidateEnd,
                        AvailableActorsCount = result.AvailableActorIds.Count,
                        TotalInvitedCount = totalInvited,
                        UnavailableActorNames = result.UnavailableActorNames
                    });
                }
            }

            return suggestions
                .OrderByDescending(s => s.AvailableActorsCount)
                .ThenBy(s => s.StartTime)
                .ToList();
        }
    }
}