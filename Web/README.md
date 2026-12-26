# Tidebreak Web

The browser version of [Tidebreak](../README.md). It runs the same C# code as the desktop game, compiled to WebAssembly.

### Features

- Every map, plus the full map editor
- Maps, best times, and settings saved in the browser
- Fullscreen, and scales to any window size

## 🚀 Tech Stack

- **Engine:** [KNI](https://github.com/kniEngine/kni), a MonoGame-compatible framework with browser support
- **Runtime:** .NET 8 and Blazor WebAssembly
- **UI:** Gum

## 🛠️ Development

Requires Linux, Node.js, and ffmpeg.

| Command | |
|---|---|
| `./build.sh` | Build the site into `dist/tidebreak` |
| `./build.sh fast` | Quicker build for testing, runs slower |
| `node serve.mjs` | Serve the built site at http://localhost:8080 |
| `./deploy.sh` | Build and deploy to Vercel |
