using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 029, Krümelspur (design/upgrade-konzept.md, 2.4): die Spur eines Radiergummi-Wurfs. Jede Stelle bleibt
/// <see cref="Duration"/> Sekunden liegen. In festen Abständen nimmt jeder Gegner auf der Spur einmal Schaden,
/// auch wenn er mehrere Stellen berührt. Alle Teilstücke eines Wurfs legen dieselbe Spur. Als Kind der Waffe
/// steht sie in der Level-Up-Pause still. Sie verschwindet, wenn ihre letzte Stelle weg ist.
/// </summary>
public partial class CrumbTrail : Node2D
{
    // Absorbs the rounding error of summed frame deltas.
    private const double TimeTolerance = 1e-4;

    // Nur Aussehen: Krümel an jeder so vielten Stelle.
    private const int CrumbEvery = 2;
    private const float CrumbScale = 2.0f;
    private const float EdgeWidth = 2.0f;
    private const float EdgeAlphaFactor = 1.3f;
    private const int EdgeSegments = 24;
    private static readonly Color TrailColor = new(0.96f, 0.55f, 0.68f, 0.6f);

    /// <summary>Schaden je Tick.</summary>
    public int Damage { get; init; }

    /// <summary>Sekunden zwischen zwei Ticks.</summary>
    public double TickInterval { get; init; }

    /// <summary>Sekunden, die eine Stelle liegen bleibt.</summary>
    public double Duration { get; init; }

    /// <summary>Halbe Breite der Spur in Pixeln, dazu zählt der Radius des Gegners.</summary>
    public float Radius { get; init; }

    /// <summary>Krümel-Bildfolge. Null oder leer = nur die farbige Spur.</summary>
    public IReadOnlyList<Texture2D> Textures { get; init; }

    private readonly Queue<(Vector2 Position, double Born)> _points = new();
    private double _time;
    private double _nextTickIn;
    private bool _started;
    private int _added;

    /// <summary>Legt eine Stelle der Spur an die Weltposition.</summary>
    public void Add(Vector2 position)
    {
        _points.Enqueue((position, _time));
        _started = true;
        _added++;
    }

    /// <inheritdoc/>
    public override void _Ready()
    {
        TextureFilter = WeaponArt.Filter;
        _nextTickIn = TickInterval;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _time += delta;
        _nextTickIn -= delta;
        if (_nextTickIn <= TimeTolerance)
        {
            _nextTickIn += TickInterval;
            DamageEnemiesOnTrail();
        }

        while (_points.Count > 0 && _time - _points.Peek().Born >= Duration - TimeTolerance)
        {
            _points.Dequeue();
        }

        if (_started && _points.Count == 0)
        {
            QueueFree();
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        int index = _added - _points.Count;
        foreach ((Vector2 position, double born) in _points)
        {
            float age = (float)((_time - born) / Duration);
            float radius = Radius * (1.0f - age * 0.5f);
            float alpha = TrailColor.A * (1.0f - age);
            DrawCircle(position, radius, new Color(TrailColor, alpha));
            // Dünner Rand, damit die Spur sich vom Boden abhebt.
            DrawArc(position, radius, 0.0f, Mathf.Tau, EdgeSegments, new Color(TrailColor, alpha * EdgeAlphaFactor),
                EdgeWidth);
            if (index++ % CrumbEvery == 0 && Textures != null && Textures.Count > 0)
            {
                WeaponArt.DrawCentered(this, Textures[Textures.Count - 1], position, scale: CrumbScale);
            }
        }
    }

    private void DamageEnemiesOnTrail()
    {
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion() || !enemy.HasMethod("TakeDamage"))
            {
                continue;
            }

            float reach = Radius + (enemy is Enemy body ? body.BodyRadiusCached : 0.0f);
            foreach ((Vector2 position, double _) in _points)
            {
                if (position.DistanceSquaredTo(enemy.GlobalPosition) <= reach * reach)
                {
                    enemy.Call("TakeDamage", Damage);
                    break;
                }
            }
        }
    }
}
