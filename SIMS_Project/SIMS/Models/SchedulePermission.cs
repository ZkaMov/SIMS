namespace SIMS.Models
{
    public class SchedulePermission
    {
        public int Id { get; set; }

        public int ScheduleId { get; set; }

        public string StudentCode { get; set; } = "";

        public string GrantedBy { get; set; } = "";

        public string GrantedAt { get; set; } = "";
    }
}
