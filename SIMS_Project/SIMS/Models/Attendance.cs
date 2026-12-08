
namespace SIMS.Models
{
    public class Attendance
    {
        public int Id { get; set; }

        public int ClassId { get; set; }

        public string StudentCode { get; set; } = "";

        public string StudyDate { get; set; } = "";

        public string Status { get; set; } = "Present";

        public string Note { get; set; } = "";

        public string RecordedBy { get; set; } = "";

        public string RecordedAt { get; set; } = "";

        public bool IsMakeup { get; set; } = false;

        public int OriginalAttendanceId { get; set; } = 0;

        public bool IsApproved { get; set; } = false;

        public string ApprovedBy { get; set; } = "";

        public string ApprovedAt { get; set; } = "";
    }
}
