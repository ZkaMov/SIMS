namespace SIMS.Models
{
    public class AssignmentSubmission
    {
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public string StudentCode { get; set; } = "";
        public string StudentName { get; set; } = "";
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string SubmittedAt { get; set; } = "";
        public string Note { get; set; } = "";
        public string Status { get; set; } = "Submitted";
        public string Score { get; set; } = "";
        public string Feedback { get; set; } = "";
        public string GradedBy { get; set; } = "";
        public string GradedAt { get; set; } = "";
    }
}
