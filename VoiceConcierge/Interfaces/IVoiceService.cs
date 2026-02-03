using System;
using System.IO;
using System.Threading.Tasks;

namespace VoiceConcierge.Interfaces
{
    public interface IVoiceService
    {
        string ProcessVoiceInput(string input);
        Task<string> ProcessVoiceAudioAsync(Stream audioStream, string? contentType = null);
    }
}