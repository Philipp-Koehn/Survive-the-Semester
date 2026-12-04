using Godot;

/// <summary>Builds the small picture of a weapon used by the HUD and the shop (story 025).</summary>
public static class WeaponIcon
{
    /// <summary>
    /// A square <see cref="TextureRect"/> of <paramref name="size"/> pixels that never takes the mouse.
    /// The icons are imported with mipmaps, so they stay clean when drawn much smaller than the file.
    /// </summary>
    public static TextureRect Create(Texture2D texture, int size)
    {
        return new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = new Vector2(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }
}
