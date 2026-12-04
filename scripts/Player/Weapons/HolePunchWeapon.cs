using Godot;

/// <summary>
/// Locher (Story 018, design/waffen-konzept.md, 3.4): wirkt wie eine Schrotflinte. Ein Konfetti-Kegel in
/// Richtung des nächsten Gegners trifft jeden Gegner darin einmal, ganz nah mit vollem Schaden, weiter weg
/// mit immer weniger. Alle Entfernungen zählen vom Spieler bis zum Rand des Gegners, damit auch große Bosse
/// erreichbar sind.
/// Ultimate "Doppellochung": eine zweite Salve folgt kurz darauf in dieselbe Richtung, und getroffene Gegner
/// brennen (<see cref="BurnEffect"/>). Die zweite Salve entfällt, wenn bis dahin eine andere Waffe gewählt
/// ist. Der Schadensfaktor der Ultimate steht in der Szene (<see cref="Weapon.UltimateDamageMultiplier"/>).
/// </summary>
public partial class HolePunchWeapon : Weapon
{
    /// <summary>Öffnungswinkel des Kegels in Grad.</summary>
    // Höchstens 359: bei 360 Grad lässt sich der gezeichnete Kegel nicht mehr als Fläche füllen.
    [Export(PropertyHint.Range, "1,359,1")]
    public float ConeAngleDegrees { get; set; } = 60.0f;

    /// <summary>Bis zu dieser Entfernung (Pixel bis zum Gegnerrand) gilt der volle Schaden. Berührung ist 28.</summary>
    [Export]
    public float FullDamageDistance { get; set; } = 45.0f;

    /// <summary>Anteil des Schadens an der Reichweitengrenze. Dazwischen fällt der Schaden gleichmäßig ab.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float MinDamageFactor { get; set; } = 0.3f;

    /// <summary>Ultimate: Brandschaden je Tick, mit Schadens-Multiplikator und Krit wie ein Treffer.</summary>
    [Export]
    public int BurnDamage { get; set; } = 5;

    /// <summary>Ultimate: Sekunden zwischen zwei Brand-Ticks.</summary>
    [Export(PropertyHint.Range, "0.05,2,0.05,or_greater")]
    public double BurnInterval { get; set; } = 0.5;

    /// <summary>Ultimate: Brenndauer in Sekunden nach dem letzten Treffer.</summary>
    [Export]
    public double BurnDuration { get; set; } = 3.0;

    /// <summary>Doppellochung: Sekunden zwischen der ersten und der zweiten Salve.</summary>
    // Größer als 0: bei 0 käme die zweite Salve nie.
    [Export(PropertyHint.Range, "0.05,2,0.05,or_greater")]
    public double SecondSalvoDelay { get; set; } = 0.25;

    /// <summary>So viele Sekunden fliegt das Konfetti. Nur Anzeige.</summary>
    [Export(PropertyHint.Range, "0.05,2,0.05,or_greater")]
    public double ConfettiDuration { get; set; } = 0.3;

    /// <summary>So viele Schnipsel hat eine Salve. Nur Anzeige.</summary>
    [Export]
    public int ConfettiCount { get; set; } = 28;

    /// <summary>Bilder der Schnipsel. Leer = bunte Quadrate.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> ConfettiTextures { get; set; } = new();

    /// <summary>Ultimate: Bildfolge der Flammen auf brennenden Gegnern. Leer = keine Flammen.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> FlameTextures { get; set; } = new();

    private double _secondSalvoLeft;
    private Vector2 _salvoDirection;

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        // Vor base: so zählt die Wartezeit erst ab dem Frame nach der ersten Salve.
        if (_secondSalvoLeft > 0)
        {
            _secondSalvoLeft = IsActive ? _secondSalvoLeft - delta : 0;
            if (IsActive && _secondSalvoLeft <= 0)
            {
                Punch(isSecondSalvo: true);
            }
        }

        base._PhysicsProcess(delta);
    }

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindNearestByEdge();
        if (target == null)
        {
            return false;
        }

        _salvoDirection = GlobalPosition.DirectionTo(target.GlobalPosition);
        Punch();
        if (HasUltimate)
        {
            _secondSalvoLeft = SecondSalvoDelay;
        }

        return true;
    }

    // Eine Salve von der aktuellen Position aus, mit eigenem Schadenswurf.
    private void Punch(bool isSecondSalvo = false)
    {
        Vector2 origin = GlobalPosition;
        Vector2 direction = _salvoDirection;
        float halfAngle = Mathf.DegToRad(ConeAngleDegrees) / 2.0f;

        int fullDamage = RollHitDamage();
        // Ein Brand-Wurf pro Salve, wie beim Treffer.
        int burnDamage = HasUltimate ? Stats?.RollDamage(BurnDamage) ?? BurnDamage : 0;

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion() || !enemy.HasMethod("TakeDamage"))
            {
                continue;
            }

            float distance = DistanceToEdge(origin, enemy);
            if (distance > Range || Mathf.Abs(direction.AngleTo(enemy.GlobalPosition - origin)) > halfAngle)
            {
                continue;
            }

            enemy.Call("TakeDamage", Mathf.RoundToInt(fullDamage * DamageFactorAt(distance)));
            if (HasUltimate && !enemy.IsQueuedForDeletion())
            {
                BurnEffect.Apply(enemy, burnDamage, BurnInterval, BurnDuration, FlameTextures);
            }
        }

        AddChild(new ConfettiBurst
        {
            TopLevel = true,
            Position = origin,
            Direction = direction,
            Radius = Range,
            HalfAngle = halfAngle,
            Duration = ConfettiDuration,
            PieceCount = ConfettiCount,
            PieceTextures = ConfettiTextures,
            IsBright = isSecondSalvo,
        });
        SoundManager.PlayWennDa("locher");
    }

    // 1 bis FullDamageDistance, dann gleichmäßig bis MinDamageFactor an der Reichweitengrenze.
    private float DamageFactorAt(float distance)
    {
        if (distance <= FullDamageDistance)
        {
            return 1.0f;
        }

        return Mathf.Lerp(1.0f, MinDamageFactor, (distance - FullDamageDistance) / (Range - FullDamageDistance));
    }

    private static float DistanceToEdge(Vector2 origin, Node2D enemy)
    {
        float radius = enemy is Enemy body ? body.BodyRadiusCached : 0.0f;
        return Mathf.Max(0.0f, origin.DistanceTo(enemy.GlobalPosition) - radius);
    }

    private Node2D FindNearestByEdge()
    {
        Node2D nearest = null;
        float nearestDistance = Range;

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion())
            {
                continue;
            }

            float distance = DistanceToEdge(GlobalPosition, enemy);
            if (distance <= nearestDistance)
            {
                nearest = enemy;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
