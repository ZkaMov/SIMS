
namespace SIMS.Models
{
    public class ClassRoom
    {
        public int Id { get; set; }

        public string ClassCode { get; set; } = "";

        public string ClassName { get; set; } = "";

        public int CourseId { get; set; }

        public string TeacherUsername { get; set; } = "";

        public string Semester { get; set; } = "";

        public string AcademicYear { get; set; } = "";

        public int MaxStudents { get; set; } = 40;

        public string Description { get; set; } = "";
    }
}
