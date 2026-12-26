// File Name:       TileAtlas.cs
// Project Name:    Tidebreak
// Description:     Packs all tile images into one texture, so that a whole map can be drawn in a few draw calls
//                  instead of one for every change of image (each call is expensive in a browser)

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Tidebreak;

static class TileAtlas
{
    private const int TILE = Game1.TILE_SIZE;
    private const int CELL = TILE + 2;      // Each tile has a border with copies of its edge pixels, so neighbours can't bleed in
    private const int COLUMNS = 14;

    private static readonly Dictionary<Texture2D, Rectangle> areas = new Dictionary<Texture2D, Rectangle>();

    public static Texture2D Texture { get; private set; }

    /// <summary>
    /// Adds an image if it's the size of a tile and there's space left
    /// </summary>
    public static void Add(Texture2D image, Color[] pixels)
    {
        if (image.Width != TILE || image.Height != TILE || areas.Count == COLUMNS * COLUMNS) return;
        Texture ??= new Texture2D(image.GraphicsDevice, COLUMNS * CELL, COLUMNS * CELL);

        Color[] cell = new Color[CELL * CELL];
        for (int y = 0; y < CELL; y++)
        {
            for (int x = 0; x < CELL; x++)
            {
                cell[y * CELL + x] = pixels[Math.Clamp(y - 1, 0, TILE - 1) * TILE + Math.Clamp(x - 1, 0, TILE - 1)];
            }
        }

        Rectangle area = new Rectangle(areas.Count % COLUMNS * CELL, areas.Count / COLUMNS * CELL, CELL, CELL);
        Texture.SetData(0, area, cell, 0, cell.Length);
        areas[image] = new Rectangle(area.X + 1, area.Y + 1, TILE, TILE);
    }

    /// <summary>
    /// Finds where an image is in the shared texture
    /// </summary>
    public static bool TryGetArea(Texture2D image, out Rectangle area) => areas.TryGetValue(image, out area);
}
