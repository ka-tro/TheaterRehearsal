using TheaterRehearsal.Models;

namespace TheaterRehearsal.Repositories
{
    public interface IDirectorRepository
    {
        Task<List<Director>> GetAllDirectorsAsync();
        Task<Director?> GetDirectorByIdAsync(int id);
        Task<Director> AddDirectorAsync(Director director);
        Task UpdateAsync(Director director);
        Task DeleteAsync(Director director);
        Task DeleteAllAsync();
    }
}
