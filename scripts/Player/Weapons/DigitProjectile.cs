using Godot;

/// <summary>
/// Story 024: das Laptop-Projektil, ein Schwarm grüner Nullen und Einsen, der seinem Ziel folgt.
/// <see cref="DrawDigit"/> zeichnet die Zahlen auch für die Sprungketten der <see cref="CrashZoneChain"/>.
/// </summary>
public partial class DigitProjectile : HomingProjectile
{
    /// <summary>Farbe der Hacker-Zahlen.</summary>
    public static readonly Color DigitColor = new(0.2f, 1.0f, 0.35f);

    // Nur Aussehen.
    private const int DigitCount = 9;
    private const float Spacing = 9.0f;
    private const float Scatter = 9.0f;
    private const int FontSize = 18;
    private const int OutlineSize = 4;
    private const float FlickerPerSecond = 12.0f;

    /// <summary>
    /// Zeichnet eine 0 oder 1 mittig auf <paramref name="center"/>. Welche, wechselt mit der Zeit.
    /// </summary>
    public static void DrawDigit(CanvasItem canvas, Vector2 center, int index, double time, float alpha)
    {
        string digit = ((index * 3 + index / 2 + (int)(time * FlickerPerSecond)) & 1) == 0 ? "0" : "1";
        Font font = ThemeDB.FallbackFont;
        Vector2 position = center + new Vector2(-FontSize * 0.3f, FontSize * 0.35f);
        canvas.DrawStringOutline(font, position, digit, HorizontalAlignment.Left, -1, FontSize, OutlineSize,
            new Color(0.0f, 0.0f, 0.0f, alpha));
        canvas.DrawString(font, position, digit, HorizontalAlignment.Left, -1, FontSize,
            new Color(DigitColor, alpha));
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        // Die erste Zahl führt, die übrigen ziehen versetzt und blasser hinterher.
        Vector2 side = Direction.Orthogonal();
        for (int i = DigitCount - 1; i >= 0; i--)
        {
            float offset = ((i % 3) - 1) * Scatter;
            DrawDigit(this, -Direction * (i * Spacing) + side * offset, i, Age, 1.0f - i * 0.07f);
        }
    }
}
