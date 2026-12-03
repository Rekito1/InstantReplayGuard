[اقرأ الشرح بالعربية (Arabic README)](README-Ar.md)

# Instant Replay Guard

Small Windows utility that notices when NVIDIA Instant Replay is off and asks NVIDIA App to enable it again after a short safety delay.

**Downloads:**

- [InstantReplayGuard.exe](https://github.com/Rekito1/InstantReplayGuard/releases/latest/download/InstantReplayGuard.exe)
- [Portable ZIP with installer](https://github.com/Rekito1/InstantReplayGuard/releases/latest/download/InstantReplayGuard-Portable.zip)

## What it does

- Reads the active NVIDIA App local MCP endpoint from its discovery file, with the documented default endpoint as a fallback.
- When Instant Replay remains off, waits 15 seconds and requests that NVIDIA App enable it.
- Does not send a request while Windows is locked, a visible window is marked as excluded from capture, a recorded protected source process is still running, or another NVIDIA recording is active.
- Retries up to three times, then waits 30 minutes before trying again.
- Runs without Python, Codex, administrator rights, a keyboard shortcut, or changes to NVIDIA driver settings.

This utility does **not** bypass DRM, HDCP, or NVIDIA's capture restrictions. If NVIDIA App's local MCP service is unavailable, it waits and does not change capture state.

## Requirements

- Windows 10/11 and NVIDIA App with In-Game Overlay enabled.
- NVIDIA App's local MCP service enabled in NVIDIA App Settings. The app discovers its active loopback endpoint automatically.
- The service contract currently used by this application is documented in NVIDIA's [NVIDIA App Skills repository](https://github.com/NVIDIA/nvidia-app-skills). NVIDIA App versions or endpoint settings may change; check the log if the connection stops working.

## Install

1. In NVIDIA App, enable **MCP server access** in Settings and enable **In-Game Overlay** under Settings → Features. NVIDIA App 11.0.9.5xx or newer is required.
2. Download and extract `InstantReplayGuard-Portable.zip` into a folder that will not be moved.
3. Double-click `Install.cmd` once. It adds the monitor to the current Windows user's Startup folder and starts it immediately; no administrator prompt or Python install is needed.
4. To remove it, double-click `Uninstall.cmd`.

The program writes a small status log to `%LOCALAPPDATA%\InstantReplayGuard\guard.log`.

## Build from source

The source is in `src/InstantReplayGuard.cs`. On a Windows machine with the .NET Framework C# compiler installed, run `Build.cmd` or:

```powershell
csc.exe /nologo /target:winexe /out:dist\InstantReplayGuard.exe /reference:System.dll src\InstantReplayGuard.cs
```

The included EXE was built from this source using the Windows .NET Framework compiler. It is not code-signed; review the source and compare the release SHA-256 before running it.

## Limitations

- This is a small community utility, not an NVIDIA product, and has not been independently security-audited.
- NVIDIA does not promise that its local MCP interface remains unchanged between releases.
- Protection detection uses Windows display-affinity flags and NVIDIA's local capture logs. No third-party utility can guarantee recognition of every protected playback path; NVIDIA's own capture decision remains authoritative.

## License

MIT. See [LICENSE](LICENSE).

Not affiliated with or endorsed by NVIDIA Corporation.
