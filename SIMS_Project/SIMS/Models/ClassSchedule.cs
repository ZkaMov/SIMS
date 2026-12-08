
namespace SIMS.Models
{
    public class ClassSchedule
    {
        public int Id { get; set; }
        public string CourseCode { get; set; } = "";
        public string Subject { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string Lecturer { get; set; } = "";
        public string Room { get; set; } = "";
        public string StudyDate { get; set; } = "";
        public string StartTime { get; set; } = "";
        public string EndTime { get; set; } = "";
        public string Semester { get; set; } = "";
        public string AcademicYear { get; set; } = "";
        public bool RestrictToAssigned { get; set; }
    }
}

