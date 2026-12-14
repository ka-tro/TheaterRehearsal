using System.ComponentModel.DataAnnotations;

namespace TheaterRehearsal.Models
{
    public class Actor
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Ім'я актора є обов'язковим")]
        [Display(Name = "Ім'я актора")]
        public string Name { get; set; }
        [Required(ErrorMessage = "Призвіще актора є обов'язковим")]
        [Display(Name = "Прізвище актора")]
        public string Surname { get; set; } = string.Empty;
        [Required(ErrorMessage = "Роль актора є обов'язковим")]
        [Display(Name = "Роль")]
        public string Role { get; set; }
        [Display(Name = "Активний")]
        public bool IsActive { get; set; }
        public ICollection<RehearsalActor> RehearsalActors { get; set; } = new List<RehearsalActor>();
        public ICollection<UnavailableSlot> UnavailableSlots { get; set; } = new List<UnavailableSlot>();

    }
}
