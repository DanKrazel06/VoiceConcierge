using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using NAudio.Wave;
using NAudio.MediaFoundation;
using VoiceConcierge.Interfaces;

namespace VoiceConcierge.Services
{
    public class PythonVoiceService : IVoiceService, IDisposable
    {
        private readonly string _pythonPath;
        private readonly string _scriptPath;
        private readonly string _engine;
        private bool _disposed;

        public PythonVoiceService(IConfiguration config, IWebHostEnvironment env)
        {
            _pythonPath = config.GetValue<string>("VoiceConcierge:PythonPath") ?? "python";
            var scriptRelative = config.GetValue<string>("VoiceConcierge:PythonScript") ?? "VoiceConcierge.py";
            _scriptPath = Path.Combine(env.ContentRootPath, scriptRelative);

            // Engine can be "whisper", "vosk", etc. Also set via VC_ENGINE env for the python process.
            _engine = config.GetValue<string>("VoiceConcierge:Engine")?.Trim().ToLower() ?? "whisper";

            // Initialize Media Foundation for NAudio if available (no-op on platforms where not supported).
            try
            {
                MediaFoundationApi.Startup();
            }
            catch
            {
                // ignore; conversion attempt will surface if not supported
            }
        }

        public string ProcessVoiceInput(string input)
        {
            // fallback synchronous text processing
            return $"[PythonVoiceService] Text processing not implemented, input: {input}";
        }

        public async Task<string> ProcessVoiceAudioAsync(Stream audioStream, string? contentType = null)
        {
            if (!File.Exists(_scriptPath))
            {
                return $"[PythonVoiceService] Script not found: {_scriptPath}";
            }

            var tmpBase = Path.Combine(Path.GetTempPath(), $"voice_{Guid.NewGuid():N}");
            var tmpInput = tmpBase + ".bin";
            var tmpWav = tmpBase + ".wav";
            var finalFileToPass = tmpInput;

            try
            {
                // Save incoming audio to temp file
                using (var fs = File.Create(tmpInput))
                {
                    await audioStream.CopyToAsync(fs);
                }

                // Quick WAV detection by header or content-type hint
                var isWav = false;
                try
                {
                    if (!string.IsNullOrWhiteSpace(contentType))
                    {
                        var ct = contentType.ToLowerInvariant();
                        if (ct.Contains("wav") || ct.Contains("wave") || ct.Contains("audio/x-wav"))
                            isWav = true;
                    }

                    if (!isWav)
                    {
                        using (var fs = File.OpenRead(tmpInput))
                        {
                            if (fs.Length >= 12)
                            {
                                var header = new byte[12];
                                await fs.ReadAsync(header, 0, header.Length);
                                if (header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F'
                                    && header[8] == (byte)'W' && header[9] == (byte)'A' && header[10] == (byte)'V' && header[11] == (byte)'E')
                                {
                                    isWav = true;
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // ignore detection failures
                    isWav = false;
                }

                if (isWav)
                {
                    // Move input to .wav so Python won't attempt conversion
                    File.Move(tmpInput, tmpWav);
                    finalFileToPass = tmpWav;
                }
                else
                {
                    // Try to convert using NAudio + MediaFoundation (no ffmpeg)
                    try
                    {
                        // MediaFoundationReader expects a filename; convert to WAV 16k mono PCM16
                        using (var reader = new MediaFoundationReader(tmpInput))
                        {
                            var targetFormat = new WaveFormat(16000, 16, 1);
                            using (var resampler = new MediaFoundationResampler(reader, targetFormat))
                            {
                                resampler.ResamplerQuality = 60;
                                WaveFileWriter.CreateWaveFile(tmpWav, resampler);
                            }
                        }

                        finalFileToPass = tmpWav;
                    }
                    catch (Exception ex)
                    {
                        // If .NET conversion fails, return an informative error so caller can decide to install ffmpeg
                        return $"[PythonVoiceService] .NET conversion failed: {ex.Message}. " +
                               "Either install ffmpeg (used by the Python script) or ensure Media Foundation is available and NAudio is installed.";
                    }
                }

                // Pass engine both as a command-line argument and as an environment variable for the script
                var args = $"\"{_scriptPath}\" \"{finalFileToPass}\" \"{_engine}\"";
                var psi = new ProcessStartInfo(_pythonPath, args)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                try
                {
                    psi.Environment["VC_ENGINE"] = _engine;
                }
                catch
                {
                    // ignore if unavailable
                }

                using var proc = Process.Start(psi);
                if (proc == null)
                    return "[PythonVoiceService] Failed to start python process.";

                var stdOutTask = proc.StandardOutput.ReadToEndAsync();
                var stdErrTask = proc.StandardError.ReadToEndAsync();

                var waitTask = proc.WaitForExitAsync();
                var completed = await Task.WhenAny(waitTask, Task.Delay(TimeSpan.FromSeconds(60)));
                if (completed != waitTask)
                {
                    try { proc.Kill(); } catch { }
                    return "[PythonVoiceService] Python process timed out.";
                }

                var output = await stdOutTask;
                var error = await stdErrTask;

                if (!string.IsNullOrWhiteSpace(error))
                    return $"[PythonVoiceService] Error: {error.Trim()}";

                return output?.Trim() ?? string.Empty;
            }
            catch (Exception ex)
            {
                return $"[PythonVoiceService] Exception: {ex.Message}";
            }
            finally
            {
                // cleanup temporary files
                try { if (File.Exists(tmpInput)) File.Delete(tmpInput); } catch { }
                try { if (File.Exists(tmpWav)) File.Delete(tmpWav); } catch { }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { MediaFoundationApi.Shutdown(); } catch { }
        }
    }
}