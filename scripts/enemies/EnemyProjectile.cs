using Godot;

// Geschoss der Bosse und der Müdigkeit: fliegt geradeaus, trifft den Spieler über TakeDamage
// (bei Damage 0 kein Schaden) und optional mit Verlangsamung (PlayerBridge.ApplySlow),
// und verschwindet an Wänden und Hindernissen oder nach Lifetime Sekunden.
// Bewusst NICHT in der Group "enemies": Waffen zielen nicht darauf, und es gibt keine XP.
// Erzeugt wird es immer über Fire(...), damit es dafür nur eine Stelle gibt.
public partial class EnemyProjectile : Area2D
{
	// Trifft den Spieler (z. B. für einen Treffer-Sound oder Tests)
	[Signal] public delegate void HitPlayerEventHandler(Node player);

	[Export(PropertyHint.Range, "0.1,1,0.05")] public float SlowFactor = 1f; // 1 = keine Verlangsamung
	[Export] public double SlowDuration = 0;
	[Export] public float Speed = 300f;
	[Export] public int Damage = 8;
	[Export] public double Lifetime = 5.0;
	[Export] public float Radius = 10f;               // nur Zeichnung, die Hitbox steht in der Szene
	[Export] public Color Color = new(1f, 0.85f, 0.2f);

	public Vector2 Direction { get; set; } = Vector2.Right;

	private static PackedScene _defaultScene;

	// Erzeugt ein Geschoss bei "from" in Richtung "direction" (Länge 1) als Geschwister von "owner".
	// scene leer = enemy_projectile.tscn.
	public static EnemyProjectile Fire(Node2D owner, PackedScene scene, Vector2 from, Vector2 direction, float speed,
									   int damage, Color color, float radius = 10f, float slowFactor = 1f, double slowDuration = 0)
	{
		scene ??= _defaultScene ??= GD.Load<PackedScene>("res://scenes/enemies/enemy_projectile.tscn");
		if (scene?.Instantiate() is not EnemyProjectile projectile) return null;
		projectile.Direction = direction;
		projectile.Speed = speed;
		projectile.Damage = damage;
		projectile.Color = color;
		projectile.SlowFactor = slowFactor;
		projectile.SlowDuration = slowDuration;
		if (!Mathf.IsEqualApprox(radius, projectile.Radius))
		{
			projectile.Radius = radius;
			if (projectile.GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is { Shape: CircleShape2D circle } cs)
				cs.Shape = new CircleShape2D { Radius = radius }; // eigene Form, die Szene teilt ihre
		}
		owner.GetParent().AddChild(projectile);
		projectile.GlobalPosition = from;
		return projectile;
	}

	public override void _Ready()
	{
		AddToGroup("enemy_attacks"); // wird beim Ortswechsel mit entfernt
		ZIndex = 5;
		BodyEntered += OnBodyEntered;
	}

	public override void _PhysicsProcess(double delta)
	{
		GlobalPosition += Direction * Speed * (float)delta;
		Lifetime -= delta;
		if (Lifetime <= 0)
			QueueFree();
	}

	public override void _Draw()
	{
		// Platzhalter: Kreis mit dunklem Rand
		DrawCircle(Vector2.Zero, Radius, Color);
		DrawArc(Vector2.Zero, Radius, 0, Mathf.Tau, 16, Colors.Black, 2f);
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body.IsInGroup("player"))
		{
			if (Damage > 0) body.Call("TakeDamage", Damage);
			if (SlowFactor < 1f && SlowDuration > 0) PlayerBridge.ApplySlow(body, SlowFactor, SlowDuration);
			EmitSignal(SignalName.HitPlayer, body);
			QueueFree();
		}
		else if (body is StaticBody2D) // Wände und Hindernisse
		{
			QueueFree();
		}
		// Andere Gegner werden durchflogen
	}
}
