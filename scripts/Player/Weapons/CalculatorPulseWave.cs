using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 025: Nachhall eines Taschenrechner-Pulses. Die Fläche blitzt auf, eine Welle läuft bis zur Reichweite
/// und Rechenzeichen fliegen nach außen. Reine Anzeige, den Schaden hat die Waffe schon ausgeteilt. Als Kind
/// der Waffe steht sie in der Level-Up-Pause still.
/// </summary>
public partial class CalculatorPulseWave : Node2D
{
    // Über Gegnern, damit die Zeichen zu sehen sind.
    private const int WaveZ = 5;
    private const double Duration = 0.4;
    private const float FlashAlpha = 0.22f;
    private const float WaveStartFraction = 0.2f;
    private const float WaveWidth = 12.0f;
    private const float WaveEdgeWidth = 3.0f;
    private const int WaveSegments = 64;
    private const int SymbolCount = 10;
    private const float SymbolStartFraction = 0.25f;
    private const float SymbolEndFraction = 0.9f;
    private const float SymbolStartScale = 1.6f;
    private const float SymbolEndScale = 2.4f;
    private const float SymbolTurn = 0.6f;
    private const float CaptionWidth = 160.0f;
    private const float CaptionLift = 36.0f;
    private const float CaptionRise = 20.0f;
    private const int CaptionSize = 18;
    private const int CaptionOutline = 4;
    private static readonly Color EdgeColor = new(0.85f, 1.0f, 0.95f);

    // Nur Aussehen des Echos (Nachrechnen): blasse Welle mit "="-Zeichen statt der Rechenzeichen.
    private const float EchoStrength = 0.5f;
    private const float EchoSignAlpha = 0.6f;
    private const int EchoSignCount = 6;
    private const float EqualsHalfWidth = 9.0f;
    private const float EqualsBarHeight = 4.0f;
    private const float EqualsBarGap = 5.0f;
    private const float EqualsOutline = 1.0f;

    /// <summary>Reichweite des Pulses in Pixeln, die Welle endet genau dort.</summary>
    public float Radius { get; init; }

    /// <summary>Farbe von Fläche und Welle.</summary>
    public Color WaveColor { get; init; } = CalculatorWeapon.PulseColor;

    /// <summary>Kurzer Text über der Pulsmitte (Zinseszins, Solarzelle). Null = keiner.</summary>
    public string Caption { get; init; }

    /// <summary>Nachrechnen: der zweite Puls, eine blasse Welle mit "="-Zeichen.</summary>
    public bool Echo { get; init; }

    /// <summary>Rechenzeichen, reihum verwendet. Null oder leer = nur Blitz und Welle.</summary>
    public IReadOnlyList<Texture2D> SymbolTextures { get; init; }

    private double _age;

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZIndex = WaveZ;
        TextureFilter = WeaponArt.Filter;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _age += delta;
        if (_age >= Duration)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float progress = Mathf.Clamp((float)(_age / Duration), 0.0f, 1.0f);
        float fade = (1.0f - progress) * (Echo ? EchoStrength : 1.0f);
        // Schnell raus, dann langsamer.
        float travel = 1.0f - (1.0f - progress) * (1.0f - progress);

        DrawCircle(Vector2.Zero, Radius, new Color(WaveColor, FlashAlpha * fade * fade));

        float outer = Radius * Mathf.Lerp(WaveStartFraction, 1.0f, travel);
        float width = WaveWidth * fade;
        DrawArc(Vector2.Zero, outer - width / 2.0f, 0.0f, Mathf.Tau, WaveSegments,
            new Color(WaveColor, fade), width);
        DrawArc(Vector2.Zero, outer - WaveEdgeWidth / 2.0f, 0.0f, Mathf.Tau, WaveSegments,
            new Color(EdgeColor, fade), WaveEdgeWidth);

        if (Caption != null)
        {
            Font font = ThemeDB.FallbackFont;
            var position = new Vector2(-CaptionWidth / 2.0f, -CaptionLift - CaptionRise * travel);
            DrawStringOutline(font, position, Caption, HorizontalAlignment.Center, CaptionWidth, CaptionSize,
                CaptionOutline, Colors.Black);
            DrawString(font, position, Caption, HorizontalAlignment.Center, CaptionWidth, CaptionSize, WaveColor);
        }

        if (Echo)
        {
            for (int i = 0; i < EchoSignCount; i++)
            {
                float angle = Mathf.Tau * i / EchoSignCount + SymbolTurn * travel;
                DrawEquals(Vector2.FromAngle(angle) * Radius * Mathf.Lerp(SymbolStartFraction, SymbolEndFraction, travel),
                    1.0f - progress * progress);
            }

            return;
        }

        if (SymbolTextures == null || SymbolTextures.Count == 0)
        {
            return;
        }

        float distance = Radius * Mathf.Lerp(SymbolStartFraction, SymbolEndFraction, travel);
        float scale = Mathf.Lerp(SymbolStartScale, SymbolEndScale, travel);
        // Erst gegen Ende ausblenden, damit die Zeichen lesbar bleiben.
        float symbolAlpha = 1.0f - progress * progress;
        for (int i = 0; i < SymbolCount; i++)
        {
            float angle = Mathf.Tau * i / SymbolCount + SymbolTurn * travel;
            WeaponArt.DrawCentered(this, SymbolTextures[i % SymbolTextures.Count],
                Vector2.FromAngle(angle) * distance, symbolAlpha, scale);
        }
    }

    // Ein "=" aus zwei Balken mit dunklem Rand, blass wie das ganze Echo.
    private void DrawEquals(Vector2 center, float alpha)
    {
        alpha *= EchoSignAlpha;
        for (int bar = -1; bar <= 1; bar += 2)
        {
            var rect = new Rect2(center.X - EqualsHalfWidth,
                center.Y + bar * (EqualsBarGap + EqualsBarHeight) / 2.0f - EqualsBarHeight / 2.0f,
                EqualsHalfWidth * 2.0f, EqualsBarHeight);
            DrawRect(rect.Grow(EqualsOutline), new Color(0.0f, 0.0f, 0.0f, alpha));
            DrawRect(rect, new Color(WaveColor, alpha));
        }
    }
}
