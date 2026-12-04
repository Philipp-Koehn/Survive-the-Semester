using Godot;

/// <summary>
/// Zeichnet Waffengrafik (Story 025). Die Bilder liegen in vierfacher Spielgröße vor und werden mit Mipmaps
/// verkleinert; der zeichnende Knoten setzt dafür <see cref="Filter"/> als TextureFilter.
/// </summary>
public static class WeaponArt
{
    /// <summary>TextureFilter für Knoten, die Waffengrafik zeichnen.</summary>
    public const CanvasItem.TextureFilterEnum Filter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;

    /// <summary>Bildpixel je Spielpixel.</summary>
    public const float PixelsPerUnit = 4.0f;

    /// <summary>Zeichnet <paramref name="texture"/> in Spielgröße mittig auf <paramref name="center"/>.</summary>
    public static void DrawCentered(CanvasItem canvas, Texture2D texture, Vector2 center, float alpha = 1.0f)
    {
        Vector2 size = texture.GetSize() / PixelsPerUnit;
        canvas.DrawTextureRect(texture, new Rect2(center - size / 2.0f, size), false, new Color(1.0f, 1.0f, 1.0f, alpha));
    }
}
