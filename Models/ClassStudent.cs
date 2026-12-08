
namespace SIMS.Models
{
    public class ClassStudent
    {
        public int Id { get; set; }

        public int ClassId { get; set; }

        public string StudentCode { get; set; } = "";

        public string EnrolledDate { get; set; } = "";

        public string Status { get; set; } = "Active";
    }
}
