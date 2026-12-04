using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 024: der fliegende Stift. Normal folgt er seinem Ziel; mit <see cref="PierceRange"/> größer 0
/// (Ultimate "Durchschlag") fliegt er so weit geradeaus und trifft jeden Gegner auf dem Weg einmal.
/// Ohne <see cref="Texture"/> zeichnet er einen Platzhalter.
/// </summary>
public partial class PenProjectile : HomingProjectile
{
    // Nur Aussehen des Platzhalters.
    private const float Length = 30.0f;
    private const float Width = 7.0f;
    private const float TipLength = 9.0f;

    /// <summary>Grafik des Stifts, Spitze nach rechts. Null = Platzhalter.</summary>
    public Texture2D Texture { get; init; }

    /// <summary>Flugweite beim Durchschlag in Pixeln. 0 = kein Durchschlag.</summary>
    public float PierceRange { get; init; }

    /// <summary>Durchschlag: ein Gegner zählt, wenn er höchstens so viele Pixel neben der Flugbahn steht.</summary>
    public float PierceHalfWidth { get; init; }

    /// <summary>Durchschlag: Flugrichtung.</summary>
    public Vector2 PierceDirection { get; init; }

    /// <summary>Durchschlag: Schaden je Gegner.</summary>
    public int PierceDamage { get; init; }

    private readonly HashSet<ulong> _pierced = new();
    private Vector2 _origin;
    private float _travelled;

    /// <inheritdoc/>
    public override void _Ready()
    {
        base._Ready();
        TextureFilter = WeaponArt.Filter;
        _origin = GlobalPosition;
        if (PierceRange > 0)
        {
            Direction = PierceDirection;
        }
    }

    /// <inheritdoc/>
    protected override void Advance(float step)
    {
        if (PierceRange <= 0)
        {
            base.Advance(step);
            return;
        }

        float previous = _travelled;
        _travelled = Mathf.Min(PierceRange, _travelled + step);
        GlobalPosition = _origin + Direction * _travelled;
        HitAlongPath(previous);

        if (_travelled >= PierceRange)
        {
            QueueFree();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, Direction.Angle(), Vector2.One);
        if (Texture != null)
        {
            WeaponArt.DrawCentered(this, Texture, Vector2.Zero);
            return;
        }

        float back = -Length / 2.0f;
        float neck = Length / 2.0f - TipLength;
        DrawRect(new Rect2(back, -Width / 2.0f, neck - back, Width), Colors.Yellow);
        DrawColoredPolygon(
            new[] { new Vector2(neck, -Width / 2.0f), new Vector2(Length / 2.0f, 0.0f), new Vector2(neck, Width / 2.0f) },
            Colors.White);
    }

    // Trifft, wer auf dem seit dem letzten Frame geflogenen Stück steht. Das Stück reicht um die halbe
    // Breite zurück, damit entgegenlaufende Gegner nicht zwischen zwei Frames durchrutschen.
    private void HitAlongPath(float previous)
    {
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion() || !enemy.HasMethod("TakeDamage"))
            {
                continue;
            }

            Vector2 offset = enemy.GlobalPosition - _origin;
            float along = offset.Dot(Direction);
            if (along < 0 || along < previous - PierceHalfWidth || along > _travelled
                || offset.Length() > PierceRange
                || (offset - Direction * along).Length() > PierceHalfWidth
                || !_pierced.Add(enemy.GetInstanceId()))
            {
                continue;
            }

            enemy.Call("TakeDamage", PierceDamage);
        }
    }
}
