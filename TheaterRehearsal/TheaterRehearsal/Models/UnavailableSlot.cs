using System.ComponentModel.DataAnnotations;

namespace TheaterRehearsal.Models
{
    public class UnavailableSlot
    {
        public int Id { get; set; }
        [Display(Name = "Режисер")]
        public int? DirectorId { get; set; }
        public Director? Director { get; set; }

        [Display(Name = "Актор")]
        public int? ActorId { get; set; }
        public Actor? Actor { get; set; }
        [Required]
        [Display(Name = "Початок недоступного часу")]
        public DateTime StartTime { get; set; }
        [Required]
        [Display(Name = "Кінець недоступного часу")]
        public DateTime EndTime { get; set; }
        [Display(Name = "Причина")]
        public string Reason { get; set; }
    }
}
