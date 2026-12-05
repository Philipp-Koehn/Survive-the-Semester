using Godot;

/// <summary>
/// Kaffeebecher (Story 018, design/waffen-konzept.md, 3.6): macht keinen Schaden. Ist er gewählt und bereit,
/// wird er getrunken: mehr Schaden, kürzere Angriffs-Cooldowns, etwas Schild zurück. Der Buff liegt beim
/// <see cref="PlayerStats"/> und bleibt nach einem Waffenwechsel. Der Cooldown beginnt beim Trinken und wird
/// vom Buff nicht verkürzt.
/// Ultimate "Koffeinschock": längerer Buff, mehr Lauftempo und keine Verlangsamung.
/// Solange der Buff läuft, ist er als flackernde Aufpump-Aura (<see cref="CoffeeAura"/>) hinter dem Spieler und mit Dampf zu sehen, beim Koffeinschock
/// zusätzlich mit kurzen Blitzlinien um die Figur.
/// Waffen-Level (Story 028, nur Optik): 1 / 2 / 3 / 3 Dampfschwaden, auf der höchsten Level eine breitere Aura.
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Espresso (A) oder Milchkaffee (B),
/// Knoten 3 Wachmacher (A) oder Thermobecher (B).
/// </summary>
public partial class CoffeeWeapon : Weapon
{
    // Nur Aussehen.
    private const float RingRadius = 68.0f;
    private const float SteamSpacing = 18.0f;
    private const float SteamHeight = 34.0f;
    private const float SteamSpeed = 1.2f;
    private const float SteamScale = 1.8f;
    private const double SteamFrameSeconds = 0.2;
    // Koffeinschock: kurze Blitzlinien flackern um die Figur herum (kein Ring).
    private const int BoltSlots = 8;
    private const double BoltCycleSeconds = 0.45;
    private const double BoltVisibleShare = 0.55;
    private const int BoltSegments = 3;
    private const float BoltInnerRadius = 44.0f;
    private const float BoltOuterRadius = 82.0f;
    private const float BoltJitter = 9.0f;
    private const float BoltWidth = 3.0f;
    private const float BoltOutline = 2.0f;
    private static readonly Color BoltColor = new(1.0f, 0.95f, 0.4f);
    private static readonly Color BoltEdgeColor = new(0.55f, 0.4f, 0.0f);
    private static readonly Color MilkColor = new(1.0f, 0.97f, 0.9f);
    private static readonly Color AwakeColor = new(1.0f, 0.95f, 0.2f);
    private const double HealFlashSeconds = 1.0;
    private const int HealPlusCount = 4;
    private const float HealPlusSize = 9.0f;
    private const float HealPlusWidth = 5.0f;
    private const float HealPlusSpacing = 26.0f;
    private const float HealRise = 40.0f;
    private const int CupZ = 5;
    private static readonly Vector2 CupSpot = new(-RingRadius, 10.0f);
    private const float CupScale = 1.4f;
    private const float CupAlpha = 0.9f;
    private const float CupBobHeight = 2.5f;
    private const float CupBobSpeed = 3.0f;
    // Wachmacher: kurzes gelbes Funkeln an den Augen (Sprite 128 px hoch, Augen etwa 30 px über der Mitte).
    private const float EyeX = 11.0f;
    private const float EyeY = -30.0f;
    private const double SparkleCycleSeconds = 1.2;
    private const double SparkleVisibleShare = 0.25;
    private const float SparkleSize = 7.0f;
    private const float SparkleWidth = 2.0f;
    private const double DrinkSymbolSeconds = 1.4;
    // Espresso: dunklerer, kräftigerer Dampf.
    private const float EspressoSteamScale = 2.5f;
    private static readonly Color EspressoSteamTint = new(0.45f, 0.32f, 0.25f);
    // Thermobecher: kleiner silberner Schild rechts an der Hüfte, wippt leicht (kein Ring).
    private static readonly Vector2 ShieldSpot = new(36.0f, 12.0f);
    private const float ShieldBobHeight = 2.0f;
    private const float ShieldBobSpeed = 2.5f;
    private const float ShieldEdgeWidth = 2.0f;
    private static readonly Vector2[] ShieldShape =
        { new(-10, -12), new(10, -12), new(10, 3), new(0, 14), new(-10, 3) };
    private static readonly Vector2[] ShieldInner =
        { new(-6, -8), new(6, -8), new(6, 2), new(0, 9), new(-6, 2) };
    private static readonly Color ShieldSilver = new(0.78f, 0.82f, 0.88f);
    private static readonly Color ShieldBlue = new(0.55f, 0.8f, 1.0f);
    private static readonly Color ShieldEdge = new(0.25f, 0.3f, 0.4f);

    /// <summary>Bildfolge des Dampfs über dem Spieler. Leer = kein Dampf.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> SteamTextures { get; set; } = new();

    /// <summary>Story 033: Thermobecher mit Schild, der als Schutz am Ring schwebt, solange der Buff läuft. Leer = keiner.</summary>
    [Export]
    public Texture2D CupTexture { get; set; }

    /// <summary>Story 028 (nur Optik): so viele Dampfschwaden steigen auf Level 1 auf.</summary>
    [Export]
    public int SteamCount { get; set; } = 1;

    /// <summary>Nur Optik: so viele Dampfschwaden mehr je weiterem Level.</summary>
    [Export]
    public int SteamCountPerLevel { get; set; } = 1;

    /// <summary>Nur Optik: so viele Dampfschwaden steigen höchstens auf.</summary>
    [Export]
    public int MaxSteamCount { get; set; } = 3;

    /// <summary>Nur Optik: ab diesem Level ist die Aura des Buffs breiter.</summary>
    [Export(PropertyHint.Range, "1,10,1,or_greater")]
    public int SecondRingFromLevel { get; set; } = 4;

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
    private CoffeeAura _aura;

    /// <inheritdoc/>
    protected override bool UsesAttackCooldownBuff => false;

    /// <inheritdoc/>
    public override void _Ready()
    {
        TextureFilter = WeaponArt.Filter;
        // Über den Gegnern, damit der Becher nicht verdeckt wird.
        ZIndex = CupZ;
        _aura = new CoffeeAura();
        AddChild(_aura);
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
        // Espresso (2A) und Wachmacher (3A) zeigen sich durch ihre eigenen Effekte, kein Symbol.
        if (!espresso)
        {
            ShowSkillAbovePlayer(2, seconds: DrinkSymbolSeconds);
        }

        if (!HasSkill(3, SkillSide.A))
        {
            ShowSkillAbovePlayer(3, seconds: DrinkSymbolSeconds);
        }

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

        _aura.IsActive = buffed;
        _aura.IsEspresso = HasSkill(2, SkillSide.A);
        _aura.IsWide = Level >= SecondRingFromLevel;

        // Ein letztes Mal nach dem Ende, damit die Überlagerungen verschwinden.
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

        if (HasSkill(3, SkillSide.A))
        {
            DrawAwake();
        }

        if (HasSkill(3, SkillSide.B))
        {
            DrawThermoShield();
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

        // Der Thermobecher sitzt links auf Hüfthöhe außen am Ring und wippt leicht.
        if (CupTexture != null)
        {
            Vector2 cup = CupSpot
                + Vector2.Down * (Mathf.Sin((float)_steamTime * CupBobSpeed) * CupBobHeight);
            WeaponArt.DrawCentered(this, CupTexture, cup, CupAlpha, CupScale);
        }
    }

    // Wachmacher: ein kurzes gelbes Funkeln (kleiner Stern) an jedem Auge, in kurzen Abständen.
    private void DrawAwake()
    {
        double phase = _steamTime / SparkleCycleSeconds % 1.0;
        if (phase >= SparkleVisibleShare)
        {
            return;
        }

        float size = SparkleSize * Mathf.Sin(Mathf.Pi * (float)(phase / SparkleVisibleShare));
        foreach (float x in new[] { -EyeX, EyeX })
        {
            var eye = new Vector2(x, EyeY);
            DrawLine(eye + Vector2.Left * size, eye + Vector2.Right * size, AwakeColor, SparkleWidth);
            DrawLine(eye + Vector2.Up * size, eye + Vector2.Down * size, AwakeColor, SparkleWidth);
        }
    }

    // Thermobecher: ein silberner Schild mit blauem Kern vor der Hüfte der Figur.
    private void DrawThermoShield()
    {
        Vector2 offset = ShieldSpot + Vector2.Down * (Mathf.Sin((float)_steamTime * ShieldBobSpeed) * ShieldBobHeight);
        DrawSetTransform(offset, 0.0f, Vector2.One);
        DrawColoredPolygon(ShieldShape, ShieldSilver);
        DrawColoredPolygon(ShieldInner, ShieldBlue);
        DrawPolyline(new[] { ShieldShape[0], ShieldShape[1], ShieldShape[2], ShieldShape[3], ShieldShape[4], ShieldShape[0] },
            ShieldEdge, ShieldEdgeWidth);
        DrawSetTransform(Vector2.Zero, 0.0f, Vector2.One);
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

    // Kurze Blitzlinien an wechselnden Stellen um die Figur; jeder Slot blitzt am Anfang seines Zyklus auf.
    private void DrawShock()
    {
        for (int i = 0; i < BoltSlots; i++)
        {
            double cycle = _steamTime / BoltCycleSeconds + (double)i / BoltSlots;
            if (cycle % 1.0 >= BoltVisibleShare)
            {
                continue;
            }

            // Der Zyklus-Zähler bestimmt Winkel und Zacken, so bleibt ein Blitz für seine Dauer stehen.
            int seed = (int)cycle * BoltSlots + i;
            Vector2 direction = Vector2.FromAngle(Mathf.Tau * Hash(seed));
            var points = new Vector2[BoltSegments + 1];
            for (int p = 0; p <= BoltSegments; p++)
            {
                float radius = Mathf.Lerp(BoltInnerRadius, BoltOuterRadius, (float)p / BoltSegments);
                float side = p == 0 || p == BoltSegments ? 0.0f : (Hash(seed * 7 + p) - 0.5f) * 2.0f * BoltJitter;
                points[p] = direction * radius + direction.Orthogonal() * side;
            }

            DrawPolyline(points, BoltEdgeColor, BoltWidth + BoltOutline);
            DrawPolyline(points, BoltColor, BoltWidth);
        }
    }

    // Gleichmäßig wirkender Zufall zwischen 0 und 1, gleich für gleiche Eingabe.
    private static float Hash(int value) => Mathf.PosMod(Mathf.Sin(value * 12.9898f) * 43758.5453f, 1.0f);

    // Dampffahnen, die über dem Spieler aufsteigen und verblassen.
    private void DrawSteam()
    {
        if (SteamTextures.Count == 0)
        {
            return;
        }

        int count = Mathf.Min(MaxSteamCount, SteamCount + SteamCountPerLevel * (Level - 1));
        bool espresso = HasSkill(2, SkillSide.A);
        for (int i = 0; i < count; i++)
        {
            float rise = Mathf.PosMod((float)_steamTime * SteamSpeed + (float)i / count, 1.0f);
            var center = new Vector2((i - (count - 1) / 2.0f) * SteamSpacing, -RingRadius - rise * SteamHeight);
            Texture2D frame = WeaponArt.LoopFrame(SteamTextures, _steamTime, SteamFrameSeconds, i);
            WeaponArt.DrawCentered(this, frame, center, 1.0f - rise * (espresso ? 0.5f : 1.0f),
                espresso ? EspressoSteamScale : SteamScale, espresso ? EspressoSteamTint : null);
        }
    }
}
