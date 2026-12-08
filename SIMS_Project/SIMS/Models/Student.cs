namespace SIMS.Models
{
    public class Student
    {
        public int Id { get; set; }

        public string StudentCode { get; set; } = "";

        public string FullName { get; set; } = "";

        public string DateOfBirth { get; set; } = "";

        public string Email { get; set; } = "";

        public string Phone { get; set; } = "";

        public string AcademicRecord { get; set; } = "";

        public int CourseId { get; set; }

        public string Major { get; set; } = "";
    }
}