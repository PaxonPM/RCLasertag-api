using System.ComponentModel.DataAnnotations;

namespace RCLasertag_api.DTOs
{
    public class RegisterPlayerDto
    {
        [Required(ErrorMessage = "Brugernavn er påkrævet")]
        [RegularExpression("^[a-zA-Z0-9_-]{3,20}$",
            ErrorMessage = "Brugernavn skal være 3-20 tegn og må kun indeholde bogstaver, tal, _ og -")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Email er påkrævet")]
        [EmailAddress(ErrorMessage = "Ugyldig email")]
        [StringLength(254, ErrorMessage = "Email må højst være 254 tegn")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Password er påkrævet")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password skal være mindst 6 tegn")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Vælg en truck")]
        public string TruckName { get; set; } = "";

        // valgfri, ellers standardikon
        public string? Avatar { get; set; }
    }
}
