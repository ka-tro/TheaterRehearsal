using System.ComponentModel.DataAnnotations;
using TheaterRehearsal.Models;
using TheaterRehearsal.Services;

namespace TheaterRehearsal.ViewModels
{
    public class RehearsalCreateViewModel
    {
        [Required(ErrorMessage = "Вкажіть назву репетиції або вистави")]
        [Display(Name = "Назва репетиції")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Оберіть режисера")]
        [Display(Name = "Режисер-постановник")]
        public int DirectorId { get; set; }

        [Required(ErrorMessage = "Вкажіть час початку")]
        [Display(Name = "Початок")]
        public DateTime StartTime { get; set; } = DateTime.Today.AddDays(1).AddHours(10);

        [Required(ErrorMessage = "Вкажіть час завершення")]
        [Display(Name = "Завершення")]
        public DateTime EndTime { get; set; } = DateTime.Today.AddDays(1).AddHours(12);

        [Display(Name = "Правило явки акторів")]
        public SchedulingMode SchedulingMode { get; set; } = SchedulingMode.Majority;

        [Display(Name = "Мінімальний кворум (осіб)")]
        [Range(1, 100, ErrorMessage = "Кворум має бути не менше 1")]
        public int? MinQuorum { get; set; } = 2;

        [Display(Name = "Тривалість для автопідбору (хв)")]
        public int DurationMinutes { get; set; } = 120;

        public List<int> SelectedActorIds { get; set; } = new();
        public List<ActorCheckboxItem> Actors { get; set; } = new();
        public List<Director> Directors { get; set; } = new();
        public List<SuggestedTimeSlot> SuggestedSlots { get; set; } = new();
    }

    public class ActorCheckboxItem
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }
}