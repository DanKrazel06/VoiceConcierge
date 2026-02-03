using System.ComponentModel.DataAnnotations;

namespace VoiceConcierge.DTO
{
    public class VoiceUploadRequest
    {
        [Required]
        public IFormFile File { get; set; } = default!;
    }
}
