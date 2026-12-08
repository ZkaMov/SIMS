namespace SIMS.Models
{
    public class Assignment
    {
        public int Id { get; set; }
        public int ClassId { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string DueDate { get; set; } = "";
        public string CreatedBy { get; set; } = "";
        public string CreatedAt { get; set; } = "";
        public string AttachmentName { get; set; } = "";
        public string AttachmentPath { get; set; } = "";
    }
}
