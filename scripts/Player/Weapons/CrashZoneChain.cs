using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 023: die liegenden Slow-Zonen eines Laptop-Schusses (design/waffen-konzept.md, 3.3), ohne Ultimate
/// eine, mit Ultimate eine Kette. Alle entstehen und enden gemeinsam und bleiben an ihrem Ort. Wer mit dem
/// Mittelpunkt darin steht, wird über <c>Enemy.SetSpeedModifier</c> gebremst, Bosse (Group "bosses") weniger.
/// Quelle der Bremse ist dieser Knoten: Zonen desselben Schusses zählen einmal, bei Zonen anderer Quellen
/// gilt der kleinste Faktor, doppelt gebremst wird nie.
/// Als Kind der Waffe steht der Knoten in der Level-Up-Pause still und bleibt nach einem Waffenwechsel liegen.
/// Macht nur mit der Skilltree-Wahl Virus Schaden (<see cref="VirusDamage"/>). Die Waffe setzt alle Werte; dort sind sie exportiert.
/// </summary>
/// <example>
/// <c>AddChild(new CrashZoneChain { TopLevel = true, Position = hit, Centers = new[] { hit }, Radius = 80,
/// Duration = 2.0, SpeedFactor = 0.5f, BossSpeedFactor = 0.75f });</c>
/// </example>
public partial class CrashZoneChain : Node2D
{
    /// <summary>Farbe des Absturzes: das Grün der Hacker-Zahlen (Story 025).</summary>
    public static readonly Color CrashColor = DigitProjectile.DigitColor;

    // Über dem Boden, unter Spieler und Gegnern.
    private const int ZoneZ = -5;

    // Nur Aussehen. Der Pixelrand liegt mit seiner Außenkante auf dem Radius.
    private const float FillAlpha = 0.16f;
    private const float EdgeBlock = 6.0f;
    private const float EdgeSpacing = 8.0f;
    private const float PixelGrid = 2.0f;
    private const int EdgeLightEvery = 5;
    private const int EdgeSegments = 64;
    private const float LinkOutlineWidth = 9.0f;
    private const float LinkWidth = 4.0f;
    private const float LinkDigitSpacing = 40.0f;
    private const int SparksPerLink = 2;
    private const float LinkSparkCyclesPerSecond = 1.5f;
    private const int SparksPerZone = 3;
    private const float ZoneSparkTurnsPerSecond = 0.25f;
    private const float SparkScale = 1.8f;
    private const double SparkFrameSeconds = 0.08;
    private static readonly Color EdgeDarkColor = new(0.02f, 0.2f, 0.08f);
    private static readonly Color EdgeLightColor = new(0.75f, 1.0f, 0.7f);

    // Einmal angelegt, damit nicht jeder Frame neue StringNames erzeugt.
    private static readonly StringName EnemyGroup = "enemies";
    private static readonly StringName BossGroup = "bosses";

    /// <summary>
    /// Weltpositionen der Zonenmitten in der Reihenfolge der Sprünge. <see cref="Node2D.Position"/> muss
    /// gesetzt sein, sonst stimmt die Anzeige nicht.
    /// </summary>
    public IReadOnlyList<Vector2> Centers { get; init; }

    /// <summary>Radius jeder Zone in Pixeln.</summary>
    public float Radius { get; init; }

    /// <summary>So viele Sekunden bleiben die Zonen liegen.</summary>
    public double Duration { get; init; }

    /// <summary>Tempo-Faktor für Gegner in einer Zone.</summary>
    public float SpeedFactor { get; init; }

    /// <summary>Tempo-Faktor für Bosse in einer Zone.</summary>
    public float BossSpeedFactor { get; init; }

    /// <summary>Grafik der Null in den Verbindungen. Null = Schrift.</summary>
    public Texture2D ZeroTexture { get; init; }

    /// <summary>Grafik der Eins in den Verbindungen. Null = Schrift.</summary>
    public Texture2D OneTexture { get; init; }

    /// <summary>Bildfolge der Funken des Netzwerk-Absturzes. Null oder leer = ohne Ultimate, keine Funken.</summary>
    public IReadOnlyList<Texture2D> SparkTextures { get; init; }

    /// <summary>
    /// Virus (Story 029): Schaden je Tick an jedem Gegner in den Zonen. Der erste Tick kommt nach einem
    /// Intervall. 0 = kein Virus.
    /// </summary>
    public int VirusDamage { get; init; }

    /// <summary>Virus: Sekunden zwischen zwei Ticks. Muss über 0 liegen, wenn es Schaden gibt.</summary>
    public double VirusTickInterval { get; init; }

    /// <summary>Backup (Story 029): zeichnet den Schildring. Das Nachladen macht die Waffe.</summary>
    public bool ShowsBackup { get; init; }

    /// <summary>Virus: Symbol, das in jeder Zone kreist. Null = keins.</summary>
    public Texture2D VirusSymbol { get; init; }

    /// <summary>Backup: Symbol in der Mitte jeder Zone. Null = keins.</summary>
    public Texture2D BackupSymbol { get; init; }

    private const int VirusSymbols = 3;
    private const float VirusSymbolOrbit = 0.55f;
    private const float VirusSymbolTurn = 0.8f;
    private const float ZoneSymbolScale = 0.75f;
    private const float ZoneSymbolAlpha = 0.75f;

    // Nur Aussehen.
    private const float VirusRingInset = 14.0f;
    private const float BackupRingInset = 22.0f;
    private const float SkillRingWidth = 4.0f;
    private const int VirusDashes = 16;
    private static readonly Color VirusColor = new(0.85f, 0.2f, 1.0f);
    private static readonly Color BackupColor = new(0.3f, 0.7f, 1.0f);

    // Absorbs the rounding error of summed frame deltas, so the tick at the very end is not lost.
    private const double TimeTolerance = 1e-6;

    private int _virusTicks;

    private bool HasSparks => SparkTextures != null && SparkTextures.Count > 0;

    private double _elapsed;

    /// <summary>True, wenn der Punkt in einer der Zonen mit diesen Mitten und diesem Radius liegt.</summary>
    public static bool Covers(IReadOnlyList<Vector2> centers, float radius, Vector2 point)
    {
        for (int i = 0; i < centers.Count; i++)
        {
            if (centers[i].DistanceTo(point) <= radius)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True, wenn der Punkt in einer Zone dieses Schusses liegt.</summary>
    public bool Covers(Vector2 point) => Covers(Centers, Radius, point);

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZIndex = ZoneZ;
        TextureFilter = WeaponArt.Filter;
        // Wer beim Treffer schon darin steht, wird sofort gebremst.
        UpdateSlows();
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _elapsed += delta;
        // Die Zahlen der Verbindungen wechseln, die Funken und der Virusring laufen.
        if (Centers.Count > 1 || HasSparks || VirusDamage > 0)
        {
            QueueRedraw();
        }

        if (VirusDamage > 0)
        {
            int ticksDue = (int)((Mathf.Min(_elapsed, Duration) + TimeTolerance) / VirusTickInterval);
            for (; _virusTicks < ticksDue; _virusTicks++)
            {
                Weapon.DamageEnemies(GetTree(), Covers, VirusDamage);
            }
        }

        if (_elapsed >= Duration)
        {
            // Die Bremsen löst _ExitTree.
            QueueFree();
            return;
        }

        UpdateSlows();
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        foreach (Node node in GetTree().GetNodesInGroup(EnemyGroup))
        {
            if (node is Enemy enemy)
            {
                enemy.ClearSpeedModifier(this);
            }
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        foreach (Vector2 center in Centers)
        {
            Vector2 local = center - Position;
            DrawCircle(local, Radius, new Color(CrashColor, FillAlpha));
            DrawPixelEdge(local);
            if (VirusDamage > 0)
            {
                DrawVirusRing(local);
            }

            if (ShowsBackup)
            {
                DrawArc(local, Radius - BackupRingInset, 0.0f, Mathf.Tau, EdgeSegments, BackupColor, SkillRingWidth);
            }

            DrawSkillSymbols(local);
        }

        // Die Sprünge als Datenleitung mit Zahlen von Mitte zu Mitte, über den Flächen.
        for (int i = 1; i < Centers.Count; i++)
        {
            Vector2 from = Centers[i - 1] - Position;
            Vector2 to = Centers[i] - Position;
            DrawLine(from, to, EdgeDarkColor, LinkOutlineWidth);
            DrawLine(from, to, CrashColor, LinkWidth);
            int count = Mathf.Max(1, (int)(from.DistanceTo(to) / LinkDigitSpacing));
            for (int d = 0; d <= count; d++)
            {
                DigitProjectile.DrawDigit(this, from.Lerp(to, (float)d / count), d, _elapsed, 1.0f, ZeroTexture, OneTexture);
            }
        }

        if (HasSparks)
        {
            DrawSparks();
        }
    }

    // Kreisrand aus Blöcken auf einem Pixelraster, jeder fünfte heller.
    private void DrawPixelEdge(Vector2 center)
    {
        float radius = Radius - EdgeBlock / 2.0f;
        DrawArc(center, radius, 0.0f, Mathf.Tau, EdgeSegments, EdgeDarkColor, EdgeBlock);

        int blocks = (int)(Mathf.Tau * radius / EdgeSpacing);
        var size = new Vector2(EdgeBlock, EdgeBlock);
        var grid = new Vector2(PixelGrid, PixelGrid);
        for (int i = 0; i < blocks; i++)
        {
            Vector2 point = (Vector2.FromAngle(Mathf.Tau * i / blocks) * radius).Snapped(grid);
            DrawRect(new Rect2(center + point - size / 2.0f, size), i % EdgeLightEvery == 0 ? EdgeLightColor : CrashColor);
        }
    }

    // Liegt wie die Zone unter Spieler und Gegnern.
    private void DrawSkillSymbols(Vector2 center)
    {
        if (BackupSymbol != null)
        {
            // Über der Mitte, dort steht beim Einschlag meist der getroffene Gegner.
            WeaponArt.DrawCentered(this, BackupSymbol, center + Vector2.Up * (Radius * VirusSymbolOrbit),
                ZoneSymbolAlpha, ZoneSymbolScale);
        }

        if (VirusSymbol == null)
        {
            return;
        }

        for (int i = 0; i < VirusSymbols; i++)
        {
            float angle = Mathf.Tau * i / VirusSymbols + (float)_elapsed * VirusSymbolTurn;
            WeaponArt.DrawCentered(this, VirusSymbol, center + Vector2.FromAngle(angle) * (Radius * VirusSymbolOrbit),
                ZoneSymbolAlpha, ZoneSymbolScale);
        }
    }

    // Drehender, gestrichelter Ring in der Virusfarbe.
    private void DrawVirusRing(Vector2 center)
    {
        float dash = Mathf.Tau / VirusDashes;
        for (int i = 0; i < VirusDashes; i++)
        {
            float from = dash * i + (float)_elapsed;
            DrawArc(center, Radius - VirusRingInset, from, from + dash / 2.0f, 4, VirusColor, SkillRingWidth);
        }
    }

    // Funken kreisen auf jedem Zonenrand und wandern die Verbindungen entlang.
    private void DrawSparks()
    {
        for (int i = 0; i < Centers.Count; i++)
        {
            Vector2 center = Centers[i] - Position;
            for (int s = 0; s < SparksPerZone; s++)
            {
                float turn = (float)_elapsed * ZoneSparkTurnsPerSecond + (float)s / SparksPerZone;
                DrawSpark(center + Vector2.FromAngle(Mathf.Tau * turn) * Radius, i + s);
            }

            if (i == 0)
            {
                continue;
            }

            for (int s = 0; s < SparksPerLink; s++)
            {
                float along = Mathf.PosMod((float)_elapsed * LinkSparkCyclesPerSecond + (float)s / SparksPerLink, 1.0f);
                DrawSpark((Centers[i - 1] - Position).Lerp(center, along), i + s);
            }
        }
    }

    private void DrawSpark(Vector2 position, int offset)
    {
        Texture2D frame = WeaponArt.LoopFrame(SparkTextures, _elapsed, SparkFrameSeconds, offset);
        WeaponArt.DrawCentered(this, frame, position, scale: SparkScale);
    }

    // Jeden Frame neu: bremst, wer drin steht, und löst die eigene Bremse bei allen anderen.
    private void UpdateSlows()
    {
        foreach (Node node in GetTree().GetNodesInGroup(EnemyGroup))
        {
            if (node is not Enemy enemy)
            {
                continue;
            }

            if (Covers(enemy.GlobalPosition))
            {
                enemy.SetSpeedModifier(this, enemy.IsInGroup(BossGroup) ? BossSpeedFactor : SpeedFactor);
            }
            else
            {
                enemy.ClearSpeedModifier(this);
            }
        }
    }
}
