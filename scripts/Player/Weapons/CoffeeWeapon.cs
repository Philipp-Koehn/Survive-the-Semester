using Godot;

/// <summary>
/// Kaffeebecher (Story 018, design/waffen-konzept.md, 3.6): macht keinen Schaden. Ist er gewählt und bereit,
/// wird er getrunken: mehr Schaden, kürzere Angriffs-Cooldowns, etwas Schild zurück. Der Buff liegt beim
/// <see cref="PlayerStats"/> und bleibt nach einem Waffenwechsel. Der Cooldown beginnt beim Trinken und wird
/// vom Buff nicht verkürzt.
/// Ultimate "Koffeinschock": längerer Buff, mehr Lauftempo und keine Verlangsamung.
/// Solange der Buff läuft, ist er als brauner Ring mit Dampf um den Spieler zu sehen.
/// </summary>
public partial class CoffeeWeapon : Weapon
{
    // Nur Aussehen.
    private const float RingRadius = 40.0f;
    private const float SteamHeight = 34.0f;
    private const float SteamSpeed = 1.2f;
    private static readonly Color CoffeeColor = new(0.55f, 0.32f, 0.14f);
    private static readonly Color ShockColor = new(1.0f, 0.65f, 0.1f);
    private static readonly Color SteamColor = new(0.95f, 0.92f, 0.88f);

    /// <summary>Buff-Dauer in Sekunden auf Level 1.</summary>
    [Export]
    public double BuffDuration { get; set; } = 5.0;

    /// <summary>So viele Sekunden dauert der Buff je weiterem Level länger.</summary>
    [Export]
    public double BuffDurationPerLevel { get; set; } = 0.5;

    /// <summary>Koffeinschock: Buff-Dauer mit Ultimate in Sekunden.</summary>
    [Export]
    public double UltimateBuffDuration { get; set; } = 8.0;

    /// <summary>Faktor auf den Waffenschaden während des Buffs.</summary>
    [Export]
    public float BuffDamageMultiplier { get; set; } = 1.25f;

    /// <summary>Faktor auf Angriffs-Cooldowns, die während des Buffs beginnen.</summary>
    [Export]
    public float BuffCooldownMultiplier { get; set; } = 0.8f;

    /// <summary>So viel Schild füllt ein Schluck auf Level 1 auf.</summary>
    [Export]
    public int ShieldRestore { get; set; } = 8;

    /// <summary>So viel Schild mehr je weiterem Level.</summary>
    [Export]
    public int ShieldRestorePerLevel { get; set; } = 2;

    /// <summary>Koffeinschock: Faktor auf das Lauftempo während des Buffs.</summary>
    [Export]
    public float UltimateMoveSpeedMultiplier { get; set; } = 1.3f;

    private double _steamTime;
    private bool _wasBuffed;

    /// <inheritdoc/>
    protected override bool UsesAttackCooldownBuff => false;

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        if (Stats == null || Stats.IsDead)
        {
            return false;
        }

        Stats.ApplyBuff(
            HasUltimate ? UltimateBuffDuration : BuffDuration + BuffDurationPerLevel * (Level - 1),
            BuffDamageMultiplier,
            BuffCooldownMultiplier,
            HasUltimate ? UltimateMoveSpeedMultiplier : 1.0f,
            slowImmune: HasUltimate);
        Stats.RestoreShield(ShieldRestore + ShieldRestorePerLevel * (Level - 1));
        SoundManager.PlayWennDa("kaffee");
        return true;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);

        bool buffed = Stats?.IsBuffActive ?? false;
        if (buffed)
        {
            _steamTime += delta;
        }

        // Ein letztes Mal nach dem Ende, damit der Ring verschwindet.
        if (buffed || _wasBuffed)
        {
            QueueRedraw();
        }

        _wasBuffed = buffed;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (!(Stats?.IsBuffActive ?? false))
        {
            return;
        }

        DrawCircle(Vector2.Zero, RingRadius, new Color(CoffeeColor, 0.18f));
        DrawArc(Vector2.Zero, RingRadius, 0.0f, Mathf.Tau, 48, CoffeeColor, 5.0f);

        // Koffeinschock: zweiter Ring (Immunität gibt es nur mit Ultimate).
        if (Stats.IsSlowImmune)
        {
            DrawArc(Vector2.Zero, RingRadius + 8.0f, 0.0f, Mathf.Tau, 48, ShockColor, 3.0f);
        }

        // Drei Dampffahnen, die über dem Spieler aufsteigen und verblassen.
        for (int i = 0; i < 3; i++)
        {
            float rise = Mathf.PosMod((float)_steamTime * SteamSpeed + i / 3.0f, 1.0f);
            var basePosition = new Vector2((i - 1) * 14.0f, -RingRadius - rise * SteamHeight);
            var color = new Color(SteamColor, 1.0f - rise);
            DrawPolyline(
                new[]
                {
                    basePosition,
                    basePosition + new Vector2(4.0f, -5.0f),
                    basePosition + new Vector2(-4.0f, -11.0f),
                    basePosition + new Vector2(0.0f, -16.0f),
                },
                color,
                3.0f);
        }
    }
}
