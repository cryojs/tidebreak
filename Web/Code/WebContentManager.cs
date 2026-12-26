// File Name:       WebContentManager.cs
// Project Name:    Tidebreak
// Description:     Loads the original image and sound files directly, so the web build needs no content pipeline

using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Tidebreak;

class WebContentManager : ContentManager
{
    private readonly Game game;

    public WebContentManager(Game game) : base(game.Services, "Content") => this.game = game;

    public override T Load<T>(string assetName)
    {
        string path = $"{RootDirectory}/{assetName}";

        if (typeof(T) == typeof(Texture2D)) return (T)(object)LoadTexture(path + ".png", assetName);
        // Songs are streamed one at a time, from the smaller versions that build.sh makes
        if (typeof(T) == typeof(Song)) return (T)(object)new Song(assetName, Uri.EscapeDataString(path + ".webm").Replace("%2F", "/"));
        if (typeof(T) == typeof(SoundEffect))
        {
            using FileStream wav = File.OpenRead(path + ".wav");
            SoundEffect sfx = SoundEffect.FromStream(wav);
            sfx.Name = assetName;
            return (T)(object)sfx;
        }

        return base.Load<T>(assetName);
    }

    /// <summary>
    /// Reads compiled content (shaders) from the downloaded game files instead of the web server
    /// </summary>
    protected override Stream OpenStream(string assetName)
    {
        string path = $"{RootDirectory}/{assetName}.xnb";
        if (!File.Exists(path)) throw new ContentLoadException($"{path} is not in the game files");
        return File.OpenRead(path);
    }

    /// <summary>
    /// Loads a png and premultiplies its alpha, like the content pipeline does
    /// </summary>
    private Texture2D LoadTexture(string path, string name)
    {
        using FileStream png = File.OpenRead(path);
        Texture2D texture = Texture2D.FromStream(game.GraphicsDevice, png);
        texture.Name = name;

        Color[] pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.FromNonPremultiplied(pixels[i].R, pixels[i].G, pixels[i].B, pixels[i].A);
        texture.SetData(pixels);
        if (name.StartsWith("Images/Sprites/Tiles/")) TileAtlas.Add(texture, pixels);

        return texture;
    }
}
