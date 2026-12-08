namespace SIMS.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string Role { get; set; } = "";
        public string StudentCode { get; set; } = "";
        public string FullName { get; set; } = "";
        public string DateOfBirth { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Position { get; set; } = "";
        public string Department { get; set; } = "";
        public string TeachingSubject { get; set; } = "";
    }
}
