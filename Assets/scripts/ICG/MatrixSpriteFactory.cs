using System;
using UnityEngine;

public static class MatrixSpriteFactory
{
    public const float DefaultPixelsPerUnit = 16f;

    public static Sprite CreateSprite(
        int[,] colorIndexes,
        Color[] palette,
        string spriteName,
        float pixelsPerUnit = DefaultPixelsPerUnit,
        bool flipY = true)
    {
        Texture2D texture = CreateTexture(colorIndexes, palette, spriteName + " Texture", flipY);
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit);

        sprite.name = spriteName;
        return sprite;
    }

    public static Texture2D CreateTexture(
        int[,] colorIndexes,
        Color[] palette,
        string textureName,
        bool flipY = true)
    {
        ValidateInput(colorIndexes, palette);

        int height = colorIndexes.GetLength(0);
        int width = colorIndexes.GetLength(1);
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = textureName,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int row = 0; row < height; row++)
        {
            int textureY = flipY ? height - 1 - row : row;

            for (int column = 0; column < width; column++)
            {
                texture.SetPixel(column, textureY, GetColor(colorIndexes[row, column], palette));
            }
        }

        texture.Apply(false, false);
        return texture;
    }

    private static Color GetColor(int colorIndex, Color[] palette)
    {
        int safeIndex = Mathf.Clamp(colorIndex, 0, palette.Length - 1);
        return palette[safeIndex];
    }

    private static void ValidateInput(int[,] colorIndexes, Color[] palette)
    {
        if (colorIndexes == null)
        {
            throw new ArgumentNullException(nameof(colorIndexes));
        }

        if (palette == null || palette.Length == 0)
        {
            throw new ArgumentException("The color palette must contain at least one color.", nameof(palette));
        }
    }
}
