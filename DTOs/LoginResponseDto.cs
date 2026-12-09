namespace RCLasertag_api.DTOs
{
    // Svar på login. Email er med her (men ikke i den offentlige profil),
    // da det kun er spilleren selv der får dette svar.
    public class LoginResponseDto
    {
        public string Token { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";

        // Frontenden bruger den til at vise administrator-knapper. API'et tjekker selv på hvert kald.
        public bool IsAdmin { get; set; }
    }
}
