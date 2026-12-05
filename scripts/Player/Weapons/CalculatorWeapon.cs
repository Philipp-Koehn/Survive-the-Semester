using System.Collections.Generic;
using Godot;

/// <summary>
/// Taschenrechner (design/waffen-konzept.md, 3.2): ein Puls trifft alle Gegner im Radius um den Spieler.
/// Ultimate "Nachleuchten" (Story 014): jeder Puls lässt ein <see cref="AfterglowField"/> liegen.
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Nachrechnen (A) oder Wurzelziehen (B),
/// Knoten 3 Zinseszins (A) oder Solarzelle (B). Der zweite Puls des Nachrechnens ist ein vollwertiger Puls,
/// Knoten 3 und das Ultimate wirken auch bei ihm.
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

    /// <summary>Nachrechnen: Sekunden zwischen dem Puls und dem zweiten.</summary>
    [ExportGroup("Skilltree")]
    [Export]
    public double EchoDelay { get; set; } = 0.3;

    /// <summary>Nachrechnen: Anteil des Pulsschadens beim zweiten Puls.</summary>
    [Export(PropertyHint.Range, "0,1,0.05,or_greater")]
    public float EchoDamageFraction { get; set; } = 0.4f;

    /// <summary>Wurzelziehen: Tempo-Faktor der Getroffenen.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float RootSlowFactor { get; set; } = 0.7f;

    /// <summary>Wurzelziehen: Sekunden, die die Bremse hält.</summary>
    [Export]
    public double RootSlowDuration { get; set; } = 1.0;

    /// <summary>Zinseszins: zusätzlicher Anteil Pulsschaden je getroffenem Gegner.</summary>
    [Export]
    public float CompoundBonusPerHit { get; set; } = 0.05f;

    /// <summary>Zinseszins: höchster zusätzlicher Anteil.</summary>
    [Export]
    public float CompoundMaxBonus { get; set; } = 0.5f;

    /// <summary>Solarzelle: so viele Treffer braucht ein Puls.</summary>
    [Export]
    public int SolarMinHits { get; set; } = 3;

    /// <summary>Solarzelle: nachgeladener Schild.</summary>
    [Export]
    public int SolarShield { get; set; } = 2;

    // Nur Aussehen.
    private const float HitSignScale = 1.0f;
    private const double HitSignSeconds = 0.4;
    private const float HitSignRise = 16.0f;
    private const float HitSignSpread = 8.0f;
    private static readonly Color CompoundGoldColor = new(1.0f, 0.82f, 0.15f);

    // Nachrechnen: der ausstehende zweite Puls.
    private double _echoLeft;
    private int _echoDamage;

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        // Läuft auch nach einem Waffenwechsel zu Ende und steht in der Pause still.
        if (_echoLeft > 0)
        {
            _echoLeft -= delta;
            if (_echoLeft <= 0)
            {
                Pulse(_echoDamage, PulseColor, true);
            }
        }

        base._PhysicsProcess(delta);
    }

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        if (FindNearestEnemy() == null)
        {
            return false;
        }

        int hitDamage = RollHitDamage();
        Pulse(hitDamage, PulseColor);
        if (HasSkill(2, SkillSide.A))
        {
            _echoLeft = EchoDelay;
            _echoDamage = Mathf.Max(1, Mathf.RoundToInt(hitDamage * EchoDamageFraction));
        }

        SoundManager.PlayWennDa("taschenrechner");
        return true;
    }

    // Ein Puls um die aktuelle Position mit allen Skilltree-Effekten.
    private void Pulse(int damage, Color color, bool echo = false)
    {
        var hits = new List<Node2D>();
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is Node2D enemy
                && !enemy.IsQueuedForDeletion()
                && GlobalPosition.DistanceTo(enemy.GlobalPosition) <= Range
                && enemy.HasMethod("TakeDamage"))
            {
                hits.Add(enemy);
            }
        }

        string caption = null;
        if (HasSkill(3, SkillSide.A) && hits.Count > 0)
        {
            float bonus = Mathf.Min(CompoundMaxBonus, CompoundBonusPerHit * hits.Count);
            damage = Mathf.RoundToInt(damage * (1.0f + bonus));
            caption = $"+{Mathf.RoundToInt(bonus * 100.0f)} %";
            // Zinseszins: je höher der Bonus, desto goldener die Welle.
            color = PulseColor.Lerp(CompoundGoldColor, CompoundMaxBonus > 0.0f ? bonus / CompoundMaxBonus : 0.0f);
        }

        for (int i = 0; i < hits.Count; i++)
        {
            Node2D hit = hits[i];
            // Ort vor dem Treffer merken: der Gegner kann daran sterben.
            Vector2 hitPosition = hit.GlobalPosition;
            hit.Call("TakeDamage", damage);
            if (SymbolTextures.Count > 0)
            {
                // Je Treffer ein anderes Rechenzeichen, leicht versetzt, damit sie sich nicht decken.
                var offset = new Vector2((i % 3 - 1) * HitSignSpread, 0.0f);
                SpriteBurst.Spawn(this, hitPosition + offset, new[] { SymbolTextures[i % SymbolTextures.Count] },
                    HitSignScale, HitSignSeconds, Vector2.Up * HitSignRise);
            }

            if (HasSkill(2, SkillSide.B) && hit is Enemy enemy)
            {
                TimedSlow.Apply(enemy, "wurzelziehen", RootSlowFactor, RootSlowDuration);
                StateMark.Apply(enemy, StateMarkKind.Root, RootSlowDuration);
            }
        }

        if (HasSkill(3, SkillSide.B) && hits.Count >= SolarMinHits)
        {
            Stats?.RestoreShield(SolarShield);
            caption = $"+{SolarShield} Schild";
            SolarDots.Spawn(this);
        }

        if (HasUltimate)
        {
            LeaveAfterglow(damage);
        }

        // "Top level": die Welle bleibt dort, wo der Puls getroffen hat.
        AddChild(new CalculatorPulseWave
        {
            TopLevel = true,
            Position = GlobalPosition,
            Radius = Range,
            SymbolTextures = SymbolTextures,
            WaveColor = color,
            Caption = caption,
            Echo = echo,
        });
        ShowFlash();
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
