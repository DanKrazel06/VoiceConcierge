# Copilot Instructions

## General Guidelines
- Use the preferred speech-to-text engine: Whisper (default)

## Code Style
- Use specific formatting rules
- Follow naming conventions

## Project-Specific Rules
- Custom requirement A
- Custom requirement B
- Prefer .NET-side audio conversion (use NAudio/MediaFoundation) over ffmpeg when possible.
- VoiceConcierge.py should assume input is PCM WAV and must not use ffmpeg for conversion. The Python script should perform no ffmpeg-based conversion.