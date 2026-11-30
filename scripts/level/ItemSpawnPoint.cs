using Godot;

// Item-Punkt: erzeugt in zufälligen Abständen ein Loot (Pickup) an der nächsten freien Stelle
// (SpawnPlacement, nie in Hindernissen oder Sperrzonen). Ein neues erst, wenn das letzte eingesammelt
// oder verschwunden ist. Ein dezenter Kreis am Boden zeigt die Stelle, damit man sie wiederfindet.
// Die Art des Loots wird nach Gewichten gewählt (XP, Schild, Leben). Die Wirkung läuft über PlayerBridge.
public partial class ItemSpawnPoint : LevelElement
{
	[Export] public double MinInterval = 40.0;
	[Export] public double MaxInterval = 70.0;
	[Export] public double FirstDelayMax = 20.0;   // erstes Loot nach zufällig 0..FirstDelayMax Sekunden
	[Export] public int XpWeight = 5;
	[Export] public int ShieldWeight = 3;
	[Export] public int HealWeight = 2;
	[Export] public int XpAmount = 10;
	[Export] public int ShieldAmount = 10;
	[Export] public int HealAmount = 10;
	[Export] public float MarkerRadius = 26f;
	[Export] public Color MarkerColor = new(1f, 1f, 1f, 0.18f);

	public Pickup Current => _current != null && IsInstanceValid(_current) ? _current : null;

	private readonly RandomNumberGenerator _rng = new();
	private Pickup _current;
	private double _nextSpawn;

	public override void _Ready()
	{
		ZAsRelative = false;
		ZIndex = RoomFloorZ;
		AddToGroup("item_spawn_points");
		_rng.Randomize();
		_nextSpawn = _rng.RandfRange(0f, (float)FirstDelayMax);
	}

	public override void _Process(double delta)
	{
		if (Current != null) return; // erst wenn das letzte weg ist
		_nextSpawn -= delta;
		if (_nextSpawn > 0) return;
		_nextSpawn = _rng.RandfRange((float)MinInterval, (float)MaxInterval);
		SpawnNow();
	}

	// Erzeugt sofort ein Loot (öffentlich für Tests)
	public Pickup SpawnNow()
	{
		if (Current != null) return Current;
		Pickup.Kind kind = PickKind();
		int amount = kind switch { Pickup.Kind.Xp => XpAmount, Pickup.Kind.Heal => HealAmount, _ => ShieldAmount };
		Vector2 target = SpawnPlacement.FindFreeNear(GetTree(), GlobalPosition, 20f);
		_current = Pickup.Spawn(GetParent(), GlobalPosition, target, kind, amount);
		Trigger("item_erscheint");
		return _current;
	}

	private Pickup.Kind PickKind()
	{
		int total = Mathf.Max(0, XpWeight) + Mathf.Max(0, ShieldWeight) + Mathf.Max(0, HealWeight);
		if (total == 0) return Pickup.Kind.Xp;
		int roll = _rng.RandiRange(1, total);
		if (roll <= XpWeight) return Pickup.Kind.Xp;
		if (roll <= XpWeight + ShieldWeight) return Pickup.Kind.Shield;
		return Pickup.Kind.Heal;
	}

	public override void _Draw()
	{
		DrawArc(Vector2.Zero, MarkerRadius, 0, Mathf.Tau, 24, MarkerColor, 2f);
		DrawCircle(Vector2.Zero, 4f, MarkerColor);
	}
}
