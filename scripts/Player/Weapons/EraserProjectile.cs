using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 018: das fliegende Radiergummi eines <see cref="EraserWeapon"/>. Es fliegt sein Ziel an und sucht
/// nach jedem Treffer den nächsten Gegner im Suchradius. Findet es keinen, fliegt es geradeaus, prallt von
/// Wänden und Hindernissen ab und sucht dabei weiter. Es verschwindet nach seinem letzten Treffer oder nach
/// <see cref="Lifetime"/>. Auf dem Weg zu einem Ziel fliegt es über Hindernisse hinweg.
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
    private const float TrailLength = 28.0f;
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

    /// <summary>Grafik des Gummis. Null = Platzhalter.</summary>
    public Texture2D Texture { get; init; }

    private Node2D _target;
    private Vector2 _direction = Vector2.Right;
    private double _age;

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
        if (_age >= Lifetime)
        {
            QueueFree();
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
        DrawLine(-_direction * TrailLength, Vector2.Zero, new Color(1.0f, 1.0f, 1.0f, 0.45f), 4.0f);

        DrawSetTransform(Vector2.Zero, (float)_age * SpinSpeed, Vector2.One);
        if (Texture != null)
        {
            WeaponArt.DrawCentered(this, Texture, Vector2.Zero);
            return;
        }

        var body = new Rect2(-BodySize / 2.0f, BodySize);
        DrawRect(body, PinkColor);
        DrawRect(new Rect2(body.Position, new Vector2(BodySize.X * 0.4f, BodySize.Y)), BlueColor);
        DrawRect(body, Colors.White, false, 2.0f);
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
        if (enemy.HasMethod("TakeDamage"))
        {
            enemy.Call("TakeDamage", Damage);
        }

        HitsLeft--;
        if (SplitCount > 0)
        {
            Split();
            QueueFree();
        }
        else if (HitsLeft <= 0)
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
