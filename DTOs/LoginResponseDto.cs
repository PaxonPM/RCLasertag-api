namespace RCLasertag_api.DTOs
{
    public class LoginResponseDto
    {
        public string Token { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";

        // Frontenden bruger den til at vise administrator-knapper. API'et tjekker selv på hvert kald.
        public bool IsAdmin { get; set; }
    }
}
