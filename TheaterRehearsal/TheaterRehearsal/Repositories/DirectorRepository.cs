using Microsoft.EntityFrameworkCore;
using TheaterRehearsal.Data;
using TheaterRehearsal.Models;

namespace TheaterRehearsal.Repositories
{
    public class DirectorRepository : IDirectorRepository
    {
        private readonly ApplicationDbContext _context;

        public DirectorRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Director>> GetAllDirectorsAsync()
        {
            return await _context.Directors
                .OrderBy(d => d.Surname)
                .ThenBy(d => d.Name)
                .ToListAsync();
        }

        public async Task<Director?> GetDirectorByIdAsync(int id)
        {
            return await _context.Directors.FindAsync(id);
        }

        public async Task<Director> AddDirectorAsync(Director director)
        {
            _context.Directors.Add(director);
            await _context.SaveChangesAsync();
            return director;
        }

        public async Task UpdateAsync(Director director)
        {
            _context.Directors.Update(director);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Director director)
        {
            _context.Directors.Remove(director);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAllAsync()
        {
            var allDirectors = await _context.Directors.ToListAsync();
            _context.Directors.RemoveRange(allDirectors);
            await _context.SaveChangesAsync();
        }
    }
}