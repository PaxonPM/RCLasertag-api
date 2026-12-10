using System.ComponentModel.DataAnnotations;

namespace RCLasertag_api.DTOs
{
    public class SetAvatarDto
    {
        [Required(ErrorMessage = "Vælg et ikon")]
        public string Avatar { get; set; } = "";
    }
}