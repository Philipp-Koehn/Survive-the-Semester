using Godot;

// Loot-Spender: ein Hindernis (wie Obstacle), das in zufälligen Abständen aufspringt und ein Loot auswirft.
// Animation: Eine Klappe öffnet sich zur Vorderseite (FrontDirection), das Hindernis blitzt kurz auf,
// das Loot springt heraus und landet an der nächsten freien Stelle (SpawnPlacement). Danach schließt die Klappe.
// Bei mehreren Kacheln quer zur Vorderseite (z. B. Spindreihe, Paketstation) öffnet sich ein zufälliges Fach.
// Loot nur in den vorhandenen Arten (XP, Schild, Leben), Wirkung über PlayerBridge (in Pickup).
// Genutzt für: Spinde (LockerRow), Paketstation, Bücherwagen, Tablettwagen, Fundkiste.
[Tool]
public partial class LootDispenser : Obstacle
{
	// Für Sounds (Tim), wie bei LevelElement
	[Signal] public delegate void TriggeredEventHandler(string eventName);

	[Export] public Vector2 FrontDirection = Vector2.Down; // Seite, aus der das Loot kommt
	[Export] public double MinInterval = 45.0;              // Sekunden bis zum nächsten Aufspringen
	[Export] public double MaxInterval = 90.0;
	[Export] public double OpenDuration = 2.0;
	[Export] public int XpWeight = 5;
	[Export] public int ShieldWeight = 3;
	[Export] public int HealWeight = 2;
	[Export] public int XpAmount = 10;
	[Export] public int ShieldAmount = 10;
	[Export] public int HealAmount = 10;
	[Export] public string TriggerName = "spender_auf";      // Ereignis für Sounds
	[Export] public bool ShowSegments = true;               // Trennlinien zwischen den Fächern

	public int OpenCount { get; private set; }               // wie oft schon aufgesprungen (Tests)

	private readonly RandomNumberGenerator _rng = new();
	private double _nextOpen;
	private int _openSlot = -1;
	private float _openAmount;      // 0 = zu, 1 = Klappe ganz offen

	private bool FrontIsVertical => Mathf.Abs(FrontDirection.Y) >= Mathf.Abs(FrontDirection.X);
	private int Slots => Mathf.Max(1, FrontIsVertical ? SizeInTiles.X : SizeInTiles.Y);

	public override void _Ready()
	{
		base._Ready();
		if (Engine.IsEditorHint()) return;
		_rng.Randomize();
		_nextOpen = _rng.RandfRange((float)MinInterval * 0.3f, (float)MaxInterval); // nicht alle gleichzeitig
	}

	public override void _Process(double delta)
	{
		if (Engine.IsEditorHint() || _openSlot >= 0) return;
		_nextOpen -= delta;
		if (_nextOpen > 0) return;
		_nextOpen = _rng.RandfRange((float)MinInterval, (float)MaxInterval);
		PopOpen();
	}

	// Springt sofort auf (öffentlich für Tests)
	public void PopOpen()
	{
		if (_openSlot >= 0) return;
		_openSlot = _rng.RandiRange(0, Slots - 1);
		OpenCount++;

		Tween tween = CreateTween();
		tween.TweenMethod(Callable.From<float>(SetOpen), 0f, 1f, 0.15).SetTrans(Tween.TransitionType.Back);
		tween.Parallel().TweenProperty(this, "modulate", new Color(1.5f, 1.5f, 1.5f), 0.08);
		tween.Chain().TweenProperty(this, "modulate", Colors.White, 0.2);
		tween.TweenInterval(OpenDuration);
		tween.TweenMethod(Callable.From<float>(SetOpen), 1f, 0f, 0.3);
		tween.TweenCallback(Callable.From(() => _openSlot = -1));

		// Loot aus dem Fach an die Vorderseite und dann an die nächste freie Stelle davor
		Vector2 front = FrontDirection.Normalized();
		Vector2 slotCenter = FrontIsVertical
			? new Vector2(-PixelSize.X / 2f + TileSize * (_openSlot + 0.5f), 0)
			: new Vector2(0, -PixelSize.Y / 2f + TileSize * (_openSlot + 0.5f));
		float frontEdge = Mathf.Abs(front.X) * PixelSize.X / 2f + Mathf.Abs(front.Y) * PixelSize.Y / 2f;
		Vector2 from = GlobalPosition + slotCenter + front * frontEdge;
		Vector2 to = SpawnPlacement.FindFreeNear(GetTree(), from + front * 60f, 20f);

		Pickup.Kind kind = PickKind();
		int amount = kind switch { Pickup.Kind.Xp => XpAmount, Pickup.Kind.Heal => HealAmount, _ => ShieldAmount };
		Pickup.Spawn(GetParent(), from, to, kind, amount);
		EmitSignal(SignalName.Triggered, TriggerName);
	}

	private Pickup.Kind PickKind()
	{
		int xp = Mathf.Max(0, XpWeight), shield = Mathf.Max(0, ShieldWeight), heal = Mathf.Max(0, HealWeight);
		int total = xp + shield + heal;
		if (total == 0) return Pickup.Kind.Xp;
		int roll = _rng.RandiRange(1, total);
		if (roll <= xp) return Pickup.Kind.Xp;
		if (roll <= xp + shield) return Pickup.Kind.Shield;
		return Pickup.Kind.Heal;
	}

	private void SetOpen(float value)
	{
		_openAmount = value;
		QueueRedraw();
	}

	public override void _Draw()
	{
		base._Draw();
		Vector2 size = PixelSize;
		bool vertical = FrontIsVertical;

		// Trennlinien zwischen den Fächern
		if (ShowSegments)
		{
			for (int i = 1; i < Slots; i++)
			{
				if (vertical)
				{
					float x = -size.X / 2f + i * TileSize;
					DrawLine(new Vector2(x, -size.Y / 2f), new Vector2(x, size.Y / 2f), Color.Darkened(0.4f), 2f);
				}
				else
				{
					float y = -size.Y / 2f + i * TileSize;
					DrawLine(new Vector2(-size.X / 2f, y), new Vector2(size.X / 2f, y), Color.Darkened(0.4f), 2f);
				}
			}
		}

		if (_openSlot < 0 || _openAmount <= 0) return;

		// Offenes Fach: dunkles Inneres, Klappe klappt zur Vorderseite heraus
		Vector2 front = FrontDirection.Normalized();
		if (vertical)
		{
			float left = -size.X / 2f + _openSlot * TileSize;
			DrawRect(new Rect2(left + 4, -size.Y / 2f + 4, TileSize - 8, size.Y - 8), new Color(0.08f, 0.08f, 0.1f));
			float edge = front.Y >= 0 ? size.Y / 2f : -size.Y / 2f;
			DrawRect(new Rect2(left, edge, 8, 40f * _openAmount * (front.Y >= 0 ? 1 : -1)).Abs(), Color.Lightened(0.3f));
		}
		else
		{
			float top = -size.Y / 2f + _openSlot * TileSize;
			DrawRect(new Rect2(-size.X / 2f + 4, top + 4, size.X - 8, TileSize - 8), new Color(0.08f, 0.08f, 0.1f));
			float edge = front.X >= 0 ? size.X / 2f : -size.X / 2f;
			DrawRect(new Rect2(edge, top, 40f * _openAmount * (front.X >= 0 ? 1 : -1), 8).Abs(), Color.Lightened(0.3f));
		}
	}
}
