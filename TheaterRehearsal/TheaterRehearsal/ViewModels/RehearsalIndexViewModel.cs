using TheaterRehearsal.Models;
namespace TheaterRehearsal.ViewModels
{
    public class RehearsalIndexViewModel
    {
        public List<Rehearsal> Rehearsals { get; set; } = new List<Rehearsal>();
        public List<Director> Directors { get; set; } = new List<Director>();
        public DateTime? FilterDate { get; set; }
        public int? FilterDirectorId { get; set; }
    }
}
