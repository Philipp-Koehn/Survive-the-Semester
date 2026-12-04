using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 025: spielt eine Bildfolge einmal an einem festen Ort ab und entfernt sich dann selbst (Tintenklecks,
/// Krümel). Reine Anzeige. Als Kind der Waffe steht sie in der Level-Up-Pause still.
/// </summary>
/// <example>
/// <c>SpriteBurst.Spawn(weapon, enemy.GlobalPosition, SplatTextures, 2.2f);</c>
/// </example>
public partial class SpriteBurst : Node2D
{
    // Über Gegnern, damit der Ausbruch zu sehen ist.
    private const int BurstZ = 5;
    private const double FrameSeconds = 0.07;

    private IReadOnlyList<Texture2D> _frames;
    private float _drawScale;
    private double _age;
    private int _frame;

    /// <summary>Hängt einen Ausbruch an <paramref name="parent"/>. Ohne Bilder passiert nichts.</summary>
    /// <param name="parent">Knoten, der den Ausbruch trägt.</param>
    /// <param name="position">Weltposition.</param>
    /// <param name="frames">Bildfolge, jedes Bild wird einmal gezeigt.</param>
    /// <param name="drawScale">Größe, 1 = Spielgröße der Bilder.</param>
    public static void Spawn(Node parent, Vector2 position, IReadOnlyList<Texture2D> frames, float drawScale)
    {
        if (frames == null || frames.Count == 0)
        {
            return;
        }

        parent.AddChild(new SpriteBurst
        {
            TopLevel = true,
            Position = position,
            ZIndex = BurstZ,
            TextureFilter = WeaponArt.Filter,
            _frames = frames,
            _drawScale = drawScale,
        });
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _age += delta;
        int frame = (int)(_age / FrameSeconds);
        if (frame >= _frames.Count)
        {
            QueueFree();
            return;
        }

        if (frame != _frame)
        {
            _frame = frame;
            QueueRedraw();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        WeaponArt.DrawCentered(this, _frames[_frame], Vector2.Zero, scale: _drawScale);
    }
}
