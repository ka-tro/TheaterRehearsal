using Microsoft.AspNetCore.Mvc;
using TheaterRehearsal.Models;
using TheaterRehearsal.Repositories;

namespace TheaterRehearsal.Controllers
{
    public class DirectorsController : Controller
    {
        private readonly IDirectorRepository _directorRepository;

        public DirectorsController(IDirectorRepository directorRepository)
        {
            _directorRepository = directorRepository;
        }

        public async Task<IActionResult> Index()
        {
            var directors = await _directorRepository.GetAllDirectorsAsync();
            return View(directors);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Director director)
        {
            if (!ModelState.IsValid)
            {
                return View(director);
            }

            await _directorRepository.AddDirectorAsync(director);
            TempData["SuccessMessage"] = "Режисера успішно додано.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var director = await _directorRepository.GetDirectorByIdAsync(id);
            if (director == null)
            {
                return NotFound();
            }

            return View(director);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Director director)
        {
            if (id != director.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(director);
            }

            await _directorRepository.UpdateAsync(director);
            TempData["SuccessMessage"] = "Дані режисера оновлено.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var director = await _directorRepository.GetDirectorByIdAsync(id);
            if (director == null)
            {
                return NotFound();
            }

            return View(director);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var director = await _directorRepository.GetDirectorByIdAsync(id);
            if (director != null)
            {
                await _directorRepository.DeleteAsync(director);
                TempData["SuccessMessage"] = "Режисера видалено.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}