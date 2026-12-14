using Microsoft.EntityFrameworkCore;
using TheaterRehearsal.Data;
using TheaterRehearsal.Models;

namespace TheaterRehearsal.Repositories
{
    public class RehearsalRepository : IRehearsalRepository
    {
        private readonly ApplicationDbContext _context;

        public RehearsalRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Rehearsal>> GetAllRehearsalsAsync(DateTime? date = null, int? directorId = null)
        {
            var query = _context.Rehearsals
                .Include(r => r.Director)
                .Include(r => r.RehearsalActors)
                    .ThenInclude(ra => ra.Actor)
                .AsQueryable();

            if (date.HasValue)
            {
                query = query.Where(r => r.StartTime.Date == date.Value.Date);
            }

            if (directorId.HasValue && directorId.Value > 0)
            {
                query = query.Where(r => r.DirectorId == directorId.Value);
            }

            return await query
                .OrderBy(r => r.StartTime)
                .ToListAsync();
        }

        public async Task<Rehearsal?> GetByIdAsync(int id)
        {
            return await _context.Rehearsals
                .Include(r => r.Director)
                .Include(r => r.RehearsalActors)
                    .ThenInclude(ra => ra.Actor)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<List<Rehearsal>> GetOverlappingRehearsalsAsync(DateTime start, DateTime end)
        {
            return await _context.Rehearsals
                .Include(r => r.RehearsalActors)
                .Where(r => r.StartTime < end && r.EndTime > start)
                .ToListAsync();
        }

        public async Task AddAsync(Rehearsal rehearsal)
        {
            _context.Rehearsals.Add(rehearsal);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var rehearsal = await _context.Rehearsals.FindAsync(id);
            if (rehearsal != null)
            {
                _context.Rehearsals.Remove(rehearsal);
                await _context.SaveChangesAsync();
            }
        }
    }
}