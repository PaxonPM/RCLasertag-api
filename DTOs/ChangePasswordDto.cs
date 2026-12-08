using System.ComponentModel.DataAnnotations;

namespace RCLasertag_api.DTOs
{
    // PUT api/players/{username}/password
    public class ChangePasswordDto
    {
        [Required(ErrorMessage = "Indtast dit nuværende password")]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "Nyt password er påkrævet")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password skal være mindst 6 tegn")]
        public string NewPassword { get; set; } = "";
    }
}
