// File Name:       GameHost.razor.cs
// Project Name:    Tidebreak
// Description:     Hosts the game on a web page: downloads the game files, then runs the game loop

using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Tidebreak;

public partial class GameHost
{
    [Inject] private IJSRuntime JS { get; set; }
    [Inject] private HttpClient Http { get; set; }

    private WebGame game;

    /// <summary>
    /// Loads the game files once the canvas exists, then starts the loop in index.html
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        await WebPlatform.Initialize((IJSInProcessRuntime)JS, Http);
        await JS.InvokeVoidAsync("tidebreak.start", DotNetObjectReference.Create(this));
    }

    /// <summary>
    /// Runs one browser frame
    /// </summary>
    /// <param name="time">Time of this frame (ms)</param>
    /// <param name="width">Width of the page</param>
    /// <param name="height">Height of the page</param>
    [JSInvokable]
    public void Tick(double time, int width, int height)
    {
        WebPlatform.PageWidth = width;
        WebPlatform.PageHeight = height;

        // Create the game on the first frame
        if (game == null)
        {
            game = new WebGame();
            game.Run();
        }

        game.FrameTime = time;
        game.Tick();
        WebPlatform.PersistChanges();
    }
}
