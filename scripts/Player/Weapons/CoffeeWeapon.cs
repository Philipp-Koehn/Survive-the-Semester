using Godot;

/// <summary>
/// Kaffeebecher (Story 018, design/waffen-konzept.md, 3.6): macht keinen Schaden. Ist er gewählt und bereit,
/// wird er getrunken: mehr Schaden, kürzere Angriffs-Cooldowns, etwas Schild zurück. Der Buff liegt beim
/// <see cref="PlayerStats"/> und bleibt nach einem Waffenwechsel. Der Cooldown beginnt beim Trinken und wird
/// vom Buff nicht verkürzt.
/// Ultimate "Koffeinschock": längerer Buff, mehr Lauftempo und keine Verlangsamung.
/// Solange der Buff läuft, ist er als brauner Ring mit Dampf um den Spieler zu sehen, beim Koffeinschock
/// zusätzlich mit goldenem Ring und kreisenden Blitzen.
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Espresso (A) oder Milchkaffee (B),
/// Knoten 3 Wachmacher (A) oder Thermobecher (B).
/// </summary>
public partial class CoffeeWeapon : Weapon
{
    // Nur Aussehen.
    private const float RingRadius = 68.0f;
    private const float RingWidth = 5.0f;
    private const float InnerRingWidth = 2.0f;
    private const float RingFillAlpha = 0.18f;
    private const float ShockRingGap = 8.0f;
    private const float ShockRingWidth = 3.0f;
    private const int RingSegments = 48;
    private const int SteamCount = 3;
    private const float SteamSpacing = 18.0f;
    private const float SteamHeight = 34.0f;
    private const float SteamSpeed = 1.2f;
    private const float SteamScale = 1.8f;
    private const double SteamFrameSeconds = 0.2;
    private const int BoltCount = 5;
    private const float BoltRadius = 84.0f;
    private const float BoltScale = 2.0f;
    private const float BoltTurnsPerSecond = 0.5f;
    private const double BoltFrameSeconds = 0.07;
    private static readonly Color CoffeeColor = new(0.55f, 0.32f, 0.14f);
    private static readonly Color CreamColor = new(0.97f, 0.88f, 0.7f);
    private static readonly Color ShockColor = new(1.0f, 0.78f, 0.15f);
    private static readonly Color EspressoColor = new(0.28f, 0.1f, 0.04f);
    private static readonly Color EspressoRimColor = new(0.9f, 0.2f, 0.1f);
    private static readonly Color MilkColor = new(1.0f, 0.97f, 0.9f);
    private static readonly Color AwakeColor = new(1.0f, 0.95f, 0.2f);
    private static readonly Color ThermoColor = new(0.55f, 0.8f, 1.0f);
    private const double HealFlashSeconds = 1.0;
    private const int HealPlusCount = 4;
    private const float HealPlusSize = 9.0f;
    private const float HealPlusWidth = 5.0f;
    private const float HealPlusSpacing = 26.0f;
    private const float HealRise = 40.0f;
    private const int AwakeRays = 12;
    private const float AwakeRayLength = 12.0f;
    private const float AwakeRayWidth = 3.0f;
    private const double DrinkSymbolSeconds = 1.4;
    private const int ThermoSides = 6;
    private const float ThermoGap = 20.0f;
    private const float ThermoWidth = 5.0f;

    /// <summary>Bildfolge des Dampfs über dem Spieler. Leer = kein Dampf.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> SteamTextures { get; set; } = new();

    /// <summary>Koffeinschock: Bildfolge der Blitze um den Spieler. Leer = keine Blitze.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> BoltTextures { get; set; } = new();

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

    /// <summary>Espresso: Schadensfaktor des Buffs statt <see cref="BuffDamageMultiplier"/>.</summary>
    [ExportGroup("Skilltree")]
    [Export]
    public float EspressoDamageMultiplier { get; set; } = 1.5f;

    /// <summary>Espresso: so viele Sekunden ist der Buff kürzer.</summary>
    [Export]
    public double EspressoDurationPenalty { get; set; } = 2.0;

    /// <summary>Milchkaffee: so viel Leben heilt ein Schluck.</summary>
    [Export]
    public int MilkCoffeeHeal { get; set; } = 15;

    /// <summary>Wachmacher: zusätzliche Krit-Chance während des Buffs.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float WakeUpCritBonus { get; set; } = 0.1f;

    /// <summary>Thermobecher: Anteil, um den der Schaden am Spieler während des Buffs sinkt.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float ThermoDamageReduction { get; set; } = 0.25f;

    private double _steamTime;
    private double _healFlashLeft;
    private bool _wasBuffed;

    /// <inheritdoc/>
    protected override bool UsesAttackCooldownBuff => false;

    /// <inheritdoc/>
    public override void _Ready()
    {
        TextureFilter = WeaponArt.Filter;
    }

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        if (Stats == null || Stats.IsDead)
        {
            return false;
        }

        bool espresso = HasSkill(2, SkillSide.A);
        double duration = (HasUltimate ? UltimateBuffDuration : BuffDuration + BuffDurationPerLevel * (Level - 1))
            + SkillDurationBonus - (espresso ? EspressoDurationPenalty : 0.0);
        Stats.ApplyBuff(
            duration,
            espresso ? EspressoDamageMultiplier : BuffDamageMultiplier,
            BuffCooldownMultiplier,
            HasUltimate ? UltimateMoveSpeedMultiplier : 1.0f,
            slowImmune: HasUltimate);
        Stats.SetBuffExtras(
            HasSkill(3, SkillSide.A) ? WakeUpCritBonus : 0.0f,
            HasSkill(3, SkillSide.B) ? 1.0f - ThermoDamageReduction : 1.0f);
        if (HasSkill(2, SkillSide.B))
        {
            Stats.Heal(MilkCoffeeHeal);
            _healFlashLeft = HealFlashSeconds;
        }

        Stats.RestoreShield(ShieldRestore + ShieldRestorePerLevel * (Level - 1));
        ShowSkillAbovePlayer(2, seconds: DrinkSymbolSeconds);
        ShowSkillAbovePlayer(3, seconds: DrinkSymbolSeconds);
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
            _healFlashLeft -= delta;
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

        bool espresso = HasSkill(2, SkillSide.A);
        Color ring = espresso ? EspressoColor : CoffeeColor;
        DrawCircle(Vector2.Zero, RingRadius, new Color(ring, RingFillAlpha));
        DrawArc(Vector2.Zero, RingRadius, 0.0f, Mathf.Tau, RingSegments, ring, RingWidth);
        Color rim = espresso ? EspressoRimColor : HasSkill(2, SkillSide.B) ? MilkColor : CreamColor;
        DrawArc(Vector2.Zero, RingRadius - RingWidth, 0.0f, Mathf.Tau, RingSegments, rim, InnerRingWidth);

        if (HasSkill(3, SkillSide.A))
        {
            DrawAwake();
        }

        if (HasSkill(3, SkillSide.B))
        {
            // Sechseck wie eine Thermowand.
            DrawArc(Vector2.Zero, RingRadius + ThermoGap, 0.0f, Mathf.Tau, ThermoSides + 1, ThermoColor, ThermoWidth);
        }

        if (_healFlashLeft > 0)
        {
            DrawHeal();
        }

        // Koffeinschock (Immunität gibt es nur mit Ultimate).
        if (Stats.IsSlowImmune)
        {
            DrawShock();
        }

        DrawSteam();
    }

    // Wachmacher: kurze gelbe Strahlen außen am Ring.
    private void DrawAwake()
    {
        for (int i = 0; i < AwakeRays; i++)
        {
            Vector2 outward = Vector2.FromAngle(Mathf.Tau * i / AwakeRays);
            DrawLine(outward * RingRadius, outward * (RingRadius + AwakeRayLength), AwakeColor, AwakeRayWidth);
        }
    }

    // Milchkaffee: helle Pluszeichen steigen nach dem Trinken auf.
    private void DrawHeal()
    {
        float progress = 1.0f - (float)(_healFlashLeft / HealFlashSeconds);
        var color = new Color(MilkColor, 1.0f - progress);
        for (int i = 0; i < HealPlusCount; i++)
        {
            var center = new Vector2((i - (HealPlusCount - 1) / 2.0f) * HealPlusSpacing,
                -progress * HealRise - (i % 2) * HealPlusSize);
            DrawLine(center + Vector2.Left * HealPlusSize, center + Vector2.Right * HealPlusSize, color, HealPlusWidth);
            DrawLine(center + Vector2.Up * HealPlusSize, center + Vector2.Down * HealPlusSize, color, HealPlusWidth);
        }
    }

    // Goldener Ring und Blitze, die um den Spieler kreisen und flackern.
    private void DrawShock()
    {
        DrawArc(Vector2.Zero, RingRadius + ShockRingGap, 0.0f, Mathf.Tau, RingSegments, ShockColor, ShockRingWidth);
        if (BoltTextures.Count == 0)
        {
            return;
        }

        for (int i = 0; i < BoltCount; i++)
        {
            float turn = (float)_steamTime * BoltTurnsPerSecond + (float)i / BoltCount;
            Texture2D frame = WeaponArt.LoopFrame(BoltTextures, _steamTime, BoltFrameSeconds, i);
            WeaponArt.DrawCentered(this, frame, Vector2.FromAngle(Mathf.Tau * turn) * BoltRadius, scale: BoltScale);
        }
    }

    // Dampffahnen, die über dem Spieler aufsteigen und verblassen.
    private void DrawSteam()
    {
        if (SteamTextures.Count == 0)
        {
            return;
        }

        for (int i = 0; i < SteamCount; i++)
        {
            float rise = Mathf.PosMod((float)_steamTime * SteamSpeed + (float)i / SteamCount, 1.0f);
            var center = new Vector2((i - (SteamCount - 1) / 2.0f) * SteamSpacing, -RingRadius - rise * SteamHeight);
            Texture2D frame = WeaponArt.LoopFrame(SteamTextures, _steamTime, SteamFrameSeconds, i);
            WeaponArt.DrawCentered(this, frame, center, 1.0f - rise, SteamScale);
        }
    }
}
