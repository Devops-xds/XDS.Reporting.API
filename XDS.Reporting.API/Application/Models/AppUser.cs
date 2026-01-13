namespace XDS.Reporting.API.Application.Models
{
    // Models/AppUser.cs
    public class AppUser
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        //public string FullName { get; set; } = string.Empty;
        public string? Department { get; set; }
        public string Role { get; set; } = "User"; // Admin ou User
        public string Password { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; }
    }
}
