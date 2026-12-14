using System.ComponentModel.DataAnnotations;

namespace TheaterRehearsal.Models
{
    public class Director
    {
        public int Id { get; set; }
        [Display(Name = "Ім'я режисера")]
        public string Name { get; set; }
        [Display(Name = "Прізвище режисера")]
        public string Surname { get; set; }

        [Required(ErrorMessage = "Вкажіть електронну пошту")]
        [EmailAddress(ErrorMessage = "Некоректний формат Email")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;
        [Display(Name = "Номер телефону режисера")]
        public string PhoneNumber { get; set; }
    }
}
