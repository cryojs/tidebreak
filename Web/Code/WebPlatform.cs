// File Name:       WebPlatform.cs
// Project Name:    Tidebreak
// Description:     Everything the game needs from the browser: game files, saving, and fullscreen

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using Microsoft.Xna.Framework.Graphics;

namespace Tidebreak;

static class WebPlatform
{
    // Files that are kept between visits
    private const string SETTINGS_FILE = "UserSettings.txt";
    private const string STORAGE_PREFIX = "tidebreak/";
    private static readonly string[] savedFiles = { Map.SAVE_FILE, SETTINGS_FILE };
    private static readonly Dictionary<string, DateTime> lastWritten = new Dictionary<string, DateTime>();

    // UI files by name, ignoring case like Windows does
    private static Dictionary<string, string> uiFiles;

    private static IJSInProcessRuntime js;

    // Current size of the page
    public static int PageWidth { get; set; }
    public static int PageHeight { get; set; }

    /// <summary>
    /// Downloads the game files into the in-memory file system and restores the player's saved files
    /// </summary>
    public static async Task Initialize(IJSInProcessRuntime jsRuntime, HttpClient http)
    {
        js = jsRuntime;

        using (Stream bundle = await http.GetStreamAsync("game.zip"))
        using (ZipArchive zip = new ZipArchive(bundle))
        {
            zip.ExtractToDirectory("/", true);
        }

        // Let the UI library read its files from there too
        uiFiles = Directory.GetFiles("/Content/Gum", "*", SearchOption.AllDirectories).ToDictionary(file => file, StringComparer.OrdinalIgnoreCase);
        ToolsUtilities.FileManager.CustomGetStreamFromFile = OpenUIFile;

        // Start windowed at full volume on the first visit, since browsers only allow fullscreen after a click
        File.WriteAllText(SETTINGS_FILE, "False\n1\n1\n");

        foreach (string file in savedFiles)
        {
            Restore(file);
            lastWritten[file] = File.GetLastWriteTimeUtc(file);
        }
    }

    /// <summary>
    /// Opens a file for the UI library
    /// </summary>
    private static Stream OpenUIFile(string path)
    {
        // The Gum project stores fonts by their full Windows path, which ends up in the middle of the font cache name,
        // e.g. "FontCache/Font20C:/.../Kenney_Mini_ttf.fnt" instead of "FontCache/Font20Kenney_Mini_ttf.fnt"
        path = Regex.Replace(Path.GetFullPath(path), @"/(Font\d+)[A-Za-z]:/(?:.*/)?([^/]+)$", match =>
            "/" + (Regex.IsMatch(match.Groups[2].Value, @"^Font\d") ? "" : match.Groups[1].Value) + match.Groups[2].Value);

        // Some text asks for a smoothed font when only the pixelated one was made, so use that instead
        if (!uiFiles.ContainsKey(path)) path = Regex.Replace(path, @"(_ttf(?:_o\d+)?)((?:_Italic)?(?:_Bold)?\.fnt)$", "$1_noSmooth$2");

        path = uiFiles.GetValueOrDefault(path, path);

        // The editor's tile icon starts out as an image that no longer exists (the game sets the real one right after)
        if (path.EndsWith(".png") && !File.Exists(path)) path = "/Content/Images/Sprites/Tiles/Functional/Empty.png";

        return File.OpenRead(path);
    }

    /// <summary>
    /// Copies any file that the game has written since the last check into the browser's local storage
    /// </summary>
    public static void PersistChanges()
    {
        foreach (string file in savedFiles)
        {
            DateTime written = File.GetLastWriteTimeUtc(file);
            if (written == lastWritten[file]) continue;
            lastWritten[file] = written;

            try
            {
                // Compress it, since local storage is limited to about 5 MB
                using MemoryStream packed = new MemoryStream();
                using (GZipStream gzip = new GZipStream(packed, CompressionLevel.Fastest)) gzip.Write(File.ReadAllBytes(file));
                js.InvokeVoid("localStorage.setItem", STORAGE_PREFIX + file, Convert.ToBase64String(packed.ToArray()));
            }
            catch (Exception e)
            {
                Console.WriteLine($"ERROR - Failed to store {file}: {e.Message}");
                js.InvokeVoid("alert", "Tidebreak couldn't save. Your browser's storage may be full or turned off.");
            }
        }
    }

    /// <summary>
    /// Restores a file from browser storage, if there is one
    /// </summary>
    private static void Restore(string file)
    {
        try
        {
            string data = js.Invoke<string>("localStorage.getItem", STORAGE_PREFIX + file);
            if (data == null) return;

            using GZipStream gzip = new GZipStream(new MemoryStream(Convert.FromBase64String(data)), CompressionMode.Decompress);
            using MemoryStream unpacked = new MemoryStream();
            gzip.CopyTo(unpacked);
            File.WriteAllBytes(file, unpacked.ToArray());
        }
        catch (Exception e)
        {
            // Without the file, the game falls back to its defaults
            Console.WriteLine($"ERROR - Failed to restore {file}: {e.Message}");
        }
    }

    /// <summary>
    /// Makes the game fill the page, whatever size it is
    /// </summary>
    public static void FitToPage(GraphicsDevice device)
    {
        PresentationParameters screen = device.PresentationParameters;
        if (screen.BackBufferWidth == PageWidth && screen.BackBufferHeight == PageHeight) return;

        Game1._graphics.PreferredBackBufferWidth = PageWidth;
        Game1._graphics.PreferredBackBufferHeight = PageHeight;
        Game1._graphics.ApplyChanges();
    }

    /// <summary>
    /// Calls the music player in index.html
    /// </summary>
    public static T Music<T>(string action, params object[] args) => js.Invoke<T>("tidebreak.music." + action, args);

    /// <summary>
    /// Enters or leaves browser fullscreen
    /// </summary>
    public static void SetFullscreen(bool on) => js.InvokeVoid("tidebreak.setFullscreen", on);
}
