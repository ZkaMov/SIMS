
namespace SIMS.Models
{
    public class DashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalCourses { get; set; }
        public int TotalUsers { get; set; }
        public int NewStudents { get; set; }
        public decimal TotalTuition { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalDebt { get; set; }
        public int UnpaidStudents { get; set; }
    }
}
