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

    // Nur Aussehen des Fensters (Zweiter Tab): klein, mit Titelleiste, zwei blasse Abbilder ziehen nach.
    private const float WindowWidth = 22.0f;
    private const float WindowHeight = 16.0f;
    private const float WindowTitleHeight = 5.0f;
    private const float WindowButtonSize = 2.0f;
    private const float WindowBodyAlpha = 0.85f;
    private const float WindowButtonInset = 3.0f;
    private const float WindowButtonTop = 1.5f;
    private const float WindowButtonGap = 1.0f;
    private const float WindowLineHeight = 2.0f;
    private const float WindowLineInset = 3.0f;
    private const float WindowLineTop = 2.0f;
    private const float WindowLineStep = 4.0f;
    private const float WindowLongLine = 0.6f;
    private const float WindowShortLine = 0.4f;
    private const int WindowGhosts = 2;
    private const float WindowGhostSpacing = 14.0f;
    private const float WindowGhostFade = 0.45f;
    private static readonly Color WindowBodyColor = new(0.02f, 0.2f, 0.08f);
    private static readonly Color WindowLightColor = new(0.75f, 1.0f, 0.7f);

    /// <summary>Grafik der Null. Null = Schrift.</summary>
    public Texture2D ZeroTexture { get; init; }

    /// <summary>Grafik der Eins. Null = Schrift.</summary>
    public Texture2D OneTexture { get; init; }

    /// <summary>Zweiter Tab: das Projektil sieht aus wie ein kleines Fenster statt wie 0/1-Ziffern.</summary>
    public bool AsWindow { get; init; }

    /// <summary>
    /// Zeichnet eine 0 oder 1 mittig auf <paramref name="center"/>. Welche, wechselt mit der Zeit.
    /// Ohne passende Grafik zeichnet sie die Zahl als Schrift (dann ohne <paramref name="scale"/>).
    /// </summary>
    public static void DrawDigit(CanvasItem canvas, Vector2 center, int index, double time, float alpha,
        Texture2D zeroTexture = null, Texture2D oneTexture = null, float scale = 1.0f)
    {
        bool zero = ((index * 3 + index / 2 + (int)(time * FlickerPerSecond)) & 1) == 0;
        Texture2D texture = zero ? zeroTexture : oneTexture;
        if (texture != null)
        {
            WeaponArt.DrawCentered(canvas, texture, center, alpha, scale);
            return;
        }

        string digit = zero ? "0" : "1";
        Font font = ThemeDB.FallbackFont;
        Vector2 position = center + new Vector2(-FontSize * 0.3f, FontSize * 0.35f);
        canvas.DrawStringOutline(font, position, digit, HorizontalAlignment.Left, -1, FontSize, OutlineSize,
            new Color(0.0f, 0.0f, 0.0f, alpha));
        canvas.DrawString(font, position, digit, HorizontalAlignment.Left, -1, FontSize,
            new Color(DigitColor, alpha));
    }

    /// <inheritdoc/>
    public override void _Ready()
    {
        base._Ready();
        TextureFilter = WeaponArt.Filter;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (AsWindow)
        {
            for (int i = WindowGhosts; i >= 0; i--)
            {
                DrawWindow(-Direction * (i * WindowGhostSpacing), i == 0 ? 1.0f : WindowGhostFade / i);
            }

            return;
        }

        // Die erste Zahl führt, die übrigen ziehen versetzt und blasser hinterher.
        Vector2 side = Direction.Orthogonal();
        for (int i = DigitCount - 1; i >= 0; i--)
        {
            float offset = ((i % 3) - 1) * Scatter;
            DrawDigit(this, -Direction * (i * Spacing) + side * offset, i, Age, 1.0f - i * 0.07f,
                ZeroTexture, OneTexture);
        }
    }

    // Ein Fenster: dunkler Rumpf, grüne Titelleiste mit drei hellen Knöpfen, zwei Textzeilen.
    private void DrawWindow(Vector2 center, float alpha)
    {
        var size = new Vector2(WindowWidth, WindowHeight);
        var rect = new Rect2((center - size / 2.0f).Round(), size);
        DrawRect(rect, new Color(WindowBodyColor, alpha * WindowBodyAlpha));
        DrawRect(new Rect2(rect.Position, new Vector2(WindowWidth, WindowTitleHeight)), new Color(DigitColor, alpha));
        for (int i = 0; i < 3; i++)
        {
            DrawRect(new Rect2(rect.End.X - WindowButtonInset - i * (WindowButtonSize + WindowButtonGap),
                rect.Position.Y + WindowButtonTop,
                WindowButtonSize, WindowButtonSize), new Color(WindowLightColor, alpha));
        }

        for (int i = 0; i < 2; i++)
        {
            DrawRect(new Rect2(rect.Position.X + WindowLineInset,
                rect.Position.Y + WindowTitleHeight + WindowLineTop + i * WindowLineStep,
                WindowWidth * (i == 0 ? WindowLongLine : WindowShortLine), WindowLineHeight), new Color(DigitColor, alpha));
        }

        DrawRect(rect, new Color(WindowLightColor, alpha), false, 1.0f);
    }
}
