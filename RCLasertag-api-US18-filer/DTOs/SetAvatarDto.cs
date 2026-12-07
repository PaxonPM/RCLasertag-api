using System.ComponentModel.DataAnnotations;

namespace RCLasertag_api.DTOs
{
    // Det klienten sender når en spiller skifter profilikon
    public class SetAvatarDto
    {
        [Required(ErrorMessage = "Vælg et ikon")]
        public string Avatar { get; set; } = "";
    }
}
