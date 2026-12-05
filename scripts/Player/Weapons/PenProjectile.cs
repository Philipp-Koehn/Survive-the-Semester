using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 024: der fliegende Stift. Normal folgt er seinem Ziel; mit <see cref="PierceRange"/> größer 0
/// (Ultimate "Durchschlag") fliegt er so weit geradeaus und trifft jeden Gegner auf dem Weg einmal.
/// Story 025: er zieht eine Tintenspur, beim Durchschlag lang und dick und mit einem Klecks je Treffer.
/// Ohne <see cref="Texture"/> zeichnet er einen Platzhalter.
/// </summary>
public partial class PenProjectile : HomingProjectile
{
    // Nur Aussehen des Platzhalters.
    private const float Length = 30.0f;
    private const float Width = 7.0f;
    private const float TipLength = 9.0f;

    // Nur Aussehen der Tintenspur. Sie beginnt hinter dem Stift und ist nie länger als der Flugweg.
    private const float TrailStart = 10.0f;
    private const float TrailLength = 44.0f;
    private const float TrailWidth = 5.0f;
    private const float PierceTrailLength = 170.0f;
    private const float PierceTrailWidth = 14.0f;
    private const float TrailOutline = 4.0f;
    private const float TrailCoreFraction = 0.3f;
    private const int TrailSegments = 6;
    private const int TrailDrops = 4;
    private const float DropSize = 3.0f;
    private const float PierceDropSize = 5.0f;
    private const float SplatScale = 2.2f;
    private static readonly Color InkColor = new(0.08f, 0.42f, 0.95f);
    private static readonly Color InkDarkColor = new(0.03f, 0.08f, 0.32f);
    private static readonly Color InkLightColor = new(0.45f, 0.75f, 1.0f);
    // Rotstift: kurze rote Strichspur mit dunkler Kontur und hellem Kern, statt eines Leuchtrings.
    private static readonly Color RedDarkColor = new(0.4f, 0.03f, 0.03f);
    private static readonly Color RedLightColor = new(1.0f, 0.75f, 0.65f);

    // Nur Aussehen: goldene Spur des sicheren Krits (Prüfungsfüller) und der hellere Zweitstift.
    private const float GoldTrailLength = 70.0f;
    private const string LighterShader =
        "shader_type canvas_item; void fragment() { COLOR.rgb = mix(COLOR.rgb, vec3(1.0), 0.4); }";
    private static readonly Color GoldColor = new(1.0f, 0.82f, 0.15f);
    private static readonly Color GoldDarkColor = new(0.45f, 0.3f, 0.02f);
    private static readonly Color GoldLightColor = new(1.0f, 0.97f, 0.7f);
    private static ShaderMaterial _lighterMaterial;

    /// <summary>Prüfungsfüller: der sichere Krit zieht eine goldene statt der blauen Spur.</summary>
    public bool GoldTrail { get; init; }

    /// <summary>Zweitstift: der zweite Stift ist heller als der erste.</summary>
    public bool Lighter { get; init; }

    /// <summary>Grafik des Stifts, Spitze nach rechts. Null = Platzhalter.</summary>
    public Texture2D Texture { get; init; }

    /// <summary>Rotstift: Farbe der roten Strichspur hinter dem Stift. Null = blaue Tintenspur.</summary>
    public Color? Glow { get; init; }

    /// <summary>Flugweite beim Durchschlag in Pixeln. 0 = kein Durchschlag.</summary>
    public float PierceRange { get; init; }

    /// <summary>Durchschlag: ein Gegner zählt, wenn er höchstens so viele Pixel neben der Flugbahn steht.</summary>
    public float PierceHalfWidth { get; init; }

    /// <summary>Durchschlag: Flugrichtung.</summary>
    public Vector2 PierceDirection { get; init; }

    /// <summary>Durchschlag: wird für jeden getroffenen Gegner aufgerufen und teilt den Schaden aus.</summary>
    public Action<Node2D> PierceHit { get; init; }

    /// <summary>
    /// Durchschlag: schon getroffene Bosse. Stifte desselben Schusses teilen sich die Menge, damit der
    /// Zweitstift keinen Boss doppelt trifft (design/upgrade-konzept.md, 2.4).
    /// </summary>
    public HashSet<ulong> HitBosses { get; init; } = new();

    /// <summary>Durchschlag: Bildfolge des Tintenklecks bei jedem Treffer. Null oder leer = kein Klecks.</summary>
    public IReadOnlyList<Texture2D> SplatTextures { get; init; }

    private readonly HashSet<ulong> _pierced = new();
    private Vector2 _origin;
    private float _travelled;
    private bool _lineLeft;

    /// <inheritdoc/>
    public override void _Ready()
    {
        base._Ready();
        TextureFilter = WeaponArt.Filter;
        if (Lighter)
        {
            _lighterMaterial ??= new ShaderMaterial { Shader = new Shader { Code = LighterShader } };
            Material = _lighterMaterial;
        }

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

        if (!_lineLeft)
        {
            // Durchschlag: die Tintenlinie wächst mit dem Stift und bleibt danach kurz stehen.
            _lineLeft = true;
            InkLine.Spawn(GetParent(), _origin, this);
        }

        float previous = _travelled;
        _travelled =Mathf.Min(PierceRange, _travelled + step);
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
        DrawInkTrail();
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

    // Spur nach hinten (negative x-Achse), zum Ende hin dünner und blasser, mit Tropfen daneben.
    private void DrawInkTrail()
    {
        bool pierce = PierceRange > 0;
        float length = Mathf.Min(GoldTrail ? GoldTrailLength : pierce ? PierceTrailLength : TrailLength,
            GlobalPosition.DistanceTo(_origin) - TrailStart);
        if (length <= 0)
        {
            return;
        }

        bool red = !GoldTrail && Glow.HasValue;
        Color ink = GoldTrail ? GoldColor : red ? Glow.Value : InkColor;
        Color dark = GoldTrail ? GoldDarkColor : red ? RedDarkColor : InkDarkColor;
        Color light = GoldTrail ? GoldLightColor : red ? RedLightColor : InkLightColor;
        float width = pierce ? PierceTrailWidth : TrailWidth;
        float segment = length / TrailSegments;
        for (int i = 0; i < TrailSegments; i++)
        {
            float fade = 1.0f - (float)i / TrailSegments;
            var from = new Vector2(-TrailStart - segment * i, 0.0f);
            var to = new Vector2(from.X - segment, 0.0f);
            if (pierce || red)
            {
                DrawLine(from, to, new Color(dark, fade), width * fade + TrailOutline);
            }

            DrawLine(from, to, new Color(ink, fade), width * fade);
            if (pierce || GoldTrail || red)
            {
                DrawLine(from, to, new Color(light, fade), width * fade * TrailCoreFraction);
            }
        }

        float dropSize = pierce ? PierceDropSize : DropSize;
        for (int i = 0; i < TrailDrops; i++)
        {
            float along = (i + 0.5f) / TrailDrops;
            float side = (i % 2 == 0 ? 1.0f : -1.0f) * (width * 0.5f + dropSize);
            var center = new Vector2(-TrailStart - length * along, side);
            var size = new Vector2(dropSize, dropSize);
            DrawRect(new Rect2(center - size / 2.0f, size), new Color(ink, 1.0f - along * 0.6f));
        }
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
                || !_pierced.Add(enemy.GetInstanceId())
                || (enemy.IsInGroup("bosses") && !HitBosses.Add(enemy.GetInstanceId())))
            {
                continue;
            }

            // Ort vor dem Treffer merken: der Gegner kann daran sterben.
            Vector2 hitPosition = enemy.GlobalPosition;
            PierceHit(enemy);
            SpriteBurst.Spawn(GetParent(), hitPosition, SplatTextures, SplatScale);
        }
    }
}
