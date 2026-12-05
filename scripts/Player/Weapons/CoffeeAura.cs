using Godot;

/// <summary>
/// Story 033: die Aufpump-Aura des Kaffee-Buffs im Stil eines Power-ups. Gezackte Flammenzungen mit hellem
/// Creme-Kern, Gold in der Mitte und orange-braunem Rand umhüllen den Spieler und reichen über den Kopf. Sie
/// flackern, pulsieren hoch und runter, dahinter liegt ein gelbes Leuchten, und Energiestreifen und Funken
/// strömen nach oben. Beim Start des Buffs flammt sie kurz sehr kräftig auf (Aufladen), dann weht sie gleichmäßig.
/// Reine Anzeige. Liegt hinter dem Spieler-Sprite (absoluter ZIndex unter dem Spieler und den Gegnern).
/// Die <see cref="CoffeeWeapon"/> setzt jeden Frame, ob der Buff läuft; als ihr Kind steht die Aura in der
/// Level-Up-Pause still.
/// </summary>
public partial class CoffeeAura : Node2D
{
    // Nur Aussehen. Der Spieler ist etwa 128 Pixel hoch auf dem Bildschirm, Maße in Pixeln um seine Mitte.
    private const int AuraZ = -1;
    private const double ChargeSeconds = 0.6;
    private const float ChargeGrowth = 0.4f;
    private const float ChargeSpeedUp = 2.5f;
    private const float ChargeAlphaBoost = 0.15f;
    private const float HalfWidth = 42.0f;
    // Die Zungen starten eng an den Beinen und öffnen sich fächerförmig nach oben bis zur vollen Breite.
    private const float BaseFraction = 0.4f;
    private const float BaseY = 56.0f;
    private const int Tongues = 9;
    private const float TongueWidth = 8.0f;
    private const float TongueLength = 100.0f;
    private const float TongueSway = 5.0f;
    private const float FlickerSpeed = 7.0f;
    private const float FlickerAmount = 0.3f;
    private const float PulseSpeed = 3.5f;
    private const float PulseAmount = 0.1f;
    private const float WideFactor = 1.3f;
    private const float WideAlpha = 0.2f;
    private const float OutlineFactor = 1.1f;
    private const float OutlineAlpha = 0.4f;
    private const float OuterAlpha = 0.35f;
    private const float MiddleAlpha = 0.4f;
    private const float InnerAlpha = 0.45f;
    private const float MiddleSize = 0.72f;
    private const float InnerSize = 0.42f;
    private const int GlowLayers = 4;
    private const float GlowRadius = 42.0f;
    private const float GlowStep = 8.0f;
    private const float GlowAlpha = 0.08f;
    private static readonly Vector2 GlowStretch = new(0.85f, 1.3f);
    private const int Streaks = 8;
    private const float StreakSpeed = 0.9f;
    private const float StreakLength = 14.0f;
    private const float StreakWidth = 2.0f;
    private const float StreakAlpha = 0.5f;
    private const int Sparks = 8;
    private const float SparkSize = 4.0f;
    private const float SparkSpeed = 0.6f;
    private const float RiseHeight = 100.0f;
    private const float SparkAlpha = 0.5f;
    // Höhe jedes Zungenpunkts als Anteil der Zungenlänge: nach oben blendet die Zunge aus.
    private static readonly float[] TongueHeights = { 0.0f, 0.35f, 0.55f, 0.7f, 1.0f, 0.62f, 0.45f, 0.25f, 0.0f };
    private static readonly Color OutlineColor = new(0.3f, 0.14f, 0.04f);
    private static readonly Color OuterColor = new(0.95f, 0.55f, 0.15f);
    private static readonly Color MiddleColor = new(1.0f, 0.82f, 0.25f);
    private static readonly Color InnerColor = new(1.0f, 0.96f, 0.78f);
    private static readonly Color EspressoOutlineColor = new(0.15f, 0.07f, 0.02f);
    private static readonly Color EspressoOuterColor = new(0.6f, 0.34f, 0.1f);
    private static readonly Color EspressoMiddleColor = new(0.85f, 0.6f, 0.2f);
    private static readonly Color EspressoInnerColor = new(1.0f, 0.88f, 0.6f);

    /// <summary>True, solange der Buff läuft. Der Wechsel auf true löst das Aufladen aus.</summary>
    public bool IsActive { get; set; }

    /// <summary>Espresso: dunklere Goldbraun-Töne.</summary>
    public bool IsEspresso { get; set; }

    /// <summary>Höchste Waffen-Level: eine breitere, blasse Zungenschicht außen herum.</summary>
    public bool IsWide { get; set; }

    private double _time;
    private double _charge;
    private bool _wasActive;
    private bool _isDrawn;

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZAsRelative = false;
        ZIndex = AuraZ;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        if (IsActive && !_wasActive)
        {
            _charge = ChargeSeconds;
        }

        _wasActive = IsActive;
        if (IsActive)
        {
            float surge = Surge();
            _charge = Mathf.Max(0.0, _charge - delta);
            _time += delta * (1.0 + ChargeSpeedUp * surge);
        }

        // Ein letztes Mal nach dem Ende, damit die Aura verschwindet.
        if (IsActive || _isDrawn)
        {
            QueueRedraw();
        }

        _isDrawn = IsActive;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (!IsActive)
        {
            return;
        }

        float surge = Surge();
        float time = (float)_time;
        float pulse = (1.0f + PulseAmount * Mathf.Sin(time * PulseSpeed)) * (1.0f + ChargeGrowth * surge);
        float boost = ChargeAlphaBoost * surge;
        (Color outline, Color outer, Color middle, Color inner) = IsEspresso
            ? (EspressoOutlineColor, EspressoOuterColor, EspressoMiddleColor, EspressoInnerColor)
            : (OutlineColor, OuterColor, MiddleColor, InnerColor);

        // Weiches Leuchten als stehendes Oval hinter der Körpermitte.
        DrawSetTransform(Vector2.Zero, 0.0f, GlowStretch * pulse);
        for (int i = 0; i < GlowLayers; i++)
        {
            DrawCircle(Vector2.Zero, GlowRadius - GlowStep * i, new Color(middle, GlowAlpha + boost * 0.3f));
        }

        // Die Zungen pulsieren vor allem in der Höhe.
        // Die Zungen beginnen am Boden unter den Füßen (Sprite 128 px hoch, Füße bei etwa +56 px).
        DrawSetTransform(new Vector2(0.0f, BaseY), 0.0f, new Vector2(1.0f + (pulse - 1.0f) * 0.5f, pulse));
        if (IsWide)
        {
            DrawTongues(WideFactor, outer, WideAlpha + boost, time, 1.0f);
        }

        DrawTongues(OutlineFactor, outline, OutlineAlpha, time, 0.0f);
        DrawTongues(1.0f, outer, OuterAlpha + boost, time, 0.0f);
        DrawTongues(MiddleSize, middle, MiddleAlpha + boost, time, 2.0f);
        DrawTongues(InnerSize, inner, InnerAlpha + boost, time, 4.0f);

        DrawSetTransform(Vector2.Zero, 0.0f, Vector2.One);
        DrawRising(inner, middle, time);
    }

    private float Surge() => Mathf.Clamp((float)(_charge / ChargeSeconds), 0.0f, 1.0f);

    // Eine Reihe gezackter Zungen nebeneinander, in der Mitte höher als außen. Jede flackert und weht in eigener Phase.
    private void DrawTongues(float size, Color color, float alpha, float time, float phase)
    {
        var tint = new Color(color, Mathf.Clamp(alpha, 0.0f, 1.0f));
        for (int i = 0; i < Tongues; i++)
        {
            float u = (float)i / (Tongues - 1) * 2.0f - 1.0f;
            float flicker = 1.0f + FlickerAmount * Mathf.Sin(time * FlickerSpeed + i * 1.7f + phase);
            float length = TongueLength * (1.0f - 0.3f * u * u) * size * flicker;
            float sway = Mathf.Sin(time * FlickerSpeed * 0.7f + i * 2.3f + phase) * TongueSway;
            float fan = u * HalfWidth * (1.0f - BaseFraction) * size;
            float width = TongueWidth * size;
            var root = new Vector2(u * HalfWidth * BaseFraction * size, 0.0f);
            // Zacken auf beiden Seiten, die Zacke der einen Seite sitzt höher als die der anderen.
            Vector2[] points =
            {
                root + new Vector2(-width, 0.0f),
                root + new Vector2(-width * 0.55f + sway * 0.3f, -length * 0.35f),
                root + new Vector2(-width * 1.0f + sway * 0.5f, -length * 0.55f),
                root + new Vector2(-width * 0.2f + sway * 0.8f, -length * 0.7f),
                root + new Vector2(sway, -length),
                root + new Vector2(width * 0.35f + sway * 0.7f, -length * 0.62f),
                root + new Vector2(width * 0.9f + sway * 0.45f, -length * 0.45f),
                root + new Vector2(width * 0.5f + sway * 0.25f, -length * 0.25f),
                root + new Vector2(width, 0.0f),
            };
            var colors = new Color[points.Length];
            for (int p = 0; p < colors.Length; p++)
            {
                // Äußere Zungen neigen sich mit der Höhe stärker nach außen.
                points[p].X += fan * TongueHeights[p];
                colors[p] = new Color(color, tint.A * (1.0f - TongueHeights[p]));
            }

            DrawPolygon(points, colors);
        }
    }

    // Energiestreifen und Funken strömen nach oben und blenden oben aus.
    private void DrawRising(Color streak, Color spark, float time)
    {
        for (int i = 0; i < Streaks; i++)
        {
            float rise = Mathf.PosMod(time * StreakSpeed + i * 0.37f, 1.0f);
            float x = ((i + 0.5f) / Streaks * 2.0f - 1.0f) * HalfWidth * Mathf.Lerp(BaseFraction, 1.0f, rise);
            float y = BaseY - rise * RiseHeight;
            DrawLine(new Vector2(x, y), new Vector2(x, y - StreakLength),
                new Color(streak, StreakAlpha * Mathf.Sin(Mathf.Pi * rise)), StreakWidth);
        }

        var size = new Vector2(SparkSize, SparkSize);
        for (int i = 0; i < Sparks; i++)
        {
            float rise = Mathf.PosMod(time * SparkSpeed + (float)i / Sparks, 1.0f);
            // Gleichmäßig und symmetrisch über die Breite verteilt, damit die Aura mittig bleibt.
            float x = (((i * 5) % Sparks + 0.5f) / Sparks * 2.0f - 1.0f) * HalfWidth * Mathf.Lerp(BaseFraction, 1.0f, rise) * 1.3f + Mathf.Sin(time * 3.0f + i) * 3.0f;
            var spot = new Vector2(x, BaseY - rise * (RiseHeight + 40.0f));
            DrawRect(new Rect2(spot - size / 2.0f, size), new Color(spark, SparkAlpha * Mathf.Sin(Mathf.Pi * rise)));
        }
    }
}
