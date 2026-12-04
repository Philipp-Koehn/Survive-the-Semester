using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 023: die liegenden Slow-Zonen eines Laptop-Schusses (design/waffen-konzept.md, 3.3), ohne Ultimate
/// eine, mit Ultimate eine Kette. Alle entstehen und enden gemeinsam und bleiben an ihrem Ort. Wer mit dem
/// Mittelpunkt darin steht, wird über <c>Enemy.SetSpeedModifier</c> gebremst, Bosse (Group "bosses") weniger.
/// Quelle der Bremse ist dieser Knoten: Zonen desselben Schusses zählen einmal, bei Zonen anderer Quellen
/// gilt der kleinste Faktor, doppelt gebremst wird nie.
/// Als Kind der Waffe steht der Knoten in der Level-Up-Pause still und bleibt nach einem Waffenwechsel liegen.
/// Macht keinen Schaden. Die Waffe setzt alle Werte; dort sind sie exportiert.
/// </summary>
/// <example>
/// <c>AddChild(new CrashZoneChain { TopLevel = true, Position = hit, Centers = new[] { hit }, Radius = 80,
/// Duration = 2.0, SpeedFactor = 0.5f, BossSpeedFactor = 0.75f });</c>
/// </example>
public partial class CrashZoneChain : Node2D
{
    /// <summary>Platzhalterfarbe des Absturzes, bis es Grafik gibt.</summary>
    public static readonly Color CrashColor = new(0.15f, 0.35f, 1.0f);

    // Über dem Boden, unter Spieler und Gegnern.
    private const int ZoneZ = -5;

    // Nur Aussehen.
    private const float FillAlpha = 0.18f;
    private const float OutlineWidth = 3.0f;
    private const float LinkDigitSpacing = 16.0f;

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
        // Die Zahlen der Verbindungen wechseln.
        if (Centers.Count > 1)
        {
            QueueRedraw();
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
            DrawArc(local, Radius, 0.0f, Mathf.Tau, 64, CrashColor, OutlineWidth);
        }

        // Die Sprünge als Kette aus Zahlen von Mitte zu Mitte, über den Flächen.
        for (int i = 1; i < Centers.Count; i++)
        {
            Vector2 from = Centers[i - 1] - Position;
            Vector2 to = Centers[i] - Position;
            int count = Mathf.Max(1, (int)(from.DistanceTo(to) / LinkDigitSpacing));
            for (int d = 0; d <= count; d++)
            {
                DigitProjectile.DrawDigit(this, from.Lerp(to, (float)d / count), d, _elapsed, 1.0f, ZeroTexture, OneTexture);
            }
        }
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
