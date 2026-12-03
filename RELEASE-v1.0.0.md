# Instant Replay Guard v1.0.0

First public build.

- Monitors NVIDIA App Instant Replay status through the NVIDIA App local MCP endpoint.
- Restores Instant Replay after a 15-second debounce when no capture-protected window/source is detected and no other recording is active.
- Uses three attempts with a 30-minute cooldown after repeated failures.
- Includes a portable EXE, startup installer, uninstaller, source, and SHA-256 hashes.

No Python or Codex runtime is required. The NVIDIA App and its In-Game Overlay/local MCP service are required.
