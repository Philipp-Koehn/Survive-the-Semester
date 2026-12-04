using Godot;

/// <summary>
/// Locher (Story 018, design/waffen-konzept.md, 3.4): wirkt wie eine Schrotflinte. Ein Konfetti-Kegel in
/// Richtung des nächsten Gegners trifft jeden Gegner darin einmal, ganz nah mit vollem Schaden, weiter weg
/// mit immer weniger. Alle Entfernungen zählen vom Spieler bis zum Rand des Gegners, damit auch große Bosse
/// erreichbar sind.
/// Ultimate "Doppellochung": eine zweite Salve folgt kurz darauf in dieselbe Richtung, und getroffene Gegner
/// brennen (<see cref="BurnEffect"/>). Die zweite Salve entfällt, wenn bis dahin eine andere Waffe gewählt
/// ist. Der Schadensfaktor der Ultimate steht in der Szene (<see cref="Weapon.UltimateDamageMultiplier"/>).
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Tacker (A) oder Konfettiregen (B),
/// Knoten 3 Großauftrag (A) oder Aktenordner (B). Jede Salve zählt einzeln, auch die zweite der Doppellochung.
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

    /// <summary>Tacker: Tempo-Faktor getroffener Gegner.</summary>
    [ExportGroup("Skilltree")]
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float StaplerSpeedFactor { get; set; } = 0.6f;

    /// <summary>Tacker: Sekunden, die die Bremse hält.</summary>
    [Export]
    public double StaplerDuration { get; set; } = 1.5;

    /// <summary>Konfettiregen: Sekunden, die das Konfetti liegen bleibt.</summary>
    [Export]
    public double ConfettiRainDuration { get; set; } = 1.5;

    /// <summary>Konfettiregen: Sekunden zwischen zwei Ticks.</summary>
    [Export(PropertyHint.Range, "0.05,2,0.05,or_greater")]
    public double ConfettiRainInterval { get; set; } = 0.5;

    /// <summary>Konfettiregen: Schaden je Tick als Anteil des vollen Treffers der Salve.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float ConfettiRainDamageShare { get; set; } = 0.15f;

    /// <summary>Großauftrag: jede so vielte Salve ist verstärkt.</summary>
    [Export(PropertyHint.Range, "1,10,1,or_greater")]
    public int BulkOrderEvery { get; set; } = 3;

    /// <summary>Großauftrag: Faktor auf den Treffer der verstärkten Salve.</summary>
    [Export]
    public float BulkOrderDamageMultiplier { get; set; } = 2.0f;

    /// <summary>Aktenordner: so viel Schild lädt jede treffende Salve nach.</summary>
    [Export]
    public int FolderShield { get; set; } = 3;

    // Nur Aussehen.
    private const double FolderFlashSeconds = 0.35;
    private const float FolderFlashRadius = 46.0f;
    private const float FolderFlashWidth = 6.0f;
    private const int FolderFlashSegments = 32;
    private static readonly Color StaplerColor = new(0.75f, 0.78f, 0.85f);
    private static readonly Color FolderColor = new(0.3f, 0.85f, 1.0f);

    private double _secondSalvoLeft;
    private Vector2 _salvoDirection;
    private int _salvoCount;
    private double _folderFlashLeft;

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

        if (_folderFlashLeft > 0)
        {
            _folderFlashLeft -= delta;
            QueueRedraw();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (_folderFlashLeft <= 0)
        {
            return;
        }

        float fade = (float)(_folderFlashLeft / FolderFlashSeconds);
        DrawArc(Vector2.Zero, FolderFlashRadius, 0.0f, Mathf.Tau, FolderFlashSegments,
            new Color(FolderColor, fade), FolderFlashWidth);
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

        _salvoCount++;
        bool isBulkOrder = HasSkill(3, SkillSide.A) && _salvoCount % BulkOrderEvery == 0;
        int fullDamage = RollHitDamage();
        if (isBulkOrder)
        {
            fullDamage = Mathf.RoundToInt(fullDamage * BulkOrderDamageMultiplier);
        }

        // Ein Brand-Wurf pro Salve, wie beim Treffer.
        int burnDamage = HasUltimate ? Stats?.RollDamage(BurnDamage) ?? BurnDamage : 0;
        bool hasHit = false;

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion() || !enemy.HasMethod("TakeDamage"))
            {
                continue;
            }

            if (!IsInCone(origin, direction, halfAngle, Range, enemy))
            {
                continue;
            }

            hasHit = true;
            enemy.Call("TakeDamage", Mathf.RoundToInt(fullDamage * DamageFactorAt(DistanceToEdge(origin, enemy))));
            if (HasSkill(2, SkillSide.A) && enemy is Enemy stapled)
            {
                TimedSlow.Apply(stapled, "tacker", StaplerSpeedFactor, StaplerDuration, StaplerColor);
                ShowSkillOnEnemy(stapled, 2);
            }

            if (HasUltimate && !enemy.IsQueuedForDeletion())
            {
                BurnEffect.Apply(enemy, burnDamage, BurnInterval, BurnDuration, FlameTextures);
            }
        }

        if (hasHit && HasSkill(3, SkillSide.B))
        {
            Stats?.RestoreShield(FolderShield);
            _folderFlashLeft = FolderFlashSeconds;
            ShowSkillAbovePlayer(3);
        }

        if (isBulkOrder)
        {
            ShowSkillAbovePlayer(3);
        }

        if (HasSkill(2, SkillSide.B))
        {
            LeaveConfetti(origin, direction, halfAngle, fullDamage);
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
            IsBulkOrder = isBulkOrder,
        });
        SoundManager.PlayWennDa("locher");
    }

    // Der Kegel bleibt als Feld liegen, mit der Reichweite zum Zeitpunkt der Salve.
    private void LeaveConfetti(Vector2 origin, Vector2 direction, float halfAngle, int fullDamage)
    {
        float radius = Range;
        AddChild(new ConfettiField
        {
            TopLevel = true,
            Position = origin,
            Direction = direction,
            Radius = radius,
            HalfAngle = halfAngle,
            Damage = Mathf.RoundToInt(fullDamage * ConfettiRainDamageShare),
            TickInterval = ConfettiRainInterval,
            Duration = ConfettiRainDuration,
            PieceCount = ConfettiCount,
            PieceTextures = ConfettiTextures,
            Covers = enemy => IsInCone(origin, direction, halfAngle, radius, enemy),
        });
    }

    private static bool IsInCone(Vector2 origin, Vector2 direction, float halfAngle, float radius, Node2D enemy)
    {
        return DistanceToEdge(origin, enemy) <= radius
            && Mathf.Abs(direction.AngleTo(enemy.GlobalPosition - origin)) <= halfAngle;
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
