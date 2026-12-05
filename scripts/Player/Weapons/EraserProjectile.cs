using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 018: das fliegende Radiergummi eines <see cref="EraserWeapon"/>. Es fliegt sein Ziel an und sucht
/// nach jedem Treffer den nächsten Gegner im Suchradius. Findet es keinen, fliegt es geradeaus, prallt von
/// Wänden und Hindernissen ab und sucht dabei weiter. Es verschwindet nach seinem letzten Treffer oder nach
/// <see cref="Lifetime"/>. Auf dem Weg zu einem Ziel fliegt es über Hindernisse hinweg.
/// Mit Bumerang (Story 029) fliegt es statt zu verschwinden zum Spieler zurück, über Hindernisse hinweg, und
/// trifft unterwegs jeden Gegner noch einmal, je Wurf höchstens einmal.
/// Als Kind der Waffe steht es in der Level-Up-Pause still und fliegt nach einem Waffenwechsel weiter.
/// Die Waffe setzt alle Werte; dort sind sie exportiert.
/// </summary>
public partial class EraserProjectile : Node2D
{
    // Über Gegnern, damit das Gummi zu sehen ist.
    private const int ProjectileZ = 5;

    // So weit wird das Gummi nach einem Abprall von der Wand abgesetzt.
    private const float BounceOffset = 1.0f;

    // Nur Aussehen.
    private const float SpinSpeed = 14.0f;
    private const int TrailPoints = 6;
    private const double TrailPointSeconds = 0.035;
    private const float TrailScale = 1.7f;
    private const float TrailMinAlpha = 0.35f;
    private const float HitBurstScale = 2.0f;
    // Bumerang: dünne, blasse Bogenlinie zum Spieler. Radierschwung: größer und heller je Treffer.
    private const int ReturnArcSteps = 14;
    private const float ReturnArcBow = 0.2f;
    private const float ReturnArcWidth = 2.0f;
    private const float SwingScalePerHit = 0.12f;
    private const float SwingMaxScale = 2.2f;
    private const float SwingBrightnessPerHit = 0.12f;
    private const float SwingMaxBrightness = 1.6f;
    private static readonly Color ReturnColor = new(0.8f, 0.95f, 1.0f, 0.4f);
    private static readonly Vector2 BodySize = new(22.0f, 13.0f);
    private static readonly Color PinkColor = new(1.0f, 0.5f, 0.65f);
    private static readonly Color BlueColor = new(0.25f, 0.4f, 0.85f);

    // Einmal angelegt, damit nicht jeder Frame neue StringNames erzeugt.
    private static readonly StringName EnemyGroup = "enemies";

    /// <summary>Schaden je Treffer.</summary>
    public int Damage { get; init; }

    /// <summary>Flugtempo in Pixeln pro Sekunde.</summary>
    public float Speed { get; init; }

    /// <summary>Suchradius für das nächste Ziel in Pixeln.</summary>
    public float SearchRadius { get; init; }

    /// <summary>Sekunden bis zum Verschwinden.</summary>
    public double Lifetime { get; init; }

    /// <summary>Abstand zur Gegnermitte, ab dem getroffen wird.</summary>
    public float HitRadius { get; init; }

    /// <summary>So viele Treffer sind noch möglich.</summary>
    public int HitsLeft { get; set; }

    /// <summary>Teilt sich beim nächsten Treffer in so viele Gummis. 0 = keine Teilung.</summary>
    public int SplitCount { get; init; }

    /// <summary>Treffer jedes Teilstücks.</summary>
    public int SplitHits { get; init; }

    /// <summary>Winkel in Grad zwischen den Richtungen der Teilstücke.</summary>
    public float SplitSpreadDegrees { get; init; }

    /// <summary>Physik-Ebenen, von denen das Gummi im Geradeausflug abprallt.</summary>
    public uint ObstacleLayers { get; init; }

    /// <summary>
    /// Gegner, die in diesem Wurf schon getroffen oder angeflogen werden (Instanz-IDs). Alle Teilstücke
    /// teilen sich die Menge, so wird jeder Gegner höchstens einmal pro Wurf getroffen.
    /// </summary>
    public HashSet<ulong> Claimed { get; init; }

    /// <summary>Was alle Gummis eines Wurfs teilen, mit den Skilltree-Wahlen.</summary>
    public EraserThrow Throw { get; init; } = new();

    /// <summary>Grafik des Gummis. Null = Platzhalter.</summary>
    public Texture2D Texture { get; init; }

    /// <summary>
    /// Krümel-Bildfolge, vom dichten Haufen zu wenigen Krümeln (Spur und Ausbruch beim Teilen).
    /// Null oder leer = keine Krümel.
    /// </summary>
    public IReadOnlyList<Texture2D> CrumbTextures { get; init; }

    private Node2D _target;
    private Vector2 _direction = Vector2.Right;
    private double _age;
    private bool _isReturning;
    private double _returnLeft;

    // Die letzten Weltpositionen als Ringpuffer, dort liegen die Krümel der Spur.
    private readonly Vector2[] _trail = new Vector2[TrailPoints];
    private int _trailNext;
    private int _trailCount;
    private double _trailLeft;

    // Die Abfrage für den Abprall wird pro Gummi einmal angelegt, danach ändern sich nur Start und Ende.
    private PhysicsRayQueryParameters2D _wallQuery;

    /// <summary>Legt Ziel und Flugrichtung fest. Mit null fliegt das Gummi geradeaus und sucht selbst.</summary>
    public void Aim(Node2D target, Vector2 direction)
    {
        _target = target;
        if (target != null)
        {
            Claimed.Add(target.GetInstanceId());
        }

        if (!direction.IsZeroApprox())
        {
            _direction = direction.Normalized();
        }
    }

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZIndex = ProjectileZ;
        TextureFilter = WeaponArt.Filter;

        _wallQuery = new PhysicsRayQueryParameters2D { CollisionMask = ObstacleLayers };
        // Der Spieler liegt auf der Welt-Ebene, ist aber kein Hindernis.
        if (GetTree().GetFirstNodeInGroup("player") is CollisionObject2D player)
        {
            _wallQuery.Exclude = new Godot.Collections.Array<Rid> { player.GetRid() };
        }
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _age += delta;
        RecordTrail(delta);
        Throw.Trail?.Add(GlobalPosition);

        if (_isReturning)
        {
            FlyBack(delta);
            QueueRedraw();
            return;
        }

        if (_age >= Lifetime)
        {
            // Ohne einen Treffer im ganzen Wurf gibt es keinen Rückflug.
            if (Throw.Returns && Throw.HitCount > 0)
            {
                StartReturn();
            }
            else
            {
                QueueFree();
            }

            return;
        }

        if (!IsTargetable(_target))
        {
            Aim(FindNextTarget(), _direction);
        }

        float step = Speed * (float)delta;
        if (_target != null)
        {
            FlyToTarget(step);
        }
        else
        {
            FlyStraight(step);
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        DrawCrumbTrail();

        // Radierschwung: mit jedem Treffer des Wurfs wird das Gummi etwas größer und heller (nur Zeichnung).
        float scale = 1.0f;
        float brightness = 1.0f;
        if (Throw.SwingBonus > 0 && Throw.HitCount > 0)
        {
            scale = Mathf.Min(SwingMaxScale, 1.0f + SwingScalePerHit * Throw.HitCount);
            brightness = Mathf.Min(SwingMaxBrightness, 1.0f + SwingBrightnessPerHit * Throw.HitCount);
        }

        if (_isReturning)
        {
            DrawReturnArc();
        }

        var tint = new Color(brightness, brightness, brightness);
        DrawSetTransform(Vector2.Zero, (float)_age * SpinSpeed, new Vector2(scale, scale));
        if (Texture != null)
        {
            WeaponArt.DrawCentered(this, Texture, Vector2.Zero, tint: tint);
            return;
        }

        var body = new Rect2(-BodySize / 2.0f, BodySize);
        DrawRect(body, PinkColor * tint);
        DrawRect(new Rect2(body.Position, new Vector2(BodySize.X * 0.4f, BodySize.Y)), BlueColor * tint);
        DrawRect(body, Colors.White, false, 2.0f);
    }

    // Bumerang: leicht gebogene Linie vom Gummi zum Spieler (die Linie liegt in Gummi-Koordinaten).
    private void DrawReturnArc()
    {
        Vector2 end = GetParent<Node2D>().GlobalPosition - GlobalPosition;
        Vector2 control = end / 2.0f + end.Orthogonal() * ReturnArcBow;
        var points = new Vector2[ReturnArcSteps + 1];
        for (int i = 0; i <= ReturnArcSteps; i++)
        {
            float t = (float)i / ReturnArcSteps;
            points[i] = control.Lerp(Vector2.Zero, 1.0f - t).Lerp(control.Lerp(end, t), t);
        }

        DrawPolyline(points, ReturnColor, ReturnArcWidth);
    }

    private void RecordTrail(double delta)
    {
        _trailLeft -= delta;
        if (_trailLeft > 0)
        {
            return;
        }

        _trailLeft = TrailPointSeconds;
        _trail[_trailNext] = GlobalPosition;
        _trailNext = (_trailNext + 1) % TrailPoints;
        _trailCount = Mathf.Min(_trailCount + 1, TrailPoints);
    }

    // Je älter die Stelle, desto weiter ist ihr Haufen zerfallen und desto blasser ist er.
    private void DrawCrumbTrail()
    {
        if (CrumbTextures == null || CrumbTextures.Count == 0)
        {
            return;
        }

        for (int back = _trailCount - 1; back >= 0; back--)
        {
            int index = (_trailNext - 1 - back + TrailPoints) % TrailPoints;
            float age = (float)back / TrailPoints;
            // Das erste Bild (dichter Haufen) bleibt dem Ausbruch vorbehalten.
            int frame = Mathf.Min(CrumbTextures.Count - 1, 1 + (int)(age * (CrumbTextures.Count - 1)));
            WeaponArt.DrawCentered(this, CrumbTextures[frame], _trail[index] - GlobalPosition,
                Mathf.Lerp(1.0f, TrailMinAlpha, age), TrailScale);
        }
    }

    private static bool IsTargetable(Node2D enemy)
    {
        return enemy != null
            && IsInstanceValid(enemy)
            && !enemy.IsQueuedForDeletion()
            && enemy.IsInGroup(EnemyGroup);
    }

    // Der nächste noch nicht vergebene Gegner im Suchradius, oder null.
    private Node2D FindNextTarget()
    {
        Node2D nearest = null;
        float nearestDistance = SearchRadius;

        foreach (Node node in GetTree().GetNodesInGroup(EnemyGroup))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion() || Claimed.Contains(enemy.GetInstanceId()))
            {
                continue;
            }

            float distance = GlobalPosition.DistanceTo(enemy.GlobalPosition);
            if (distance <= nearestDistance)
            {
                nearest = enemy;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private void FlyToTarget(float step)
    {
        Vector2 targetPosition = _target.GlobalPosition;
        // Steht das Ziel genau auf dem Gummi, bleibt die alte Richtung.
        Vector2 toTarget = GlobalPosition.DirectionTo(targetPosition);
        if (!toTarget.IsZeroApprox())
        {
            _direction = toTarget;
        }

        if (GlobalPosition.DistanceTo(targetPosition) > step + HitRadius)
        {
            GlobalPosition += _direction * step;
            return;
        }

        GlobalPosition = targetPosition;
        Hit(_target);
    }

    private void Hit(Node2D enemy)
    {
        _target = null;
        DealHit(enemy);

        HitsLeft--;
        if (SplitCount > 0)
        {
            Split();
            QueueFree();
        }
        else if (HitsLeft <= 0)
        {
            if (Throw.Returns)
            {
                // Der Gegner am Wendepunkt zählt nicht als "unterwegs".
                Throw.ReturnHits.Add(enemy.GetInstanceId());
                StartReturn();
            }
            else
            {
                QueueFree();
            }
        }
    }

    private void DealHit(Node2D enemy)
    {
        int damage = Throw.CountHit(Damage);
        // Ort vor dem Treffer merken: der Gegner kann daran sterben. Auch das Teilen am ersten Treffer zeigt diesen Ausbruch.
        SpriteBurst.Spawn(GetParent(), enemy.GlobalPosition, CrumbTextures, HitBurstScale, scuff: PinkColor);
        if (enemy.HasMethod("TakeDamage"))
        {
            enemy.Call("TakeDamage", damage);
        }

        Throw.OnHit?.Invoke();
    }

    private void StartReturn()
    {
        _isReturning = true;
        _target = null;
        _returnLeft = Throw.MaxReturnSeconds;
    }

    // Das Ziel ist die Waffe, also der Spieler. Die Zeitgrenze beendet den Flug auch, wenn er nie ankommt.
    private void FlyBack(double delta)
    {
        _returnLeft -= delta;
        Vector2 home = GetParent<Node2D>().GlobalPosition;
        Vector2 from = GlobalPosition;
        float step = Speed * (float)delta;
        bool arrives = from.DistanceTo(home) <= step + HitRadius;
        Vector2 next = arrives ? home : from + from.DirectionTo(home) * step;
        GlobalPosition = next;

        foreach (Node node in GetTree().GetNodesInGroup(EnemyGroup))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion()
                || Throw.ReturnHits.Contains(enemy.GetInstanceId()))
            {
                continue;
            }

            float reach = HitRadius + (enemy is Enemy body ? body.BodyRadiusCached : 0.0f);
            Vector2 closest = Geometry2D.GetClosestPointToSegment(enemy.GlobalPosition, from, next);
            if (closest.DistanceTo(enemy.GlobalPosition) <= reach)
            {
                Throw.ReturnHits.Add(enemy.GetInstanceId());
                DealHit(enemy);
            }
        }

        if (arrives || _returnLeft <= 0)
        {
            QueueFree();
        }
    }

    // Die Teilstücke bekommen eine neue Lebensdauer und suchen ab dem nächsten Frame selbst.
    private void Split()
    {
        for (int i = 0; i < SplitCount; i++)
        {
            float angle = Mathf.DegToRad(SplitSpreadDegrees) * (i - (SplitCount - 1) / 2.0f);
            var piece = new EraserProjectile
            {
                Throw = Throw,
                TopLevel = true,
                Position = GlobalPosition,
                Damage = Damage,
                Speed = Speed,
                SearchRadius = SearchRadius,
                Lifetime = Lifetime,
                HitRadius = HitRadius,
                HitsLeft = SplitHits,
                ObstacleLayers = ObstacleLayers,
                Claimed = Claimed,
                Texture = Texture,
                CrumbTextures = CrumbTextures,
            };
            piece.Aim(null, _direction.Rotated(angle));
            GetParent().AddChild(piece);
        }
    }

    private void FlyStraight(float step)
    {
        Vector2 next = GlobalPosition + _direction * step;

        // Wände und Hindernisse sind StaticBody2D auf den ObstacleLayers.
        _wallQuery.From = GlobalPosition;
        _wallQuery.To = next;

        Godot.Collections.Dictionary hit = GetWorld2D().DirectSpaceState.IntersectRay(_wallQuery);
        if (hit.Count == 0)
        {
            GlobalPosition = next;
            return;
        }

        Vector2 normal = hit["normal"].AsVector2();
        _direction = _direction.Bounce(normal).Normalized();
        GlobalPosition = hit["position"].AsVector2() + normal * BounceOffset;
        SoundManager.PlayWennDa("radiergummi_abprall");
    }
}
