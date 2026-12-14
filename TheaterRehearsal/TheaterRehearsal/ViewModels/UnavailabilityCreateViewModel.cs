using System.ComponentModel.DataAnnotations;
using TheaterRehearsal.Models;

namespace TheaterRehearsal.ViewModels
{
    public class UnavailabilityCreateViewModel
    {
        [Required]
        [Display(Name = "Кого стосується")]
        public string TargetType { get; set; } = "Actor";

        [Display(Name = "Режисер")]
        public int? DirectorId { get; set; }

        [Display(Name = "Актор")]
        public int? ActorId { get; set; }

        [Required(ErrorMessage = "Вкажіть початок періоду")]
        [Display(Name = "Початок")]
        public DateTime StartTime { get; set; } = DateTime.Today.AddDays(1).AddHours(10);

        [Required(ErrorMessage = "Вкажіть завершення періоду")]
        [Display(Name = "Завершення")]
        public DateTime EndTime { get; set; } = DateTime.Today.AddDays(1).AddHours(13);

        [Required(ErrorMessage = "Вкажіть причину відсутності")]
        [Display(Name = "Причина")]
        public string Reason { get; set; } = string.Empty;

        public List<Director> Directors { get; set; } = new();
        public List<Actor> Actors { get; set; } = new();
    }
}