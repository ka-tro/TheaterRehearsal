using Microsoft.AspNetCore.Mvc;
using TheaterRehearsal.Models;
using TheaterRehearsal.Repositories;
using TheaterRehearsal.Services;
using TheaterRehearsal.ViewModels;

namespace TheaterRehearsal.Controllers
{
    public class RehearsalsController : Controller
    {
        private readonly IRehearsalRepository _rehearsalRepository;
        private readonly IDirectorRepository _directorRepository;
        private readonly IActorRepository _actorRepository;
        private readonly IUnavailabilityRepository _unavailabilityRepository;
        private readonly IRehearsalSchedulerService _schedulerService;

        public RehearsalsController(
            IRehearsalRepository rehearsalRepository,
            IDirectorRepository directorRepository,
            IActorRepository actorRepository,
            IUnavailabilityRepository unavailabilityRepository,
            IRehearsalSchedulerService schedulerService)
        {
            _rehearsalRepository = rehearsalRepository;
            _directorRepository = directorRepository;
            _actorRepository = actorRepository;
            _unavailabilityRepository = unavailabilityRepository;
            _schedulerService = schedulerService;
        }

        public async Task<IActionResult> Index(DateTime? date, int? directorId)
        {
            var model = new RehearsalIndexViewModel
            {
                Rehearsals = await _rehearsalRepository.GetAllRehearsalsAsync(date, directorId),
                Directors = await _directorRepository.GetAllDirectorsAsync(),
                FilterDate = date,
                FilterDirectorId = directorId
            };

            return View(model);
        }

        public async Task<IActionResult> Create()
        {
            var model = new RehearsalCreateViewModel();
            await PopulateFormListsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RehearsalCreateViewModel model, string actionType = "save")
        {
            await PopulateFormListsAsync(model);

            if (actionType == "suggest")
            {
                if (model.SelectedActorIds == null || !model.SelectedActorIds.Any())
                {
                    ModelState.AddModelError(string.Empty, "Оберіть акторів, щоб система підібрала вільні години.");
                    return View(model);
                }

                model.SuggestedSlots = await _schedulerService.FindOptimalSlotsAsync(
                    model.DirectorId,
                    model.StartTime.Date,
                    model.DurationMinutes,
                    model.SelectedActorIds,
                    model.SchedulingMode,
                    model.MinQuorum);

                if (!model.SuggestedSlots.Any())
                {
                    ModelState.AddModelError(string.Empty, "На обрану дату не знайдено жодного вікна, яке відповідає правилам явки.");
                }

                return View(model);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var rehearsal = new Rehearsal
            {
                Title = model.Title,
                Description = string.Empty,
                DirectorId = model.DirectorId,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                SchedulingMode = model.SchedulingMode
            };

            var result = await _schedulerService.ScheduleRehearsalAsync(
                rehearsal,
                model.SelectedActorIds,
                model.MinQuorum);

            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Не вдалося запланувати репетицію.");
                return View(model);
            }

            string warningSuffix = result.UnavailableActorNames.Any()
                ? $" (без участі: {string.Join(", ", result.UnavailableActorNames)})"
                : string.Empty;

            TempData["SuccessMessage"] = $"Репетицію «{rehearsal.Title}» успішно призначено{warningSuffix}.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Matrix(DateTime? date)
        {
            DateTime targetDate = (date ?? DateTime.Today).Date;
            DateTime dayStart = targetDate.AddHours(9);
            DateTime dayEnd = targetDate.AddHours(21);

            var directors = await _directorRepository.GetAllDirectorsAsync();
            var actors = (await _actorRepository.GetAllActorsAsync()).Where(a => a.IsActive).ToList();
            var rehearsals = await _rehearsalRepository.GetOverlappingRehearsalsAsync(dayStart, dayEnd);
            var unavailabilities = await _unavailabilityRepository.GetOverlappingSlotsAsync(dayStart, dayEnd);

            var model = new AvailabilityMatrixViewModel
            {
                SelectedDate = targetDate
            };

            foreach (var director in directors)
            {
                var row = new MatrixRowViewModel
                {
                    PersonName = $"{director.Surname} {director.Name}",
                    Position = "Режисер",
                    IsDirector = true
                };

                foreach (int hour in model.Hours)
                {
                    DateTime slotStart = targetDate.AddHours(hour);
                    DateTime slotEnd = slotStart.AddHours(1);

                    var busySlot = unavailabilities.FirstOrDefault(u =>
                        u.DirectorId == director.Id && u.StartTime < slotEnd && u.EndTime > slotStart);
                    var activeRehearsal = rehearsals.FirstOrDefault(r =>
                        r.DirectorId == director.Id && r.StartTime < slotEnd && r.EndTime > slotStart);

                    if (busySlot != null)
                    {
                        row.HourlyStatus[hour] = CellStatus.Unavailable;
                        row.HourlyNotes[hour] = busySlot.Reason;
                    }
                    else if (activeRehearsal != null)
                    {
                        row.HourlyStatus[hour] = CellStatus.Rehearsal;
                        row.HourlyNotes[hour] = activeRehearsal.Title;
                    }
                    else
                    {
                        row.HourlyStatus[hour] = CellStatus.Free;
                        row.HourlyNotes[hour] = "Вільний";
                    }
                }

                model.Rows.Add(row);
            }

            foreach (var actor in actors)
            {
                var row = new MatrixRowViewModel
                {
                    PersonName = $"{actor.Surname} {actor.Name}",
                    Position = actor.Role,
                    IsDirector = false
                };

                foreach (int hour in model.Hours)
                {
                    DateTime slotStart = targetDate.AddHours(hour);
                    DateTime slotEnd = slotStart.AddHours(1);

                    var busySlot = unavailabilities.FirstOrDefault(u =>
                        u.ActorId == actor.Id && u.StartTime < slotEnd && u.EndTime > slotStart);
                    var activeRehearsal = rehearsals.FirstOrDefault(r =>
                        r.RehearsalActors.Any(ra => ra.ActorId == actor.Id) &&
                        r.StartTime < slotEnd && r.EndTime > slotStart);

                    if (busySlot != null)
                    {
                        row.HourlyStatus[hour] = CellStatus.Unavailable;
                        row.HourlyNotes[hour] = busySlot.Reason;
                    }
                    else if (activeRehearsal != null)
                    {
                        row.HourlyStatus[hour] = CellStatus.Rehearsal;
                        row.HourlyNotes[hour] = activeRehearsal.Title;
                    }
                    else
                    {
                        row.HourlyStatus[hour] = CellStatus.Free;
                        row.HourlyNotes[hour] = "Вільний";
                    }
                }

                model.Rows.Add(row);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _rehearsalRepository.DeleteAsync(id);
            TempData["SuccessMessage"] = "Репетицію скасовано.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateFormListsAsync(RehearsalCreateViewModel model)
        {
            model.Directors = await _directorRepository.GetAllDirectorsAsync();
            var activeActors = (await _actorRepository.GetAllActorsAsync())
                .Where(a => a.IsActive)
                .ToList();

            model.Actors = activeActors.Select(a => new ActorCheckboxItem
            {
                Id = a.Id,
                FullName = $"{a.Surname} {a.Name}",
                Role = a.Role,
                IsSelected = model.SelectedActorIds.Contains(a.Id)
            }).ToList();
        }
    }
}