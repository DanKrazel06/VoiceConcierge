using Microsoft.AspNetCore.Mvc;
using VoiceConcierge.DTO;
using VoiceConcierge.Interfaces;

namespace VoiceConcierge.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VoiceController : ControllerBase
    {
        private readonly IVoiceService _voiceService;
        private readonly IFAQService _faqService;

        public VoiceController(IVoiceService voiceService, IFAQService faqService)
        {
            _voiceService = voiceService;
            _faqService = faqService;
        }

        // POST api/voice/upload
        // Accepts multipart/form-data with a file field named "file"
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Upload([FromForm] VoiceUploadRequest request)
        {
            var ext = Path.GetExtension(request.File.FileName).ToLowerInvariant();
            var allowedExt = new[] { ".wav", ".mp3", ".m4a", ".aac", ".ogg", ".flac", ".webm" };

            if (!allowedExt.Contains(ext))
            {
                return BadRequest("Invalid file extension");
            }

            if (request.File == null || request.File.Length == 0)
                return BadRequest("No file uploaded");

            using var stream = request.File.OpenReadStream();
            var result = await _voiceService.ProcessVoiceAudioAsync(stream, request.File.ContentType);

            return Ok(new { result });
        }

        // POST api/voice/raw
        // Accepts raw audio bytes in the request body (application/octet-stream or specific audio/*)
        [HttpPost("raw")]
        public async Task<IActionResult> UploadRaw()
        {
            if (Request.ContentLength == null || Request.ContentLength == 0)
                return BadRequest("Empty request body.");

            using var ms = new MemoryStream();
            await Request.Body.CopyToAsync(ms);
            ms.Position = 0;
            var result = await _voiceService.ProcessVoiceAudioAsync(ms, Request.ContentType);
            return Ok(new { result });
        }
    }
}