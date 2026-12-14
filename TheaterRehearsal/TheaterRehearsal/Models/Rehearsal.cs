using System.ComponentModel.DataAnnotations;

namespace TheaterRehearsal.Models
{
    public class Rehearsal
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Назва репетиції є обов'язковою")]
        [Display(Name = "Назва репетиції")]
        public string Title { get; set; }
        [Required(ErrorMessage = "Режисер є обов'язковим")]
        [Display(Name = "Режисер")]
        public int DirectorId { get; set; }
        public Director Director { get; set; }
        [Required]
        [Display(Name = "Дата та час початку")]
        public DateTime StartTime { get; set; }
        [Required]
        [Display(Name = "Дата та час закінчення")]
        public DateTime EndTime { get; set; }
        [Display(Name = "Опис")]
        public string Description { get; set; } = string.Empty;
        [Display(Name = "Актори")]
        public SchedulingMode SchedulingMode { get; set; }
        [Display(Name = "Мінімальна кількість акторів")]
        [Range(1, int.MaxValue, ErrorMessage = "Мінімальна кількість акторів повинна бути більше нуля")]
        public int MinimumActorsRequired { get; set; }
        public ICollection<RehearsalActor> RehearsalActors { get; set; } = new List<RehearsalActor>();

    }
}
