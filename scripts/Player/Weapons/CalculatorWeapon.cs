using Godot;

/// <summary>
/// Taschenrechner (design/waffen-konzept.md, 3.2): ein Puls trifft alle Gegner im Radius um den Spieler.
/// Ultimate "Nachleuchten" (Story 014): jeder Puls lässt ein <see cref="AfterglowField"/> liegen.
/// </summary>
public partial class CalculatorWeapon : Weapon
{
    /// <summary>Kennfarbe des Taschenrechners (Story 025).</summary>
    public static readonly Color PulseColor = new(0.05f, 0.95f, 0.78f);

    // Nur Aussehen des Pulsrings. Sein Außenrand liegt auf der Reichweite.
    private const float RingWidth = 8.0f;
    private const float RingEdgeWidth = 2.0f;
    private const float InnerRingGap = 10.0f;
    private const float InnerRingAlpha = 0.5f;
    private const int RingSegments = 64;
    private static readonly Color RingEdgeColor = new(0.85f, 1.0f, 0.95f);

    /// <summary>Nachleuchten: so viele Sekunden bleibt ein Feld.</summary>
    [Export]
    public double AfterglowDuration { get; set; } = 1.0;

    /// <summary>Nachleuchten: Sekunden zwischen zwei Schadens-Ticks eines Felds.</summary>
    [Export(PropertyHint.Range, "0.05,5,0.05,or_greater")]
    public double AfterglowTickInterval { get; set; } = 0.5;

    /// <summary>Nachleuchten: Anteil des Pulsschadens je Tick, mindestens 1 Schaden.</summary>
    [Export(PropertyHint.Range, "0,1,0.05,or_greater")]
    public float AfterglowDamageFraction { get; set; } = 0.25f;

    /// <summary>Rechenzeichen: fliegen bei jedem Puls heraus und schweben im Nachleuchten-Feld. Leer = keine.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> SymbolTextures { get; set; } = new();

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        if (FindNearestEnemy() == null)
        {
            return false;
        }

        int hitDamage = RollHitDamage();
        DamageEnemies(GetTree(), position => GlobalPosition.DistanceTo(position) <= Range, hitDamage);

        if (HasUltimate)
        {
            LeaveAfterglow(hitDamage);
        }

        // "Top level": die Welle bleibt dort, wo der Puls getroffen hat.
        AddChild(new CalculatorPulseWave
        {
            TopLevel = true,
            Position = GlobalPosition,
            Radius = Range,
            SymbolTextures = SymbolTextures,
        });
        SoundManager.PlayWennDa("taschenrechner");
        ShowFlash();
        return true;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (IsFlashing)
        {
            DrawArc(Vector2.Zero, Range - RingWidth / 2.0f, 0.0f, Mathf.Tau, RingSegments, PulseColor, RingWidth);
            DrawArc(Vector2.Zero, Range - RingEdgeWidth / 2.0f, 0.0f, Mathf.Tau, RingSegments, RingEdgeColor,
                RingEdgeWidth);
            DrawArc(Vector2.Zero, Range - RingWidth - InnerRingGap, 0.0f, Mathf.Tau, RingSegments,
                new Color(PulseColor, InnerRingAlpha), RingEdgeWidth);
        }
    }

    // Das Feld ist "top level", bleibt also an der Pulsstelle. Als Kind der Waffe steht es in der Pause
    // still und läuft weiter, wenn eine andere Waffe gewählt ist.
    private void LeaveAfterglow(int pulseDamage)
    {
        AddChild(new AfterglowField
        {
            TopLevel = true,
            Position = GlobalPosition,
            Radius = Range,
            Duration = AfterglowDuration,
            TickInterval = AfterglowTickInterval,
            TickDamage = Mathf.Max(1, Mathf.RoundToInt(pulseDamage * AfterglowDamageFraction)),
            SymbolTextures = SymbolTextures,
        });
    }
}
