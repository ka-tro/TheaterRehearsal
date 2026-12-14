using TheaterRehearsal.Models;

namespace TheaterRehearsal.Repositories
{
    public interface IUnavailabilityRepository
    {
        Task<List<UnavailableSlot>> GetAllUnavailableSlotsAsync();
        Task<List<UnavailableSlot>> GetOverlappingSlotsAsync(DateTime start, DateTime end);
        Task AddAsync(UnavailableSlot slot);
        Task DeleteAsync(int id);
    }
}
