using System;
using System.IO;
using System.Threading.Tasks;
using VoiceConcierge.Interfaces;

namespace VoiceConcierge.Services
{
    public class VoiceService : IVoiceService
    {
        public VoiceService() { }
        public VoiceService(string name) { }

        // Text-based placeholder
        public string ProcessVoiceInput(string input)
        {
            return $"Processed voice input: {input}";
        }

        // Simple placeholder implementation for audio input.
        public async Task<string> ProcessVoiceAudioAsync(Stream audioStream, string? contentType = null)
        {
            if (audioStream == null) throw new ArgumentNullException(nameof(audioStream));

            var tmpFile = Path.Combine(Path.GetTempPath(), $"voice_{Guid.NewGuid():N}.bin");
            try
            {
                using (var fs = File.Create(tmpFile))
                {
                    await audioStream.CopyToAsync(fs);
                }

                var fileInfo = new FileInfo(tmpFile);
                return $"[VoiceService] Received audio ({contentType ?? "unknown"}), saved as {fileInfo.Name}, size: {fileInfo.Length} bytes";
            }
            finally
            {
                try { if (File.Exists(tmpFile)) File.Delete(tmpFile); } catch { /* swallow cleanup errors */ }
            }
        }
    }
}