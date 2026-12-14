namespace TheaterRehearsal.ViewModels
{
    public class AvailabilityMatrixViewModel
    {
        public DateTime SelectedDate { get; set; } = DateTime.Today;
        public List<int> Hours { get; set; } = Enumerable.Range(9, 12).ToList();
        public List<MatrixRowViewModel> Rows { get; set; } = new();
    }

    public class MatrixRowViewModel
    {
        public string PersonName { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public bool IsDirector { get; set; }
        public Dictionary<int, CellStatus> HourlyStatus { get; set; } = new();
        public Dictionary<int, string> HourlyNotes { get; set; } = new();
    }

    public enum CellStatus
    {
        Free,
        Rehearsal,
        Unavailable
    }
}