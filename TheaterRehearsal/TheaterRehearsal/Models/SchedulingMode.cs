using System.ComponentModel.DataAnnotations;

namespace TheaterRehearsal.Models
{
    public enum SchedulingMode
    {
        [Display(Name = "Більшість запрошених акторів (> 50%)")]
        Majority = 0,

        [Display(Name = "Мінімальна кількість (кворум)")]
        Quorum = 1
    }
}