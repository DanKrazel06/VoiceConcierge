#!/usr/bin/env python3
"""
VoiceConcierge.py
Transcribe an audio file using Whisper (faster-whisper preferred).
This script assumes the input file is already a PCM WAV file (16-bit). No ffmpeg conversion is attempted.

Usage:
    python VoiceConcierge.py /path/to/audiofile [engine]
    engine: optional, e.g. "whisper" (default). Also can be provided via VC_ENGINE env var.

Output:
    Prints transcription to stdout. Errors and diagnostics go to stderr and exit with non-zero code.
"""
import os
import sys
import traceback
import wave

# Disable progress bars globally
os.environ['TQDM_DISABLE'] = '1'

# Check for required packages upfront
try:
    import whisper
except ImportError as e:
    print(f"ERROR: Required package not installed - {e}", file=sys.stderr)
    print("Please install: pip install openai-whisper", file=sys.stderr)
    sys.exit(1)

def validate_pcm_wav(path: str) -> None:
    try:
        with wave.open(path, "rb") as wf:
            sampwidth = wf.getsampwidth()  # bytes per sample
            channels = wf.getnchannels()
            framerate = wf.getframerate()
            if sampwidth != 2:
                raise RuntimeError(f"WAV sample width is {sampwidth*8} bits; expected 16-bit PCM.")
            if channels != 1:
                raise RuntimeError(f"WAV channel count is {channels}; expected mono (1).")
            if framerate < 8000:
                raise RuntimeError(f"WAV sample rate is {framerate} Hz; too low for reliable STT.")
            # Accept other sample rates (Whisper/faster-whisper handle resampling internally)
    except wave.Error as ex:
        raise RuntimeError(f"Invalid WAV file or unsupported format: {ex}")

def transcribe_with_faster_whisper(wav_path: str, model_name: str) -> str:
    try:
        from faster_whisper import WhisperModel
    except Exception as ex:
        raise RuntimeError("faster-whisper not available") from ex
    model = WhisperModel(model_name, device="auto", compute_type="int8_float16")
    segments, info = model.transcribe(wav_path, beam_size=5)
    texts = [segment.text for segment in segments]
    return " ".join(t.strip() for t in texts).strip()

def transcribe_with_openai_whisper(wav_path: str, model_name: str) -> str:
    try:
        import whisper
        import numpy as np
    except Exception as ex:
        raise RuntimeError("openai-whisper not available") from ex

    # Load PCM WAV without ffmpeg
    with wave.open(wav_path, "rb") as wf:
        sampwidth = wf.getsampwidth()
        channels = wf.getnchannels()
        framerate = wf.getframerate()
        if sampwidth != 2 or channels != 1:
            raise RuntimeError("Expected 16-bit PCM mono WAV input for openai-whisper.")
        if framerate != 16000:
            raise RuntimeError(
                f"Expected 16 kHz sample rate for openai-whisper input; got {framerate} Hz. "
                "Please convert to 16 kHz mono PCM WAV before calling this script."
            )
        frames = wf.readframes(wf.getnframes())

    audio = np.frombuffer(frames, np.int16).astype(np.float32) / 32768.0

    model = whisper.load_model(model_name)
    result = model.transcribe(audio, verbose=False, fp16=False)
    return result.get("text", "").strip()

def transcribe_audio(audio_path, engine="whisper"):
    try:
        # Load model without verbose output
        model = whisper.load_model("base")
        
        # Transcribe with minimal output
        result = model.transcribe(audio_path, verbose=False, fp16=False)
        
        return result["text"].strip()
    except Exception as e:
        print(f"ERROR: Transcription failed - {e}", file=sys.stderr)
        sys.exit(1)

def main():
    try:
        if len(sys.argv) < 2:
            print("Usage: python VoiceConcierge.py /path/to/audiofile [engine]", file=sys.stderr)
            sys.exit(1)

        input_path = sys.argv[1]
        engine_arg = (sys.argv[2].lower() if len(sys.argv) > 2 else None)
        engine = engine_arg or os.environ.get("VC_ENGINE") or os.environ.get("VoiceConcierge_Engine") or "whisper"
        engine = engine.lower()

        if not os.path.exists(input_path):
            print(f"[VoiceConcierge.py] File not found: {input_path}", file=sys.stderr)
            sys.exit(1)

        # Validate WAV format (assume PCM WAV input only)
        try:
            validate_pcm_wav(input_path)
        except Exception as ex:
            print(f"[VoiceConcierge.py] Invalid input WAV: {ex}", file=sys.stderr)
            print("Ensure server-side conversion produces 16-bit PCM mono WAV before calling this script.", file=sys.stderr)
            sys.exit(1)

        model_name = os.environ.get("WHISPER_MODEL", "small")

        # Prefer faster-whisper, fall back to openai-whisper
        text = ""
        last_error = None
        try:
            text = transcribe_with_faster_whisper(input_path, model_name)
        except Exception as ex:
            last_error = ex
            try:
                text = transcribe_with_openai_whisper(input_path, model_name)
            except Exception as ex2:
                # Neither transcriber worked
                print(f"[VoiceConcierge.py] STT engines unavailable: {last_error} ; {ex2}", file=sys.stderr)
                sys.exit(1)

        # Print only the transcription to stdout
        print(text, end="")

    except Exception as exc:
        print(f"[VoiceConcierge.py] Exception: {exc}", file=sys.stderr)
        print(traceback.format_exc(), file=sys.stderr)
        sys.exit(1)

if __name__ == "__main__":
    main()