using System.Collections.Generic;
using Godot;

/// <summary>
/// Laptop, "Absturz" (Story 023, design/waffen-konzept.md, 3.3): schießt auf einen Gegner in Reichweite und
/// legt beim Einschlag seiner Hacker-Zahlen (Story 024) an der Trefferstelle eine Slow-Zone (<see cref="CrashZoneChain"/>), deren Radius mit jedem Level
/// wächst. Gegner, die in keiner dieser Zonen stehen, kommen zuerst, der nächste zuerst.
/// Schaden nimmt nur das Ziel.
/// Waffen-Level (Story 028): Zonenradius 80 / 100 / 120 / 140 px, auf der höchsten Level ein Sprung (<see cref="MaxLevelJumps"/>).
/// Ultimate "Netzwerk-Absturz": die Zone springt auf Gegner knapp außerhalb weiter und bildet eine Kette.
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Virus (A) oder Zweiter Tab (B),
/// Knoten 3 Bluescreen (A) oder Backup (B).
/// </summary>
public partial class LaptopWeapon : Weapon
{
    /// <summary>So viele Sekunden bleibt eine Zone liegen.</summary>
    [Export]
    public double ZoneDuration { get; set; } = 2.0;

    /// <summary>Tempo-Faktor für Gegner in einer Zone.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float ZoneSpeedFactor { get; set; } = 0.5f;

    /// <summary>Tempo-Faktor für Bosse in einer Zone.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float BossSpeedFactor { get; set; } = 0.75f;

    /// <summary>Radius der Zone in Pixeln auf Level 1.</summary>
    [Export]
    public float ZoneRadius { get; set; } = 80.0f;

    /// <summary>So viele Pixel wächst der Radius je weiterem Level. Wächst nicht mit der Reichweite.</summary>
    [Export]
    public float ZoneRadiusPerLevel { get; set; } = 20.0f;

    /// <summary>Netzwerk-Absturz: so weit (Pixel ab dem Zonenrand) darf der nächste Gegner entfernt sein.</summary>
    [Export]
    public float JumpRange { get; set; } = 120.0f;

    /// <summary>Netzwerk-Absturz: höchstens so viele Sprünge pro Schuss, also eine Zone mehr.</summary>
    [Export]
    public int MaxJumps { get; set; } = 3;

    /// <summary>Story 028: auf der höchsten Level (ohne Ultimate) so viele Sprünge, also Zonen mehr pro Schuss.</summary>
    [Export]
    public int MaxLevelJumps { get; set; } = 1;

    /// <summary>Flugtempo der Zahlen in Pixeln pro Sekunde.</summary>
    [Export]
    public float ProjectileSpeed { get; set; } = 600.0f;

    /// <summary>Abstand zur Gegnermitte, ab dem die Zahlen treffen.</summary>
    [Export]
    public float ProjectileHitRadius { get; set; } = 16.0f;

    /// <summary>Grafik der fliegenden Null. Leer = Schrift.</summary>
    [Export]
    public Texture2D DigitZeroTexture { get; set; }

    /// <summary>Grafik der fliegenden Eins. Leer = Schrift.</summary>
    [Export]
    public Texture2D DigitOneTexture { get; set; }

    /// <summary>Netzwerk-Absturz: Bildfolge der Datenfunken an Zonen und Verbindungen. Leer = keine Funken.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> SparkTextures { get; set; } = new();

    /// <summary>Virus: Anteil des Waffenschadens (ohne Krit) je Tick, mindestens 1 Schaden.</summary>
    [ExportGroup("Skilltree")]
    [Export(PropertyHint.Range, "0,1,0.05,or_greater")]
    public float VirusDamageFraction { get; set; } = 0.3f;

    /// <summary>Virus: Sekunden zwischen zwei Ticks.</summary>
    [Export(PropertyHint.Range, "0.05,5,0.05,or_greater")]
    public double VirusTickInterval { get; set; } = 1.0;

    /// <summary>Bluescreen: Tempo-Faktor des Ziels, Bosse ausgenommen.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float BluescreenSpeedFactor { get; set; } = 0.1f;

    /// <summary>Bluescreen: Sekunden, die das Ziel fast steht.</summary>
    [Export]
    public double BluescreenDuration { get; set; } = 0.5;

    /// <summary>Backup: Schild je Sekunde, solange der Spieler in einer eigenen Zone steht.</summary>
    [Export]
    public float BackupShieldPerSecond { get; set; } = 2.0f;

    // Absorbs the rounding error of summed frame deltas.
    private const double ChargeTolerance = 1e-4;

    // Nur Aussehen der Backup-Anzeige: Diskette und Ladebalken links neben der Figur, solange sie in der eigenen Zone steht.
    private const float BackupX = -30.0f;
    private const float DiskSize = 14.0f;
    private const float DiskShutterWidth = 8.0f;
    private const float DiskShutterHeight = 4.0f;
    private const float DiskLabelInset = 2.0f;
    private const float DiskLabelHeight = 6.0f;
    private const float BarHeight = 4.0f;
    private const float BarGap = 3.0f;
    private const float BackupAlpha = 0.85f;
    private static readonly Color BackupEdgeColor = new(0.02f, 0.2f, 0.08f);
    private static readonly Color BackupLightColor = new(0.75f, 1.0f, 0.7f);

    private double _backupCharge;
    private bool _backupShown;

    // Die Zonen früherer Schüsse, solange sie liegen.
    private readonly List<CrashZoneChain> _zones = new();

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (HasSkill(3, SkillSide.B))
        {
            ChargeBackup(delta);
        }
    }

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindTarget(null);
        if (target == null)
        {
            return false;
        }

        Shoot(target);
        if (HasSkill(2, SkillSide.B) && FindTarget(target) is Node2D other)
        {
            Shoot(other, true);
        }

        SoundManager.PlayWennDa("laptop");
        return true;
    }

    // Gegner außerhalb aller Zonen zuerst, ohne den bereits gewählten.
    private Node2D FindTarget(Node2D taken)
    {
        return FindNearestEnemy(enemy => enemy != taken && !IsInZone(enemy.GlobalPosition))
            ?? FindNearestEnemy(enemy => enemy != taken);
    }

    private void Shoot(Node2D target, bool asWindow = false)
    {
        // Ein Schadenswurf pro Schuss, beim Abschuss.
        int damage = RollHitDamage();
        AddChild(new DigitProjectile
        {
            TopLevel = true,
            AsWindow = asWindow,
            Position = GlobalPosition,
            Speed = ProjectileSpeed,
            HitRadius = ProjectileHitRadius,
            ZeroTexture = DigitZeroTexture,
            OneTexture = DigitOneTexture,
            Target = target,
            Impact = (hit, position) =>
            {
                if (hit != null && hit.HasMethod("TakeDamage"))
                {
                    hit.Call("TakeDamage", damage);
                    if (HasSkill(3, SkillSide.A) && hit is Enemy enemy && !enemy.IsInGroup("bosses"))
                    {
                        TimedSlow.Apply(enemy, "bluescreen", BluescreenSpeedFactor, BluescreenDuration);
                        StateMark.Apply(enemy, StateMarkKind.Bluescreen, BluescreenDuration);
                    }
                }

                PlaceZones(position);
            },
        });
    }

    private bool IsInZone(Vector2 point)
    {
        _zones.RemoveAll(zone => !IsInstanceValid(zone) || zone.IsQueuedForDeletion());
        foreach (CrashZoneChain zone in _zones)
        {
            if (zone.Covers(point))
            {
                return true;
            }
        }

        return false;
    }

    // Mehrere eigene Zonen übereinander laden nicht schneller.
    private void ChargeBackup(double delta)
    {
        bool inZone = IsInZone(GlobalPosition);
        if (inZone || _backupShown)
        {
            _backupShown = inZone;
            QueueRedraw();
        }

        if (!inZone)
        {
            _backupCharge = 0.0;
            return;
        }

        _backupCharge += BackupShieldPerSecond * delta;
        int whole = (int)(_backupCharge + ChargeTolerance);
        if (whole > 0)
        {
            _backupCharge -= whole;
            Stats?.RestoreShield(whole);
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (!_backupShown)
        {
            return;
        }

        // Diskette, darunter der Ladebalken; er füllt sich mit dem Schild-Nachladen.
        var disk = new Rect2(BackupX - DiskSize / 2.0f, -DiskSize, DiskSize, DiskSize);
        DrawRect(disk.Grow(1.0f), new Color(BackupEdgeColor, BackupAlpha));
        DrawRect(disk, new Color(CrashZoneChain.CrashColor, BackupAlpha));
        DrawRect(new Rect2(disk.GetCenter().X - DiskShutterWidth / 2.0f, disk.Position.Y, DiskShutterWidth,
            DiskShutterHeight), new Color(BackupLightColor, BackupAlpha));
        DrawRect(new Rect2(disk.Position.X + DiskLabelInset, disk.End.Y - DiskLabelHeight,
            DiskSize - DiskLabelInset * 2.0f, DiskLabelHeight), new Color(BackupLightColor, BackupAlpha));

        var bar = new Rect2(disk.Position.X, disk.End.Y + BarGap, DiskSize, BarHeight);
        DrawRect(bar.Grow(1.0f), new Color(BackupEdgeColor, BackupAlpha));
        DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Mathf.Clamp((float)_backupCharge, 0.0f, 1.0f),
            bar.Size.Y)), new Color(CrashZoneChain.CrashColor, BackupAlpha));
    }

    // Auch wenn das Ziel am Treffer gestorben ist, liegt die Zone an der Trefferstelle.
    private void PlaceZones(Vector2 hitPosition)
    {
        float radius = ZoneRadius + ZoneRadiusPerLevel * (Level - 1);
        var centers = new List<Vector2> { hitPosition };
        int jumps = HasUltimate ? MaxJumps : IsMaxLevel ? MaxLevelJumps : 0;
        while (centers.Count <= jumps && FindJumpTarget(centers, radius) is Vector2 next)
        {
            centers.Add(next);
        }

        var zone = new CrashZoneChain
        {
            TopLevel = true,
            Position = hitPosition,
            Centers = centers,
            Radius = radius,
            Duration = ZoneDuration + SkillDurationBonus,
            SpeedFactor = ZoneSpeedFactor,
            BossSpeedFactor = BossSpeedFactor,
            ZeroTexture = DigitZeroTexture,
            OneTexture = DigitOneTexture,
            SparkTextures = HasUltimate ? SparkTextures : null,
            VirusDamage = HasSkill(2, SkillSide.A)
                ? Mathf.Max(1, Mathf.RoundToInt(HitDamageWithoutCrit() * VirusDamageFraction))
                : 0,
            VirusTickInterval = VirusTickInterval,
            VirusSymbol = HasSkill(2, SkillSide.A) ? GetSkillSymbol(2) : null,
        };
        AddChild(zone);
        _zones.Add(zone);
    }

    // Der Gegner außerhalb aller Zonen der Kette, der der letzten Zone am nächsten und in Sprungweite ist.
    private Vector2? FindJumpTarget(List<Vector2> centers, float radius)
    {
        Vector2 from = centers[^1];
        Vector2? nearest = null;
        float nearestDistance = radius + JumpRange;

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Enemy enemy
                || enemy.IsQueuedForDeletion()
                || CrashZoneChain.Covers(centers, radius, enemy.GlobalPosition))
            {
                continue;
            }

            float distance = from.DistanceTo(enemy.GlobalPosition);
            if (distance <= nearestDistance)
            {
                nearest = enemy.GlobalPosition;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
