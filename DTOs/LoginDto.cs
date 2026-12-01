using System.ComponentModel.DataAnnotations;

namespace RCLasertag_api.DTOs
{
    // Det klienten sender ved login
    public class LoginDto
    {
        [Required(ErrorMessage = "Brugernavn er påkrævet")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Adgangskode er påkrævet")]
        public string Password { get; set; } = "";
    }
}
