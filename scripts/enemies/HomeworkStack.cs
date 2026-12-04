using Godot;

// Hausaufgabenstapel (lila): langsam und zäh, lädt aber in Abständen sichtbar auf (bleibt stehen und blinkt)
// und sprintet dann auf den Spieler zu. Die Richtung wird erst am Ende des Aufladens festgelegt.
// Kein Sturm durch Hindernisse: vor dem Aufladen und beim Festlegen der Richtung wird der Weg in Körperbreite
// geprüft, im Sprint endet der Sturm beim ersten Anstoßen. Nicht während eines Umwegs oder auf dem Weg zur Tür.
// Sturm-Logik: DashAttack (dieselbe wie bei den Bossen).
// Teilung: Stirbt der Stapel wirklich (Die, nicht Dissolve), entstehen SplitCount kleine Gegner (Deadlines)
// links und rechts neben ihm, quer zur Richtung zum Spieler, an freien, erreichbaren Stellen.
// Sie bekommen die Werte der Woche (Enemy._Ready), kurz Schutz ohne Kontaktschaden und weniger XP.
// Abgespaltene Gegner teilen sich nie selbst (keine Kette).
public partial class HomeworkStack : Enemy
{
	[ExportGroup("Sturmangriff")]
	[Export] public double DashInterval = 4.0;       // Abstand zwischen zwei Stürmen
	[Export] public double DashFirstDelayMin = 1.0;  // erster Sturm zufällig nach Min–Max s (nicht alle gleichzeitig)
	[Export] public double DashFirstDelayMax = 4.0;
	[Export] public double DashWindup = 0.7;         // so lange steht er still und blinkt
	[Export] public float DashSpeed = 380f;
	[Export] public double DashDuration = 0.5;
	[Export] public float DashMinDistance = 120f;    // nur, wenn der Spieler so weit weg ist …
	[Export] public float DashMaxDistance = 420f;    // … und nicht weiter
	[Export] public double DashRetryTime = 1.0;      // Bedingungen nicht erfüllt: so lange bis zum nächsten Versuch
	[Export] public Color DashWarningColor = new(1f, 1f, 1f);

	[ExportGroup("Teilung")]
	[Export] public int SplitCount = 2;                // so viele neue Gegner beim Tod (0 = aus)
	[Export] public PackedScene SplitScene;            // welcher Typ (leer = keine Teilung), Standard: Deadline
	[Export] public double SplitGraceTime = 0.4;       // so lange kein Kontaktschaden nach dem Erscheinen
	[Export] public float SplitDistance = 40f;         // Abstand von der Mitte des Stapels zur Mitte des neuen Gegners
	[Export] public float SplitXpMultiplier = 0.5f;    // XP-Faktor der neuen Gegner (Enemy.XpMultiplier)

	// Wurde dieser Stapel selbst abgespalten? Dann teilt er sich nicht (gegen eine Endlos-Kette)
	public bool IsSplitOffspring { get; private set; }

	private readonly DashAttack _dash = new();
	private double _dashLeft;
	private Sprite2D _sprite;
	private Color _baseColor = Colors.White;

	public bool IsDashWindup => _dash.IsWindup;
	public bool IsDashing => _dash.IsDashing;
	public Vector2 DashDirection => _dash.Direction;

	protected override bool UsesDetours => !_dash.IsActive;
	protected override bool UsesSeparation => !_dash.IsActive && base.UsesSeparation;

	public override void _Ready()
	{
		base._Ready();
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (_sprite != null) _baseColor = _sprite.Modulate;
		_dashLeft = GD.RandRange(DashFirstDelayMin, DashFirstDelayMax);
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta); // Bewegung (über GetMoveDirection), Kontaktschaden, Umwege
		if (Player == null || !IsInstanceValid(Player) || Health <= 0) return;

		// Auf dem Weg zur Tür kein Sturm
		if (Waypoint.HasValue && _dash.IsActive)
		{
			_dash.Stop(_sprite, _baseColor);
			ResetDetourState();
		}

		if (_dash.IsActive)
		{
			if (_dash.Update(delta, this, Player.GlobalPosition, DashDuration, _sprite, _baseColor, DashWarningColor, CanDashTowards))
			{
				ResetDetourState(); // danach normal weiter, Messfenster für Umwege neu
				_dashLeft = DashInterval;
			}
			return;
		}

		if (DashInterval <= 0) return;
		_dashLeft -= delta;
		if (_dashLeft > 0) return;

		if (CanStartDash())
		{
			_dash.StartWindup(DashWindup);
			EmitSignal(Enemy.SignalName.DashStarted, this);
		}
		else
		{
			_dashLeft = DashRetryTime;
		}
	}

	private bool CanStartDash()
	{
		if (HasDetour || Waypoint.HasValue) return false;
		float distance = GlobalPosition.DistanceTo(Player.GlobalPosition);
		if (distance < DashMinDistance || distance > DashMaxDistance) return false;
		return CanDashTowards(GlobalPosition.DirectionTo(Player.GlobalPosition));
	}

	// Ist der ganze Sprintweg in Körperbreite frei (Hindernisse) und in der Arena?
	private bool CanDashTowards(Vector2 direction)
	{
		Vector2 end = GlobalPosition + direction * DashSpeed * SpeedFactor * (float)DashDuration;
		float radius = BodyRadiusCached;
		if (GetTree().GetFirstNodeInGroup("arena") is ArenaFloor arena && !arena.IsInside(end, radius)) return false;
		return SpawnPlacement.IsPathClear(GetTree(), GlobalPosition, end, radius)
			&& !SpawnPlacement.OverlapsObstacle(GetTree(), end, radius - 1f);
	}

	protected override Vector2 GetMoveDirection()
	{
		if (_dash.IsWindup) return Vector2.Zero;
		if (_dash.IsDashing) return _dash.Direction;
		return base.GetMoveDirection();
	}

	protected override float GetMoveSpeed() => _dash.IsDashing ? DashSpeed : Speed;

	// Nur beim echten Tod. Dissolve (Phasenwechsel, Semesterferien) ruft Die nie auf.
	protected override void Die()
	{
		Split();
		base.Die();
	}

	private void Split()
	{
		if (SplitCount <= 0 || SplitScene == null || IsSplitOffspring || !IsInsideTree()) return;
		var spawner = GetTree().GetFirstNodeInGroup("enemy_spawner") as EnemySpawner;
		if (spawner == null) return;

		// quer zur Richtung zum Spieler (nicht auf ihn zu), gleichmäßig verteilt
		Vector2 toPlayer = Player != null && IsInstanceValid(Player)
			? GlobalPosition.DirectionTo(Player.GlobalPosition) : Vector2.Right;
		if (toPlayer == Vector2.Zero) toPlayer = Vector2.Right;
		float baseAngle = toPlayer.Angle() + Mathf.Pi / 2f;

		for (int i = 0; i < SplitCount; i++)
		{
			var child = SplitScene.Instantiate<Node2D>();
			float radius = SpawnPlacement.BodyRadius(child);
			float angle = baseAngle + Mathf.Tau * i / SplitCount;
			Vector2 desired = GlobalPosition + Vector2.FromAngle(angle) * SplitDistance;
			Vector2 pos = SpawnPlacement.FindFreeReachable(GetTree(), GlobalPosition, desired, radius, BodyRadiusCached + SplitDistance * 2f);

			if (child is Enemy enemy)
			{
				enemy.XpMultiplier = SplitXpMultiplier;
				enemy.SetContactGrace(SplitGraceTime);
				enemy.Waypoint = Waypoint; // im Nebenraum: weiter zur selben Tür
			}
			if (child is HomeworkStack stack) stack.IsSplitOffspring = true;
			spawner.AddOffspring(child, pos, this);
		}
	}
}
