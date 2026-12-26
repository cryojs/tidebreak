// File Name:       WebGame.cs
// Project Name:    Tidebreak
// Description:     Runs the original game (Game1) in a browser, adding only what a web page needs around it

using System;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameGum;

namespace Tidebreak;

class WebGame : Game1
{
    // Extra space drawn around the camera, same as in Tile.cs
    private const int DRAW_PAD = 2;

    // Longest gap between frames (ms) that the game will catch up on, after that it carries on from where it was
    private const double MAX_FRAME_GAP = 100;

    // Time of the current and last frame, from the browser (ms)
    public double FrameTime { get; set; }
    private double lastFrameTime;

    // Time that still has to be simulated, and total time simulated
    private TimeSpan pendingTime;
    private TimeSpan totalTime;

    private SpriteBatch barBatch;
    private Texture2D blackImg;

    public WebGame() => Content = new WebContentManager(this);

    protected override void Initialize()
    {
        base.Initialize();

        // The framework's own fixed time step waits in a loop for the clock to move, which wastes most of the frame in
        // browsers with imprecise clocks. Update() below does the same steps based on the browser's frame time instead.
        IsFixedTimeStep = false;

        // It also pauses for 20 ms every frame when it thinks the page isn't focused
        InactiveSleepTime = TimeSpan.Zero;

        lastFrameTime = FrameTime;
    }

    protected override void LoadContent()
    {
        base.LoadContent();

        barBatch = new SpriteBatch(GraphicsDevice);
        blackImg = new Texture2D(GraphicsDevice, 1, 1);
        blackImg.SetData(new[] { Color.Black });
    }

    /// <summary>
    /// Runs as many of the game's fixed time steps as fit in the time since the last frame
    /// </summary>
    protected override void Update(GameTime gameTime)
    {
        pendingTime += TimeSpan.FromMilliseconds(Math.Clamp(FrameTime - lastFrameTime, 0, MAX_FRAME_GAP));
        lastFrameTime = FrameTime;

        while (pendingTime >= TargetElapsedTime)
        {
            pendingTime -= TargetElapsedTime;
            totalTime += TargetElapsedTime;
            Step(new GameTime(totalTime, TargetElapsedTime));
        }
    }

    /// <summary>
    /// Updates the game by one time step
    /// </summary>
    private void Step(GameTime gameTime)
    {
        // Store the best time before updating to notice when it's beaten
        Map map = gameState == PLAY_MAP ? currentMap : null;
        float? bestTime = map?.BestTime;

        base.Update(gameTime);

        // Save new best times right away, since the page can be closed at any time
        if (map != null && map.BestTime != bestTime) SaveMaps();
    }

    protected override void Draw(GameTime gameTime)
    {
        WebPlatform.FitToPage(GraphicsDevice);

        // A web page can't close itself, so hide the exit button on the title screen
        if (gameState == MENU)
        {
            foreach (GraphicalUiElement screen in GumService.Default.Root.Children)
            {
                if (screen.GetGraphicalUiElementByName("ExitBtn") is GraphicalUiElement exitBtn) exitBtn.Visible = false;
            }
        }

        // Only give the game the part of the map that's in view, going through every tile is too slow in a browser
        Map fullMap = currentMap;
        if (gameState == PLAY_MAP && fullMap != null) currentMap = CropToView(fullMap, player.Camera);
        try
        {
            base.Draw(gameTime);
        }
        finally
        {
            currentMap = fullMap;
        }

        DrawBars();
    }

    /// <summary>
    /// Makes a copy of a map with only the tiles that a camera can see
    /// </summary>
    private static Map CropToView(Map map, Camera camera)
    {
        // Find the tiles in view, and keep them inside of the map
        Vector2 halfView = new Vector2(GAME_W, GAME_H) * DRAW_PAD / camera.GetZoom() / 2;
        Point first = CalcTile(camera.GetPos() - halfView);
        Point last = CalcTile(camera.GetPos() + halfView);

        int left = Math.Clamp(first.X, 0, map.SizeX);
        int top = Math.Clamp(first.Y, 0, map.SizeY);
        int sizeX = Math.Clamp(last.X + 1, left, map.SizeX) - left;
        int sizeY = Math.Clamp(last.Y + 1, top, map.SizeY) - top;

        Map view = new Map
        {
            SizeX = sizeX,
            SizeY = sizeY,
            Tiles = new Tile[sizeX, sizeY],
            BgTiles = new Tile[sizeX, sizeY],
            FloodTiles = new int[sizeX, sizeY],
            Ziplines = map.Ziplines
        };

        // Tiles know their own position, so they still draw in the right place
        for (int x = 0; x < sizeX; x++)
        {
            for (int y = 0; y < sizeY; y++)
            {
                view.Tiles[x, y] = map.Tiles[left + x, top + y];
                view.BgTiles[x, y] = map.BgTiles[left + x, top + y];
                view.FloodTiles[x, y] = map.FloodTiles[left + x, top + y];
            }
        }

        return view;
    }

    /// <summary>
    /// Covers any UI that goes past the edge of the game, since browser windows can be any shape
    /// </summary>
    private void DrawBars()
    {
        int screenW = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int screenH = GraphicsDevice.PresentationParameters.BackBufferHeight;

        barBatch.Begin();
        barBatch.Draw(blackImg, new Rectangle(0, 0, gameDestRect.Left, screenH), Color.White);
        barBatch.Draw(blackImg, new Rectangle(gameDestRect.Right, 0, screenW - gameDestRect.Right, screenH), Color.White);
        barBatch.Draw(blackImg, new Rectangle(0, 0, screenW, gameDestRect.Top), Color.White);
        barBatch.Draw(blackImg, new Rectangle(0, gameDestRect.Bottom, screenW, screenH - gameDestRect.Bottom), Color.White);
        barBatch.End();
    }
}
