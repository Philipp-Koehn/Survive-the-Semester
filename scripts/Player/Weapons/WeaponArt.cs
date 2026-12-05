using System.Collections.Generic;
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

    /// <summary>
    /// Zeichnet <paramref name="texture"/> mittig auf <paramref name="center"/>, bei <paramref name="scale"/> 1
    /// in Spielgröße. <paramref name="tint"/> färbt das Bild ein (Werte über 1 hellen auf, unter 1 dunkeln ab).
    /// </summary>
    public static void DrawCentered(CanvasItem canvas, Texture2D texture, Vector2 center, float alpha = 1.0f,
        float scale = 1.0f, Color? tint = null)
    {
        Vector2 size = texture.GetSize() / PixelsPerUnit * scale;
        Color color = tint ?? Colors.White;
        canvas.DrawTextureRect(texture, new Rect2(center - size / 2.0f, size), false, new Color(color, color.A * alpha));
    }

    /// <summary>
    /// Das Bild einer Endlosschleife zum Zeitpunkt <paramref name="time"/>. <paramref name="offset"/> versetzt
    /// gleiche Effekte gegeneinander. <paramref name="frames"/> darf nicht leer sein.
    /// </summary>
    public static Texture2D LoopFrame(IReadOnlyList<Texture2D> frames, double time, double frameSeconds, int offset = 0)
    {
        return frames[((int)(time / frameSeconds) + offset) % frames.Count];
    }
}
