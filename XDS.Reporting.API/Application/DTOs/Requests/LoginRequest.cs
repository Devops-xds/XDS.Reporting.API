namespace XDS.Reporting.API.Application.DTOs.Requests
{
    // DTOs/Requests/LoginRequest.cs
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    //// DTOs/Requests/CreateUserRequest.cs
    //public class CreateUserRequest
    //{
    //    public string Email { get; set; } = string.Empty;
    //    public string FullName { get; set; } = string.Empty;
    //    public string? Department { get; set; }
    //    public string Role { get; set; } = "User"; // Admin ou User
    //    public string Password { get; set; } = "123456"; // mot de passe par défaut
    //}
}
