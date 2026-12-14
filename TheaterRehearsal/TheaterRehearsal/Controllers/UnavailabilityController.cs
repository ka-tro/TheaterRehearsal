using Microsoft.AspNetCore.Mvc;
using TheaterRehearsal.Models;
using TheaterRehearsal.Repositories;
using TheaterRehearsal.ViewModels;

namespace TheaterRehearsal.Controllers
{
    public class UnavailabilityController : Controller
    {
        private readonly IUnavailabilityRepository _unavailabilityRepository;
        private readonly IDirectorRepository _directorRepository;
        private readonly IActorRepository _actorRepository;

        public UnavailabilityController(
            IUnavailabilityRepository unavailabilityRepository,
            IDirectorRepository directorRepository,
            IActorRepository actorRepository)
        {
            _unavailabilityRepository = unavailabilityRepository;
            _directorRepository = directorRepository;
            _actorRepository = actorRepository;
        }

        public async Task<IActionResult> Index()
        {
            var slots = await _unavailabilityRepository.GetAllUnavailableSlotsAsync();
            return View(slots);
        }

        public async Task<IActionResult> Create()
        {
            var model = new UnavailabilityCreateViewModel
            {
                Directors = await _directorRepository.GetAllDirectorsAsync(),
                Actors = await _actorRepository.GetAllActorsAsync()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UnavailabilityCreateViewModel model)
        {
            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(nameof(model.EndTime), "Час завершення має бути пізнішим за початок.");
            }

            if (model.TargetType == "Director" && !model.DirectorId.HasValue)
            {
                ModelState.AddModelError(nameof(model.DirectorId), "Оберіть режисера.");
            }

            if (model.TargetType == "Actor" && !model.ActorId.HasValue)
            {
                ModelState.AddModelError(nameof(model.ActorId), "Оберіть актора.");
            }

            if (!ModelState.IsValid)
            {
                model.Directors = await _directorRepository.GetAllDirectorsAsync();
                model.Actors = await _actorRepository.GetAllActorsAsync();
                return View(model);
            }

            var slot = new UnavailableSlot
            {
                DirectorId = model.TargetType == "Director" ? model.DirectorId : null,
                ActorId = model.TargetType == "Actor" ? model.ActorId : null,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                Reason = model.Reason
            };

            await _unavailabilityRepository.AddAsync(slot);
            TempData["SuccessMessage"] = "Період недоступності зафіксовано.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _unavailabilityRepository.DeleteAsync(id);
            TempData["SuccessMessage"] = "Запис недоступності видалено.";
            return RedirectToAction(nameof(Index));
        }
    }
}