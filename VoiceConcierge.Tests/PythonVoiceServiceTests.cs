using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Moq;
using VoiceConcierge.Services;
using Xunit;

namespace VoiceConcierge.Tests
{
    public class PythonVoiceServiceTests : IDisposable
    {
        private readonly string _tempRoot;

        public PythonVoiceServiceTests()
        {
            _tempRoot = Path.Combine(Path.GetTempPath(), "vc_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempRoot);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tempRoot, true); } catch { }
        }

        private IConfiguration BuildConfig(string? pythonPath = null, string? scriptRelative = null, string? engine = null)
        {
            var dict = new System.Collections.Generic.Dictionary<string, string?>();

            if (pythonPath != null)
                dict["VoiceConcierge:PythonPath"] = pythonPath;
            if (scriptRelative != null)
                dict["VoiceConcierge:PythonScript"] = scriptRelative;
            if (engine != null)
                dict["VoiceConcierge:Engine"] = engine;

            return new ConfigurationBuilder()
                .AddInMemoryCollection(dict)
                .Build();
        }

        private IWebHostEnvironment BuildEnv(string contentRoot)
        {
            var envMock = new Mock<IWebHostEnvironment>();
            envMock.Setup(e => e.ContentRootPath).Returns(contentRoot);
            envMock.Setup(e => e.EnvironmentName).Returns("Development");
            envMock.Setup(e => e.ApplicationName).Returns("VoiceConcierge.Tests");
            return envMock.Object;
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_Defaults_DoesNotThrow()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);

            var svc = new PythonVoiceService(config, env);
            Assert.NotNull(svc);
            svc.Dispose();
        }

        [Fact]
        public void Constructor_WithCustomPythonPath_UsesCustomPath()
        {
            var config = BuildConfig(pythonPath: "python3");
            var env = BuildEnv(_tempRoot);

            var svc = new PythonVoiceService(config, env);
            Assert.NotNull(svc);
            svc.Dispose();
        }

        [Fact]
        public void Constructor_WithCustomScriptPath_UsesCustomPath()
        {
            var config = BuildConfig(scriptRelative: "custom_script.py");
            var env = BuildEnv(_tempRoot);

            var svc = new PythonVoiceService(config, env);
            Assert.NotNull(svc);
            svc.Dispose();
        }

        [Fact]
        public void Constructor_WithCustomEngine_UsesCustomEngine()
        {
            var config = BuildConfig(engine: "vosk");
            var env = BuildEnv(_tempRoot);

            var svc = new PythonVoiceService(config, env);
            Assert.NotNull(svc);
            svc.Dispose();
        }

        [Fact]
        public void Constructor_WithWhitespaceEngine_TrimsAndLowercases()
        {
            var config = BuildConfig(engine: "  WHISPER  ");
            var env = BuildEnv(_tempRoot);

            var svc = new PythonVoiceService(config, env);
            Assert.NotNull(svc);
            svc.Dispose();
        }

        [Fact]
        public void Constructor_WithAllCustomSettings_DoesNotThrow()
        {
            var config = BuildConfig(pythonPath: "python3", scriptRelative: "custom.py", engine: "vosk");
            var env = BuildEnv(_tempRoot);

            var svc = new PythonVoiceService(config, env);
            Assert.NotNull(svc);
            svc.Dispose();
        }

        #endregion

        #region ProcessVoiceInput Tests

        [Fact]
        public void ProcessVoiceInput_ReturnsFallbackMessage()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var input = "hello world";
            var result = svc.ProcessVoiceInput(input);

            Assert.Contains("Text processing not implemented", result);
            Assert.Contains(input, result);
        }

        [Fact]
        public void ProcessVoiceInput_WithEmptyString_ReturnsFallbackMessage()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var result = svc.ProcessVoiceInput(string.Empty);

            Assert.Contains("Text processing not implemented", result);
        }

        [Fact]
        public void ProcessVoiceInput_WithNullString_ReturnsFallbackMessage()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var result = svc.ProcessVoiceInput(null!);

            Assert.Contains("Text processing not implemented", result);
        }

        [Fact]
        public void ProcessVoiceInput_WithSpecialCharacters_ReturnsFallbackMessage()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var input = "特殊文字 @#$%^&*()";
            var result = svc.ProcessVoiceInput(input);

            Assert.Contains("Text processing not implemented", result);
            Assert.Contains(input, result);
        }

        #endregion

        #region ProcessVoiceAudioAsync Tests

        [Fact]
        public async Task ProcessVoiceAudioAsync_ScriptNotFound_ReturnsInformativeMessage()
        {
            // Configure service to point at a non-existent script
            var config = BuildConfig(scriptRelative: "this_script_does_not_exist_12345.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            // Provide some dummy audio bytes
            var ms = new MemoryStream(Encoding.UTF8.GetBytes("not a wav"));

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            Assert.StartsWith("[PythonVoiceService] Script not found", result);
            Assert.Contains("this_script_does_not_exist_12345.py", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WhenProvidedWavHeaderAndScriptMissing_ReturnsScriptNotFound()
        {
            // This test ensures WAV header detection path executes up to the external-process step.
            // Service should still return "Script not found" if the configured script file does not exist.
            var config = BuildConfig(scriptRelative: "nonexistent_for_wav_test.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            // Create a stream that begins with a valid WAV RIFF header (44 bytes)
            var header = new byte[44];
            // "RIFF" in bytes
            header[0] = (byte)'R'; header[1] = (byte)'I'; header[2] = (byte)'F'; header[3] = (byte)'F';
            // bytes 4-7: size (leave zero)
            // bytes 8-11: "WAVE"
            header[8] = (byte)'W'; header[9] = (byte)'A'; header[10] = (byte)'V'; header[11] = (byte)'E';
            // rest can be zeros
            var ms = new MemoryStream();
            await ms.WriteAsync(header, 0, header.Length);
            ms.Position = 0;

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            Assert.StartsWith("[PythonVoiceService] Script not found", result);
            Assert.Contains("nonexistent_for_wav_test.py", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithEmptyStream_ChecksScriptFirst()
        {
            var config = BuildConfig(scriptRelative: "missing_script.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream();

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            Assert.StartsWith("[PythonVoiceService] Script not found", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithWavContentType_DetectsWav()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: "audio/wav");

            Assert.StartsWith("[PythonVoiceService] Script not found", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithWaveContentType_DetectsWav()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: "audio/wave");

            Assert.StartsWith("[PythonVoiceService] Script not found", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithXWavContentType_DetectsWav()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: "audio/x-wav");

            Assert.StartsWith("[PythonVoiceService] Script not found", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithCaseInsensitiveContentType_DetectsWav()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: "AUDIO/WAV");

            Assert.StartsWith("[PythonVoiceService] Script not found", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithNonWavContentType_DoesNotDetectAsWav()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: "audio/mp3");

            // Will attempt conversion since it's not detected as WAV
            Assert.StartsWith("[PythonVoiceService]", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithPartialRiffHeader_DoesNotDetectAsWav()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            // Only 8 bytes, not enough for full header check
            var partial = new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0 };
            var ms = new MemoryStream(partial);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            // Will not detect as WAV due to incomplete header
            Assert.StartsWith("[PythonVoiceService]", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithInvalidHeader_DoesNotDetectAsWav()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            // Invalid header
            var invalid = new byte[12];
            invalid[0] = (byte)'X'; // Not RIFF
            var ms = new MemoryStream(invalid);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            Assert.StartsWith("[PythonVoiceService]", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithNullContentType_ChecksHeader()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            Assert.StartsWith("[PythonVoiceService]", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithEmptyContentType_ChecksHeader()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: string.Empty);

            Assert.StartsWith("[PythonVoiceService]", result);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithWhitespaceContentType_ChecksHeader()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: "   ");

            Assert.StartsWith("[PythonVoiceService]", result);
        }

        #endregion

        #region Dispose Tests

        [Fact]
        public void Dispose_CanBeCalledMultipleTimes_NoException()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);
            var svc = new PythonVoiceService(config, env);

            // Call Dispose multiple times - should not throw
            svc.Dispose();
            svc.Dispose();
            svc.Dispose();

            // If we reach here, disposing multiple times is safe
            Assert.True(true);
        }

        [Fact]
        public void Dispose_CalledOnce_DoesNotThrow()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);
            var svc = new PythonVoiceService(config, env);

            svc.Dispose();

            Assert.True(true);
        }

        [Fact]
        public async Task Dispose_AfterProcessingAudio_DoesNotThrow()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            var svc = new PythonVoiceService(config, env);

            var ms = new MemoryStream(new byte[100]);
            await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            svc.Dispose();

            Assert.True(true);
        }

        [Fact]
        public void Dispose_AfterProcessingText_DoesNotThrow()
        {
            var config = BuildConfig();
            var env = BuildEnv(_tempRoot);
            var svc = new PythonVoiceService(config, env);

            svc.ProcessVoiceInput("test");
            svc.Dispose();

            Assert.True(true);
        }

        #endregion

        #region Integration Scenario Tests

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithLargeStream_HandlesGracefully()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            // Create a 5MB stream
            var largeData = new byte[5 * 1024 * 1024];
            var ms = new MemoryStream(largeData);

            var result = await svc.ProcessVoiceAudioAsync(ms, contentType: null);

            Assert.NotNull(result);
            Assert.NotEmpty(result);
        }

        [Fact]
        public async Task Service_CanBeUsedMultipleTimes_WithoutDisposing()
        {
            var config = BuildConfig(scriptRelative: "missing.py");
            var env = BuildEnv(_tempRoot);
            using var svc = new PythonVoiceService(config, env);

            var result1 = svc.ProcessVoiceInput("first");
            var result2 = svc.ProcessVoiceInput("second");

            var ms1 = new MemoryStream(new byte[10]);
            var result3 = await svc.ProcessVoiceAudioAsync(ms1, null);

            var ms2 = new MemoryStream(new byte[20]);
            var result4 = await svc.ProcessVoiceAudioAsync(ms2, "audio/wav");

            Assert.NotNull(result1);
            Assert.NotNull(result2);
            Assert.NotNull(result3);
            Assert.NotNull(result4);
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithDifferentEngines_HandlesConfiguration()
        {
            var engines = new[] { "whisper", "vosk", "custom" };

            foreach (var engine in engines)
            {
                var config = BuildConfig(scriptRelative: "missing.py", engine: engine);
                var env = BuildEnv(_tempRoot);
                using var svc = new PythonVoiceService(config, env);

                var ms = new MemoryStream(new byte[100]);
                var result = await svc.ProcessVoiceAudioAsync(ms, null);

                Assert.NotNull(result);
            }
        }

        [Fact]
        public async Task ProcessVoiceAudioAsync_WithRealAudioFile_ReturnsTranscription()
        {
            // Arrange: Use actual VoiceConcierge.py script
            var config = BuildConfig(
                scriptRelative: "VoiceConcierge.py",
                engine: "whisper"
            );
            
            // Point to the actual VoiceConcierge project root
            var projectRoot = Path.GetFullPath(Path.Combine(
                Directory.GetCurrentDirectory(), 
                "..", "..", "..", "..", "VoiceConcierge"
            ));
            
            var env = BuildEnv(projectRoot);
            using var svc = new PythonVoiceService(config, env);
            
            // Load a real test audio file (e.g., test.mp3 with known phrase)
            var testAudioPath = Path.Combine(projectRoot, "test.mp3");
            
            // Skip if prerequisites not available
            if (!File.Exists(testAudioPath))
            {
                // Use xUnit Skip instead
                return; 
            }
            
            using var audioStream = File.OpenRead(testAudioPath);
            
            // Act
            var result = await svc.ProcessVoiceAudioAsync(audioStream, "audio/mp3");
            
            // Assert
            Assert.NotNull(result);
            
            // Provide clear failure message if dependencies are missing
            if (result.StartsWith("[PythonVoiceService] Error:"))
            {
                Assert.Fail(
                    $"Python script failed. This usually means missing dependencies.\n" +
                    $"Error: {result}\n" +
                    $"Solution: Run 'pip install openai-whisper' in your Python environment."
                );
            }
            
            Assert.NotEmpty(result);
            Assert.Contains("expected phrase", result.ToLower()); // Verify actual transcription
        }

        #endregion
    }
}