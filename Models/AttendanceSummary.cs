
namespace SIMS.Models
{
    public class AttendanceSummary
    {
        public int ClassId { get; set; }

        public string StudentCode { get; set; } = "";

        public int TotalSessions { get; set; }

        public int PresentSessions { get; set; }

        public int AbsentSessions { get; set; }

        public int MakeupSessions { get; set; }

        public double AbsencePercentage
        {
            get
            {
                if (TotalSessions <= 0)
                    return 0;

                return (double)AbsentSessions / TotalSessions * 100;
            }
        }

        public bool IsAttendanceFailed
        {
            get
            {
                if (TotalSessions <= 0)
                    return false;

                return AbsentSessions * 100 > TotalSessions * 20;
            }
        }
    }
}
