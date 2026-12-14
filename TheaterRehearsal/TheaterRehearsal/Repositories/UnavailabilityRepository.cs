using Microsoft.EntityFrameworkCore;
using TheaterRehearsal.Data;
using TheaterRehearsal.Models;

namespace TheaterRehearsal.Repositories
{
    public class UnavailabilityRepository : IUnavailabilityRepository
    {
        private readonly ApplicationDbContext _context;

        public UnavailabilityRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<UnavailableSlot>> GetAllUnavailableSlotsAsync()
        {
            return await _context.UnavailableSlots
                .Include(u => u.Director)
                .Include(u => u.Actor)
                .OrderByDescending(u => u.StartTime)
                .ToListAsync();
        }

        public async Task<List<UnavailableSlot>> GetOverlappingSlotsAsync(DateTime start, DateTime end)
        {
            return await _context.UnavailableSlots
                .Where(u => u.StartTime < end && u.EndTime > start)
                .ToListAsync();
        }

        public async Task AddAsync(UnavailableSlot slot)
        {
            _context.UnavailableSlots.Add(slot);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var slot = await _context.UnavailableSlots.FindAsync(id);
            if (slot != null)
            {
                _context.UnavailableSlots.Remove(slot);
                await _context.SaveChangesAsync();
            }
        }
    }
}