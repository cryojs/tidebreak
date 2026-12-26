// File Name:       Replacements.cs
// Project Name:    Tidebreak
// Description:     Browser versions of a few framework classes. They have no namespace, so the original game code
//                  picks these over the framework's classes with the same names, without having to change.

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using Tidebreak;

/// <summary>
/// Uses WebGL 2 (needed by the UI shapes) and the browser's own fullscreen
/// </summary>
public class GraphicsDeviceManager : Microsoft.Xna.Framework.GraphicsDeviceManager
{
    private bool isFullScreen;

    public GraphicsDeviceManager(Game game) : base(game) => GraphicsProfile = GraphicsProfile.FL10_0;

    public new bool IsFullScreen
    {
        get => isFullScreen;
        set
        {
            if (isFullScreen != value) WebPlatform.SetFullscreen(value);
            isFullScreen = value;
        }
    }
}

/// <summary>
/// Sends sprites to the GPU in batches, since every draw call is expensive in a browser (the drawing order is the same)
/// </summary>
public class SpriteBatch : Microsoft.Xna.Framework.Graphics.SpriteBatch
{
    public SpriteBatch(GraphicsDevice graphicsDevice) : base(graphicsDevice) { }

    public new void Begin(SpriteSortMode sortMode = SpriteSortMode.Deferred, BlendState blendState = null, SamplerState samplerState = null,
        DepthStencilState depthStencilState = null, RasterizerState rasterizerState = null, Effect effect = null, Matrix? transformMatrix = null)
    {
        if (sortMode == SpriteSortMode.Immediate) sortMode = SpriteSortMode.Deferred;
        base.Begin(sortMode, blendState, samplerState, depthStencilState, rasterizerState, effect, transformMatrix);
    }

    /// <summary>
    /// Draws a whole image, from the shared tile texture if it's in there
    /// </summary>
    public new void Draw(Texture2D texture, Rectangle destinationRectangle, Color color)
    {
        if (TileAtlas.TryGetArea(texture, out Rectangle area)) base.Draw(TileAtlas.Texture, destinationRectangle, area, color);
        else base.Draw(texture, destinationRectangle, color);
    }
}

/// <summary>
/// A song that is streamed from the website when it's played
/// </summary>
public class Song
{
    public string Name { get; }
    public string Url { get; }
    public TimeSpan Duration => TimeSpan.FromSeconds(WebPlatform.Music<double>("duration", Url));

    public Song(string name, string url)
    {
        Name = name;
        Url = url;
    }
}

/// <summary>
/// Plays songs with the browser's audio player (the framework's version can't skip to a position)
/// </summary>
public static class MediaPlayer
{
    public static class Queue
    {
        public static Song ActiveSong { get; internal set; }
    }

    private static float volume = 1;
    private static bool isRepeating;

    public static float Volume
    {
        get => volume;
        set => WebPlatform.Music<object>("setVolume", volume = Math.Clamp(value, 0, 1));
    }

    public static bool IsRepeating
    {
        get => isRepeating;
        set => WebPlatform.Music<object>("setLoop", isRepeating = value);
    }

    public static MediaState State { get; private set; } = MediaState.Stopped;
    public static TimeSpan PlayPosition => TimeSpan.FromSeconds(WebPlatform.Music<double>("position"));

    public static void Play(Song song) => Play(song, TimeSpan.Zero);

    public static void Play(Song song, TimeSpan position)
    {
        Queue.ActiveSong = song;
        State = MediaState.Playing;
        WebPlatform.Music<object>("play", song.Url, position.TotalSeconds);
    }

    public static void Pause()
    {
        if (State != MediaState.Playing) return;
        State = MediaState.Paused;
        WebPlatform.Music<object>("pause");
    }

    public static void Resume()
    {
        if (State != MediaState.Paused) return;
        State = MediaState.Playing;
        WebPlatform.Music<object>("resume");
    }

    public static void Stop()
    {
        State = MediaState.Stopped;
        Queue.ActiveSong = null;
        WebPlatform.Music<object>("pause");
    }
}
