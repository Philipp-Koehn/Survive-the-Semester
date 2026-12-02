using Godot;

// Hausaufgabenstapel (lila): langsam und zäh, lädt aber in Abständen sichtbar auf (bleibt stehen und blinkt)
// und sprintet dann auf den Spieler zu. Die Richtung wird erst am Ende des Aufladens festgelegt.
// Kein Sturm durch Hindernisse: vor dem Aufladen und beim Festlegen der Richtung wird der Weg in Körperbreite
// geprüft, im Sprint endet der Sturm beim ersten Anstoßen. Nicht während eines Umwegs oder auf dem Weg zur Tür.
// Sturm-Logik: DashAttack (dieselbe wie bei den Bossen).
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
}
