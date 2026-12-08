namespace SIMS.Models
{
    public class Course
    {
        public int Id { get; set; }

        public string CourseCode { get; set; } = "";

        public string CourseName { get; set; } = "";

        public string Description { get; set; } = "";

        public int MaxStudents { get; set; }
    }
}