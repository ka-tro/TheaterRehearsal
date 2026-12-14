using TheaterRehearsal.Models;

namespace TheaterRehearsal.Repositories
{
    public interface IActorRepository
    {
        Task<List<Actor>> GetAllActorsAsync();
        Task<Actor?> GetActorByIdAsync(int id);
        Task<Actor> AddActorAsync(Actor actor);
        Task UpdateAsync(Actor actor);
        Task DeleteAsync(Actor actor);
        Task DeleteAllAsync();
    }
}