using Godot;

// Prüfungs-Boss: verfolgt den Spieler wie ein normaler Gegner,
// ruft aber regelmäßig kleinere Gegner ("Prüfungsfragen") herbei.
// Ohne MinionScene ruft der Boss niemanden. Bosse mit eigenen Angriffen erben davon (ExamBoss).
public partial class Boss : Enemy
{
	// Für eine Boss-Lebensleiste in der UI (Fabian)
	[Signal] public delegate void HealthChangedEventHandler(int health, int maxHealth);

	[Export] public string BossName = "Zwischenprüfung";
	[Export] public PackedScene MinionScene;      // welcher Gegner herbeigerufen wird
	[Export] public double SummonInterval = 4.0;  // Sekunden zwischen zwei Beschwörungen
	[Export] public int MinionsPerSummon = 3;
	[Export] public float SummonRadius = 150f;    // Abstand der Helfer zum Boss
	[Export] public int MaxMinionsAlive = 12;     // höchstens so viele eigene Helfer gleichzeitig (zusätzlich zu MaxEnemies)
	[Export] public int MinionTotal = 0;          // höchstens so viele Helfer insgesamt (0 = unbegrenzt)

	public int MinionsSummonedTotal { get; private set; }

	private double _summonLeft;
	private readonly System.Collections.Generic.List<Node> _minions = new();

	// Bosse haben feste Leben und wachsen nicht mit der Woche
	protected override bool ScalesWithWeek => false;

	// Darf der Boss gerade Helfer rufen? (ExamBoss z. B. erst in Phase 2)
	protected virtual bool CanSummon => true;

	// Weitere Grenze für eine Beschwörung (ExamBoss mit Phasen: alle kleinen Gegner zusammen)
	protected virtual int SummonRoom => int.MaxValue;

	public override void _Ready()
	{
		base._Ready();
		AddToGroup("bosses");
		_summonLeft = SummonInterval;
		GD.Print($"{BossName} erscheint! ({MaxHealth} HP)");
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta); // normale Verfolgung und Kontaktschaden

		if (MinionScene == null || !CanSummon) return;

		_summonLeft -= delta;
		if (_summonLeft <= 0)
		{
			_summonLeft = SummonInterval;
			SummonMinions();
		}
	}

	// Ruft sofort count Helfer (z. B. am Ende eines Phasenwechsels), unabhängig vom Takt
	protected void SummonNow(PackedScene scene, int count)
	{
		if (scene == null || count <= 0) return;
		PackedScene saved = MinionScene;
		int savedCount = MinionsPerSummon;
		MinionScene = scene;
		MinionsPerSummon = count;
		SummonMinions();
		MinionScene = saved;
		MinionsPerSummon = savedCount;
	}

	protected void ResetSummonTimer() => _summonLeft = SummonInterval;

	// Gesamtzähler neu beginnen (z. B. neue Phase des Endbosses)
	protected void ResetMinionTotal() => MinionsSummonedTotal = 0;

	private void SummonMinions()
	{
		// Besiegte oder entfernte Helfer austragen, dann nur bis zur Obergrenze auffüllen
		int count = Mathf.Min(MinionsPerSummon, MaxMinionsAlive - AliveMinionCount());
		count = Mathf.Min(count, SummonRoom);
		if (MinionTotal > 0) count = Mathf.Min(count, MinionTotal - MinionsSummonedTotal);
		if (count <= 0) return;

		for (int i = 0; i < count; i++)
		{
			var minion = MinionScene.Instantiate<Node2D>();

			// gleichmäßig im Kreis um den Boss verteilen, aber nur dort, wo der ganze Helfer frei steht
			// (nicht hinter der Wand, nicht in Hindernissen oder Nebenräumen)
			float angle = Mathf.Tau * i / MinionsPerSummon;
			Vector2 pos = GlobalPosition + Vector2.FromAngle(angle) * SummonRadius;
			pos = SpawnPlacement.FindFreeNear(GetTree(), pos, SpawnPlacement.BodyRadius(minion));

			GetParent().AddChild(minion);
			_minions.Add(minion);
			MinionsSummonedTotal++;
			minion.GlobalPosition = pos;
		}
	}

	// Zahl der lebenden eigenen Helfer
	protected int AliveMinionCount()
	{
		_minions.RemoveAll(m => !IsInstanceValid(m) || m.IsQueuedForDeletion() || !m.IsInGroup("enemies"));
		return _minions.Count;
	}

	public override void TakeDamage(int amount)
	{
		if (Health <= 0) return;

		// Erst melden, dann Schaden nehmen, damit UI und Ausgabe
		// den Treffer vor dem Tod mitbekommen
		int hp = Mathf.Max(Health - amount, 0);
		EmitSignal(SignalName.HealthChanged, hp, MaxHealth);
		GD.Print($"{BossName}: {hp}/{MaxHealth} HP");
		if (hp == 0)
			GD.Print($"{BossName} bestanden!");

		base.TakeDamage(amount);
	}
}
