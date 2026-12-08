
namespace SIMS.Models
{
    public class Grade
    {
        public int Id { get; set; }

        public string StudentCode { get; set; } = "";

        public string StudentName { get; set; } = "";

        public string CourseCode { get; set; } = "";

        public string Subject { get; set; } = "";

        public string Semester { get; set; } = "";

        public string AcademicYear { get; set; } = "";

        // Grade components
        public double AssignmentGrade { get; set; }

        public double ExamGrade { get; set; }

        public double FinalGrade { get; set; }

        // Compatibility with CsvService
        public double AssignmentScore
        {
            get => AssignmentGrade;
            set => AssignmentGrade = value;
        }

        public double MidtermScore
        {
            get => ExamGrade;
            set => ExamGrade = value;
        }

        public double FinalScore
        {
            get => FinalGrade;
            set => FinalGrade = value;
        }

        // Overall result
        public double TotalScore =>
            Math.Round(
                AssignmentGrade * 0.2 +
                ExamGrade * 0.3 +
                FinalGrade * 0.5, 2);

        // Writable because existing code assigns this property
        public string Result { get; set; } = "";
    }
}
