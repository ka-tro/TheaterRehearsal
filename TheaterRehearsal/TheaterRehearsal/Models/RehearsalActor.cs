using System.ComponentModel.DataAnnotations;

namespace TheaterRehearsal.Models
{
    public class RehearsalActor
    {
        public int RehearsalId { get; set; }
        public int ActorId { get; set; }
        public Rehearsal Rehearsal { get; set; }
        public Actor Actor { get; set; }
    }
}
