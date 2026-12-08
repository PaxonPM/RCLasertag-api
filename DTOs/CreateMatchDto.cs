using System.ComponentModel.DataAnnotations;

namespace RCLasertag_api.DTOs
{
    // Det formularen sender, når man opretter en kamp
    public class CreateMatchDto
    {
        [Required(ErrorMessage = "Skriv dit brugernavn")]
        public string InviterUsername { get; set; } = "";

        [Required(ErrorMessage = "Skriv modstanderens brugernavn")]
        public string OpponentUsername { get; set; } = "";
    }
}
