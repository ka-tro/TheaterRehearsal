using TheaterRehearsal.Models;

namespace TheaterRehearsal.Repositories
{
    public interface IRehearsalRepository
    {
        Task<List<Rehearsal>> GetAllRehearsalsAsync(DateTime? date = null, int? directorId = null);
        Task<Rehearsal?> GetByIdAsync(int id);
        Task<List<Rehearsal>> GetOverlappingRehearsalsAsync(DateTime start, DateTime end);
        Task AddAsync(Rehearsal rehearsal);
        Task DeleteAsync(int id);
    }
}