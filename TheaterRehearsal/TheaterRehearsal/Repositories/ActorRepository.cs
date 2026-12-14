using TheaterRehearsal.Data;
using TheaterRehearsal.Models;
using Microsoft.EntityFrameworkCore;
namespace TheaterRehearsal.Repositories
{
    public class ActorRepository:IActorRepository
    {
        private readonly ApplicationDbContext _context;
        public ActorRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<Actor> AddActorAsync(Actor actor)
        {
            _context.Actors.Add(actor);
            await _context.SaveChangesAsync();
            return actor;
        }

        public async Task DeleteAllAsync()
        {
            var allActors = await _context.Actors.ToListAsync();
            _context.Actors.RemoveRange(allActors);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Actor actor)
        {
            _context.Actors.Remove(actor);
            await _context.SaveChangesAsync();
        }

        public async Task<Actor> GetActorByIdAsync(int id)
        {
            return await _context.Actors.FindAsync(id);
        }

        public async Task<List<Actor>> GetAllActorsAsync()
        {
            return await _context.Actors
                .OrderBy(a => a.Surname)
                .ThenBy(a => a.Name)
                .ToListAsync();
        }

        public async Task UpdateAsync(Actor actor)
        {
            _context.Actors.Update(actor);
            await _context.SaveChangesAsync();
        }
    }
}
