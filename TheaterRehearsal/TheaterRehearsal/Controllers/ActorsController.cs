using Microsoft.AspNetCore.Mvc;
using TheaterRehearsal.Models;
using TheaterRehearsal.Repositories;

namespace TheaterRehearsal.Controllers
{
    public class ActorsController : Controller
    {
        private readonly IActorRepository _actorRepository;

        public ActorsController(IActorRepository actorRepository)
        {
            _actorRepository = actorRepository;
        }

        public async Task<IActionResult> Index()
        {
            var actors = await _actorRepository.GetAllActorsAsync();
            return View(actors);
        }

        public IActionResult Create()
        {
            return View(new Actor { IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Actor actor)
        {
            if (!ModelState.IsValid)
            {
                return View(actor);
            }

            await _actorRepository.AddActorAsync(actor);
            TempData["SuccessMessage"] = "Актора успішно додано до трупи.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var actor = await _actorRepository.GetActorByIdAsync(id);
            if (actor == null)
            {
                return NotFound();
            }

            return View(actor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Actor actor)
        {
            if (id != actor.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(actor);
            }

            await _actorRepository.UpdateAsync(actor);
            TempData["SuccessMessage"] = "Дані актора оновлено.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var actor = await _actorRepository.GetActorByIdAsync(id);
            if (actor == null)
            {
                return NotFound();
            }

            return View(actor);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var actor = await _actorRepository.GetActorByIdAsync(id);
            if (actor != null)
            {
                await _actorRepository.DeleteAsync(actor);
                TempData["SuccessMessage"] = "Актора видалено зі списку.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}