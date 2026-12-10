using System.ComponentModel.DataAnnotations;

namespace RCLasertag_api.DTOs
{
    public class ChangeUsernameDto
    {
        [Required(ErrorMessage = "Nyt brugernavn er påkrævet")]
        [RegularExpression("^[a-zA-Z0-9_-]{3,20}$",
            ErrorMessage = "Brugernavn skal være 3-20 tegn og må kun indeholde bogstaver, tal, _ og -")]
        public string NewUsername { get; set; } = "";

        [Required(ErrorMessage = "Indtast dit nuværende password")]
        public string CurrentPassword { get; set; } = "";
    }
}
