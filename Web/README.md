# Tidebreak for the web

Runs the original game in a browser. The game code in the parent folder is used as is, so changes to it show up here on the next build.

## Build and play

Needs Linux with Node.js and ffmpeg. The first build also downloads a private copy of .NET and its WebAssembly compiler into `Web/.dotnet` (about 1 GB on disk).

```
cd Web
./build.sh
node serve.mjs
```

Then open http://localhost:8080.

The build compiles all the C# to native WebAssembly, which takes a while but runs much faster. While making changes, `./build.sh fast` skips that step.

## Put it online with Vercel

```
./deploy.sh
```

This builds the site and uploads it. The first time, Vercel asks you to log in and pick a project name; after that it just updates the same site. The built site is kept under 100 MB, the upload limit of Vercel's free plan.

Any other static host works too: upload everything in `Web/dist/tidebreak`.

## What's here

| | |
|---|---|
| `Code/WebGame.cs` | Extends `Game1` with what a web page needs |
| `Code/Replacements.cs` | Browser versions of a few framework classes (graphics setup, sprite batching, music) |
| `Code/TileAtlas.cs` | Packs the tile images together so maps draw faster |
| `Code/WebPlatform.cs` | Game files, saving, and fullscreen |
| `Code/WebContentManager.cs` | Loads the images and sounds in `../Content` |
| `Code/GameHost.razor(.cs)`, `Code/Program.cs` | Starts the game on the page |
| `wwwroot/index.html` | The page: loading screen, game loop, and music player |
| `build.sh`, `deploy.sh`, `serve.mjs` | Build the site, put it online, and test it on this computer |
| `DefaultMaps/` | Default maps, taken from the v1.0 release |
| `MonoGameFacade/` | Lets `GameUtility.dll` run on KNI, the browser version of MonoGame |

`../Directory.Build.props` keeps this folder out of the desktop build.

## Songs

The original mp3 files are about 200 MB, so `build.sh` makes smaller Opus versions for the website. The originals aren't changed.

## Saving

Maps, best times, and settings are kept in the browser's local storage (compressed), so they belong to that browser and website address. Clearing the site's data deletes them.
