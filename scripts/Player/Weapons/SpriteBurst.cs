using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 025: spielt eine Bildfolge einmal an einem festen Ort ab und entfernt sich dann selbst (Tintenklecks,
/// Krümel). Reine Anzeige. Als Kind der Waffe steht sie in der Level-Up-Pause still.
/// Story 033: der Ausbruch driftet optional (Rechenzeichen, Papierschnipsel), blendet am Ende aus und kann
/// Radierspuren zeichnen. Es sind höchstens <c>MaxVisible</c> Ausbrüche gleichzeitig da, weitere entfallen.
/// </summary>
/// <example>
/// <c>SpriteBurst.Spawn(weapon, enemy.GlobalPosition, SplatTextures, 2.2f);</c>
/// </example>
public partial class SpriteBurst : Node2D
{
    // Über Gegnern, damit der Ausbruch zu sehen ist.
    private const int BurstZ = 5;
    private const double FrameSeconds = 0.07;

    // Nur Aussehen.
    private const int MaxVisible = 40;
    private const float Opacity = 0.9f;
    private const float FadeFraction = 0.4f;
    private const int ScuffLines = 3;
    private const float ScuffSpacing = 5.0f;
    private const float ScuffHalfLength = 6.0f;
    private const float ScuffWidth = 2.0f;
    private static readonly StringName Group = "sprite_bursts";

    private IReadOnlyList<Texture2D> _frames;
    private float _drawScale;
    private double _frameSeconds;
    private Vector2 _drift;
    private Color? _scuff;
    private double _age;
    private int _frame;

    /// <summary>Hängt einen Ausbruch an <paramref name="parent"/>. Ohne Bilder oder über der Obergrenze passiert nichts.</summary>
    /// <param name="parent">Knoten, der den Ausbruch trägt.</param>
    /// <param name="position">Weltposition.</param>
    /// <param name="frames">Bildfolge, jedes Bild wird einmal gezeigt.</param>
    /// <param name="drawScale">Größe, 1 = Spielgröße der Bilder.</param>
    /// <param name="frameSeconds">Sekunden je Bild.</param>
    /// <param name="drift">So weit (Pixel) wandert der Ausbruch bis zum Ende.</param>
    /// <param name="scuff">Farbe von Radierspuren (schräge Striche) unter den Bildern. Null = keine.</param>
    public static void Spawn(Node parent, Vector2 position, IReadOnlyList<Texture2D> frames, float drawScale,
        double frameSeconds = FrameSeconds, Vector2 drift = default, Color? scuff = null)
    {
        if (frames == null || frames.Count == 0 || parent.GetTree().GetNodeCountInGroup(Group) >= MaxVisible)
        {
            return;
        }

        var burst = new SpriteBurst
        {
            TopLevel = true,
            Position = position,
            ZIndex = BurstZ,
            TextureFilter = WeaponArt.Filter,
            _frames = frames,
            _drawScale = drawScale,
            _frameSeconds = frameSeconds,
            _drift = drift,
            _scuff = scuff,
        };
        burst.AddToGroup(Group);
        parent.AddChild(burst);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _age += delta;
        int frame = (int)(_age / _frameSeconds);
        if (frame >= _frames.Count)
        {
            QueueFree();
            return;
        }

        _frame = frame;
        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float progress = Mathf.Clamp((float)(_age / (_frames.Count * _frameSeconds)), 0.0f, 1.0f);
        float alpha = Opacity * Mathf.Clamp((1.0f - progress) / FadeFraction, 0.0f, 1.0f);
        Vector2 center = _drift * progress;

        if (_scuff is Color scuff)
        {
            for (int i = 0; i < ScuffLines; i++)
            {
                float x = (i - (ScuffLines - 1) / 2.0f) * ScuffSpacing;
                DrawLine(center + new Vector2(x - ScuffHalfLength, ScuffHalfLength),
                    center + new Vector2(x + ScuffHalfLength, -ScuffHalfLength), new Color(scuff, alpha), ScuffWidth);
            }
        }

        WeaponArt.DrawCentered(this, _frames[_frame], center, alpha, _drawScale);
    }
}
