using Godot;

// Prüfungs-Boss mit eigenen Angriffsmustern. Erbt von Boss (Leben, Beschwörung, HealthChanged,
// Group "bosses") und ergänzt schaltbare Angriffe. Jeder Angriff ist aus, solange sein Intervall 0 ist.
// So entstehen alle Bosse (Zwischenprüfung Programmieren, Klausuren, Professor) aus demselben Skript,
// nur die Werte in der jeweiligen Szene unterscheiden sich.
//
// Angriffe:
// - Gezielte Salve: AimedShots Geschosse im Fächer auf den Spieler
// - Ring: RingCount Geschosse gleichmäßig in alle Richtungen, jede Salve leicht gedreht
// - Bodenangriff: Warnmarkierungen unter dem Spieler, verstreut um ihn und in einer Linie vom Boss zu ihm
// - Sturmangriff: Boss bleibt stehen und blinkt (Warnung), dann stürmt er geradeaus
// - Phasen (optional): Phases + PhaseThresholds. Unter jeder Schwelle (Anteil der Leben) beginnt die nächste
//   Phase mit eigenen Angriffswerten (BossPhase). Beim Wechsel eine kurze Pause ohne Angriffe und ohne Schaden,
//   laufende Geschosse und Bodenangriffe verschwinden, am Ende kommen Helfer. Schaden endet an der Schwelle.
// - Nachschub (pro Phase): einzelne kleine Gegner über den Spawner, nur solange wenige leben. Die Prüfungsphase
//   selbst spawnt nichts mehr (WaveManager), der Nachschub kommt nur noch vom Endboss.
public partial class ExamBoss : Boss
{
	// Für Sound (Tim) und UI (Fabian): Nummer der Phase, die beginnt (1 beim Erscheinen)
	[Signal] public delegate void PhaseChangedEventHandler(int phase);
	// Wechselpause beginnt (true) bzw. endet (false)
	[Signal] public delegate void PhaseTransitionEventHandler(bool active);
	// Für Sound (Tim, optional): so viele kleine Gegner haben sich beim Phasenwechsel aufgelöst
	[Signal] public delegate void SmallEnemiesDissolvedEventHandler(int count);
	// Für UI (Fabian): Gegner der aktuellen Phase, die noch übrig sind (noch nicht erschienen + noch am Leben).
	// Der WaveManager gibt das in der Prüfungsphase auch als EnemiesRemainingChanged weiter.
	[Signal] public delegate void PhaseEnemiesRemainingChangedEventHandler(int remaining, int total);
	// Leben wurde beim Phasenwechsel aufgefüllt (BossPhase.EnterHealth), z. B. für Effekt und Sound
	[Signal] public delegate void HealthRefilledEventHandler(int maxHealth);

	[ExportGroup("Bewegung")]
	[Export] public float PreferredDistance = 0f; // 0 = direkt verfolgen, sonst Abstand halten und seitlich kreisen
	[Export] public float AttackRange = 900f;     // greift nur an, wenn der Spieler so nah ist (im Bild)

	[ExportGroup("Geschosse")]
	[Export] public PackedScene ProjectileScene;  // leer = enemy_projectile.tscn
	[Export] public float ProjectileSpeed = 300f;
	[Export] public int ProjectileDamage = 8;
	[Export] public Color ProjectileColor = new(1f, 0.85f, 0.2f);
	[Export] public double AimedInterval = 0;     // gezielte Salve, 0 = aus
	[Export] public int AimedShots = 3;
	[Export] public float AimedSpreadDegrees = 20f; // Winkel zwischen äußerem linken und rechten Geschoss
	[Export] public double RingInterval = 0;      // Ring, 0 = aus
	[Export] public int RingCount = 12;

	[ExportGroup("Bodenangriff")]
	[Export] public PackedScene GroundAttackScene; // leer = ground_attack.tscn
	[Export] public double GroundInterval = 0;    // 0 = aus
	[Export] public bool GroundAtPlayer = true;   // eine Markierung genau unter dem Spieler
	[Export] public int GroundScatterCount = 0;   // weitere zufällig um den Spieler
	[Export] public float GroundScatterRadius = 220f;
	[Export] public int GroundLineCount = 0;      // Markierungen in einer Linie vom Boss zum Spieler
	[Export] public double GroundLineStagger = 0.15; // jede weitere in der Linie schlägt so viel später ein
	[Export] public float GroundRadius = 80f;
	[Export] public double GroundWarningTime = 1.0;
	[Export] public int GroundDamage = 15;
	[Export] public Color GroundColor = new(1f, 0.25f, 0.15f);

	[ExportGroup("Sturmangriff")]
	[Export] public double DashInterval = 0;      // 0 = aus
	[Export] public double DashWindup = 0.8;      // so lange steht er still und blinkt vorher
	[Export] public float DashSpeed = 520f;
	[Export] public double DashDuration = 0.6;
	[Export] public Color DashWarningColor = new(1f, 1f, 1f);

	[ExportGroup("Phasen")]
	[Export] public Godot.Collections.Array<BossPhase> Phases = new();  // leer = keine Phasen (Werte direkt am Boss)
	[Export] public float[] PhaseThresholds = { 0.66f, 0.33f };          // Anteil der Leben, ab dem Phase 2, 3, … beginnt
	[Export] public double PhaseTransitionTime = 1.75;                  // Pause beim Wechsel: keine Angriffe, kein Schaden
	[Export] public PackedScene TransitionMinionScene;                  // Helfer am Ende der Pause (leer = keine),
	                                                                    // Anzahl pro Phase: BossPhase.EntryMinionCount

	[ExportGroup("Nachschub")]
	// Werte kommen aus der aktuellen Phase (BossPhase), ohne Phasen direkt hier. Kontingent 0 = kein Nachschub.
	[Export] public int ReinforcementQuota = 0;
	[Export] public int ReinforcementMaxAlive = 3;
	[Export] public double ReinforcementInterval = 3.0;
	[Export] public int ReinforcementCount = 1;
	[Export] public Godot.Collections.Array<EnemySpawnEntry> ReinforcementMix = new(); // leer = enemy.tscn

	public int PhaseEnemiesTotal => ReinforcementQuota;
	public int PhaseEnemiesSpawned { get; private set; }
	public int PhaseEnemiesRemaining => ReinforcementQuota - PhaseEnemiesSpawned + _phaseAlive.Count;
	private readonly System.Collections.Generic.HashSet<ulong> _phaseAlive = new();
	private int _phaseGeneration;
	private PackedScene _defaultReinforcement;

	public int CurrentPhase { get; private set; } = 1;
	public bool IsTransitioning { get; private set; }
	private double _transitionLeft;
	[Export] public double HealthRefillTime = 1.2;  // so lange läuft das Leben beim Auffüllen hoch (innerhalb der Pause)
	[Export] public Color HealthRefillGlow = new(1.6f, 1.35f, 0.5f); // Platzhalter: goldenes Aufleuchten
	private int _startMaxHealth;        // Schwellen rechnen immer mit dem Start-Leben
	private bool _refilling;
	private int _refillFrom;
	private double _refillTime, _refillEmitLeft;
	private Tween _transitionTween;

	private readonly DashAttack _dash = new();
	private double _aimedLeft, _ringLeft, _groundLeft, _dashLeft, _strafeLeft, _reinforcementLeft;
	private int _entryMinionCount;
	private float _ringRotation;
	private float _strafeSign = 1f;
	private Sprite2D _sprite;
	private Color _baseColor = Colors.White;
	private readonly RandomNumberGenerator _rng = new();

	// In der Wechselpause keine Helfer, keine Umwege, kein Kontaktschaden
	protected override bool CanSummon => !IsTransitioning;

	// Mit Phasen gilt MinionMaxAlive der Phase für alle kleinen Gegner zusammen (Helfer und übrige Gegner)
	protected override int SummonRoom => Phases.Count > 0 ? MaxMinionsAlive - SmallEnemyCount() : int.MaxValue;

	// Im Sturmangriff kein Umweg: der Boss stürmt geradeaus
	protected override bool UsesDetours => !_dash.IsActive && !IsTransitioning;

	protected override void OnPlayerContact(Node player)
	{
		if (!IsTransitioning) base.OnPlayerContact(player);
	}

	public override void _Ready()
	{
		base._Ready();
		_startMaxHealth = MaxHealth;
		_rng.Randomize();
		ProjectileScene ??= GD.Load<PackedScene>("res://scenes/enemies/enemy_projectile.tscn");
		GroundAttackScene ??= GD.Load<PackedScene>("res://scenes/enemies/ground_attack.tscn");
		_defaultReinforcement = GD.Load<PackedScene>("res://scenes/enemies/enemy.tscn");

		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (_sprite != null) _baseColor = _sprite.Modulate;

		if (Phases.Count > 0)
		{
			ApplyPhase(0);
			EmitSignal(SignalName.PhaseChanged, 1);
		}

		// Erster Angriff nicht sofort, sondern nach einem vollen Intervall (versetzt)
		_aimedLeft = AimedInterval;
		_ringLeft = RingInterval * 1.3;
		_groundLeft = GroundInterval * 0.8;
		_dashLeft = DashInterval;
		_reinforcementLeft = ReinforcementInterval;
		_strafeLeft = 4.0;
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta); // Bewegung (über GetMoveDirection), Kontaktschaden, Beschwörung
		if (Player == null || !IsInstanceValid(Player) || Health <= 0) return;

		if (IsTransitioning)
		{
			_transitionLeft -= delta;
			if (_refilling) UpdateRefill(delta);
			if (_transitionLeft <= 0) EndTransition();
			return; // in der Pause keine Angriffe
		}

		if (_dash.Update(delta, this, Player.GlobalPosition, DashDuration, _sprite, _baseColor, DashWarningColor))
			ResetDetourState(); // nach dem Sturm Umweg-Erkennung neu beginnen
		UpdateReinforcements(delta);

		_strafeLeft -= delta;
		if (_strafeLeft <= 0)
		{
			_strafeLeft = 4.0;
			_strafeSign = -_strafeSign; // Kreisrichtung wechseln
		}

		// Keine Angriffe außerhalb des Bildes und nicht während des Sturmangriffs
		if (_dash.IsActive) return;
		if (GlobalPosition.DistanceTo(Player.GlobalPosition) > AttackRange) return;

		if (Tick(ref _aimedLeft, AimedInterval, delta)) FireAimed();
		if (Tick(ref _ringLeft, RingInterval, delta)) FireRing();
		if (Tick(ref _groundLeft, GroundInterval, delta)) SpawnGroundAttacks();
		if (Tick(ref _dashLeft, DashInterval, delta)) StartDash();
	}

	// ---------- Nachschub ----------

	// Kleine Gegner = alles in "enemies" außer Bossen (Helfer mitgezählt)
	public int SmallEnemyCount()
	{
		int count = 0;
		foreach (Node node in GetTree().GetNodesInGroup("enemies"))
			if (!node.IsInGroup("bosses") && !node.IsQueuedForDeletion()) count++;
		return count;
	}

	// Läuft auch außerhalb der Angriffsreichweite, aber nicht in der Wechselpause
	// Kontingent der Phase: nach Verbrauch kommt nichts mehr
	private void UpdateReinforcements(double delta)
	{
		if (PhaseEnemiesSpawned >= ReinforcementQuota || ReinforcementInterval <= 0) return;
		_reinforcementLeft -= delta;
		if (_reinforcementLeft > 0) return;

		int count = Mathf.Min(ReinforcementCount, ReinforcementMaxAlive - SmallEnemyCount());
		count = Mathf.Min(count, ReinforcementQuota - PhaseEnemiesSpawned);
		if (count <= 0 || GetTree().GetFirstNodeInGroup("enemy_spawner") is not EnemySpawner spawner)
		{
			_reinforcementLeft = Mathf.Min(ReinforcementInterval, 0.5); // voll: bald nochmal versuchen
			return;
		}
		_reinforcementLeft = ReinforcementInterval;

		for (int i = 0; i < count; i++)
		{
			Node2D enemy = spawner.SpawnScene(PickReinforcement());
			if (enemy == null) continue;
			PhaseEnemiesSpawned++;
			ulong id = enemy.GetInstanceId();
			int generation = _phaseGeneration;
			_phaseAlive.Add(id);
			// Verlässt die Szene (besiegt, entkommen oder aufgelöst) = nicht mehr übrig
			enemy.TreeExiting += () =>
			{
				if (!IsInstanceValid(this)) return; // Boss schon weg
				if (generation == _phaseGeneration && _phaseAlive.Remove(id)) EmitPhaseRemaining();
			};
		}
		EmitPhaseRemaining();
	}

	// Typ zufällig nach Gewicht
	private PackedScene PickReinforcement()
	{
		int total = 0;
		foreach (EnemySpawnEntry e in ReinforcementMix)
			if (e?.Scene != null && e.Weight > 0) total += e.Weight;
		if (total == 0) return _defaultReinforcement;
		int roll = _rng.RandiRange(1, total);
		foreach (EnemySpawnEntry e in ReinforcementMix)
		{
			if (e?.Scene == null || e.Weight <= 0) continue;
			roll -= e.Weight;
			if (roll <= 0) return e.Scene;
		}
		return _defaultReinforcement;
	}

	private void EmitPhaseRemaining()
	{
		if (!IsInsideTree() || Health <= 0) return;
		EmitSignal(SignalName.PhaseEnemiesRemainingChanged, PhaseEnemiesRemaining, PhaseEnemiesTotal);
	}

	// Alle kleinen Gegner lösen sich auf (ohne XP, ohne Died)
	private void DissolveSmallEnemies()
	{
		int count = 0;
		foreach (Node node in GetTree().GetNodesInGroup("enemies"))
		{
			if (node.IsInGroup("bosses") || node is not Enemy enemy || enemy.IsDissolving) continue;
			enemy.Dissolve();
			count++;
		}
		GD.Print($"{BossName}: {count} kleine Gegner lösen sich auf.");
		EmitSignal(SignalName.SmallEnemiesDissolved, count);
	}

	// Zählt einen Angriffs-Timer herunter. true = Angriff jetzt auslösen.
	private bool Tick(ref double left, double interval, double delta)
	{
		if (interval <= 0) return false;
		left -= delta;
		if (left > 0) return false;
		left = interval;
		return true;
	}

	// ---------- Bewegung ----------

	protected override Vector2 GetMoveDirection()
	{
		if (IsTransitioning) return Vector2.Zero;
		if (_dash.IsWindup) return Vector2.Zero;
		if (_dash.IsDashing) return _dash.Direction;

		Vector2 toPlayer = GlobalPosition.DirectionTo(Player.GlobalPosition);
		if (PreferredDistance <= 0) return toPlayer;

		// Abstand halten: zu weit weg = näher, zu nah = zurück, sonst seitlich um den Spieler kreisen
		float distance = GlobalPosition.DistanceTo(Player.GlobalPosition);
		if (distance > PreferredDistance + 60f) return toPlayer;
		if (distance < PreferredDistance - 60f) return -toPlayer;
		return toPlayer.Orthogonal() * _strafeSign;
	}

	protected override float GetMoveSpeed()
	{
		return _dash.IsDashing ? DashSpeed : Speed;
	}

	// ---------- Sturmangriff ----------

	private void StartDash()
	{
		_dash.StartWindup(DashWindup);
		EmitSignal(Enemy.SignalName.DashStarted, this);
	}

	// ---------- Geschosse ----------

	private void FireAimed()
	{
		float baseAngle = GlobalPosition.DirectionTo(Player.GlobalPosition).Angle();
		float spread = Mathf.DegToRad(AimedSpreadDegrees);
		for (int i = 0; i < AimedShots; i++)
		{
			float offset = AimedShots == 1 ? 0f : -spread / 2f + spread * i / (AimedShots - 1);
			SpawnProjectile(Vector2.FromAngle(baseAngle + offset));
		}
		EmitSignal(Enemy.SignalName.Shot, this);
	}

	private void FireRing()
	{
		for (int i = 0; i < RingCount; i++)
			SpawnProjectile(Vector2.FromAngle(_ringRotation + Mathf.Tau * i / RingCount));

		// nächste Salve um eine halbe Lücke gedreht, damit man nicht an derselben Stelle stehen bleiben kann
		_ringRotation += Mathf.Pi / RingCount;
		EmitSignal(Enemy.SignalName.Shot, this);
	}

	private void SpawnProjectile(Vector2 direction)
	{
		EnemyProjectile.Fire(this, ProjectileScene, GlobalPosition, direction, ProjectileSpeed, ProjectileDamage, ProjectileColor);
	}

	// ---------- Bodenangriffe ----------

	private void SpawnGroundAttacks()
	{
		Vector2 target = Player.GlobalPosition;

		if (GroundAtPlayer)
			SpawnGroundAttack(target, GroundWarningTime);

		int scatter = GroundScatterCount;
		for (int i = 0; i < scatter; i++)
		{
			Vector2 offset = Vector2.FromAngle(_rng.RandfRange(0f, Mathf.Tau))
						   * _rng.RandfRange(GroundRadius, GroundScatterRadius);
			SpawnGroundAttack(target + offset, GroundWarningTime);
		}

		// Linie vom Boss zum Spieler, schlägt nacheinander ein (wie eine Welle aus dem Boden)
		for (int i = 1; i <= GroundLineCount; i++)
		{
			Vector2 pos = GlobalPosition.Lerp(target, (float)i / (GroundLineCount + 1));
			SpawnGroundAttack(pos, GroundWarningTime + i * GroundLineStagger);
		}
	}

	private void SpawnGroundAttack(Vector2 position, double warningTime)
	{
		if (GroundAttackScene?.Instantiate() is not GroundAttack attack) return;
		attack.Radius = GroundRadius;
		attack.WarningTime = warningTime;
		attack.Damage = GroundDamage;
		attack.Color = GroundColor;
		GetParent().AddChild(attack);

		var arena = GetTree().GetFirstNodeInGroup("arena") as ArenaFloor;
		attack.GlobalPosition = arena == null ? position : arena.ClampInside(position, GroundRadius * 0.5f);
	}

	// ---------- Phasen ----------

	public override void TakeDamage(int amount)
	{
		if (IsTransitioning || Health <= 0) return; // in der Wechselpause kein Schaden

		// Schaden endet an der nächsten Schwelle: ein großer Treffer überspringt keine Phase
		int threshold = NextThresholdHealth();
		if (threshold > 0 && Health - amount < threshold)
			amount = Health - threshold;
		if (amount <= 0) return;

		base.TakeDamage(amount);

		if (threshold > 0 && Health > 0 && Health <= threshold)
			StartTransition();
	}

	// Lebenswert, bei dem die nächste Phase beginnt (0 = keine weitere Phase)
	private int NextThresholdHealth()
	{
		int index = CurrentPhase - 1; // Schwelle für Phase CurrentPhase + 1
		if (Phases.Count <= CurrentPhase || index >= PhaseThresholds.Length) return 0;
		return Mathf.RoundToInt(_startMaxHealth * PhaseThresholds[index]);
	}

	private void StartTransition()
	{
		IsTransitioning = true;
		_transitionLeft = PhaseTransitionTime;
		CurrentPhase++;
		_dash.Stop();

		// fair bleiben: laufende Geschosse und Bodenangriffe verschwinden
		foreach (Node attack in GetTree().GetNodesInGroup("enemy_attacks"))
			attack.QueueFree();

		// z. B. Phase 3: Boss und Spieler allein, kleine Gegner lösen sich auf
		BossPhase entering = Phases[CurrentPhase - 1];
		if (entering != null && entering.DissolveSmallEnemiesOnEnter)
			DissolveSmallEnemies();
		if (entering != null && entering.EnterHealth > 0)
			StartRefill(entering.EnterHealth);

		// sichtbarer Wechsel: weiß blinken, kurz größer werden, neue Farbe
		if (_sprite != null)
		{
			Vector2 scale = _sprite.Scale;
			Color next = Phases[CurrentPhase - 1].Tint;
			_transitionTween?.Kill();
			_transitionTween = CreateTween();
			_transitionTween.Parallel().TweenProperty(_sprite, "scale", scale * 1.2f, PhaseTransitionTime * 0.4);
			for (int i = 0; i < 4; i++)
			{
				_transitionTween.Chain().TweenProperty(_sprite, "modulate", Colors.White * 1.6f, PhaseTransitionTime * 0.075);
				_transitionTween.Chain().TweenProperty(_sprite, "modulate", next, PhaseTransitionTime * 0.075);
			}
			_transitionTween.Chain().TweenProperty(_sprite, "scale", scale, PhaseTransitionTime * 0.3);
		}

		GD.Print($"{BossName}: Phase {CurrentPhase}!");
		EmitSignal(SignalName.PhaseChanged, CurrentPhase);
		EmitSignal(SignalName.PhaseTransition, true);
	}

	// Leben auf das Maximum der neuen Phase auffüllen: neues Maximum sofort melden, dann sichtbar hochlaufen
	private void StartRefill(int maxHealth)
	{
		MaxHealth = maxHealth;
		_refillFrom = Mathf.Min(Health, maxHealth);
		Health = _refillFrom;
		_refilling = true;
		_refillTime = 0;
		_refillEmitLeft = 0.05;
		EmitSignal(Boss.SignalName.HealthChanged, Health, MaxHealth);
		if (_sprite != null)
		{
			Tween glow = CreateTween();
			_sprite.SelfModulate = HealthRefillGlow;
			glow.TweenProperty(_sprite, "self_modulate", Colors.White, HealthRefillTime);
		}
	}

	private void UpdateRefill(double delta)
	{
		_refillTime += delta;
		double t = HealthRefillTime <= 0 ? 1.0 : Mathf.Min(_refillTime / HealthRefillTime, 1.0);
		Health = Mathf.RoundToInt(Mathf.Lerp(_refillFrom, MaxHealth, (float)t));
		_refillEmitLeft -= delta;
		if (t < 1.0)
		{
			if (_refillEmitLeft <= 0) { _refillEmitLeft = 0.05; EmitSignal(Boss.SignalName.HealthChanged, Health, MaxHealth); }
			return;
		}
		FinishRefill();
	}

	private void FinishRefill()
	{
		_refilling = false;
		Health = MaxHealth;
		EmitSignal(Boss.SignalName.HealthChanged, Health, MaxHealth);
		EmitSignal(SignalName.HealthRefilled, MaxHealth);
		GD.Print($"{BossName}: Leben aufgefüllt auf {MaxHealth} HP");
	}

	private void EndTransition()
	{
		if (_refilling) FinishRefill(); // falls die Pause kürzer als das Auffüllen ist
		ApplyPhase(CurrentPhase - 1);
		IsTransitioning = false;
		SummonNow(TransitionMinionScene, _entryMinionCount);
		EmitSignal(SignalName.PhaseTransition, false);
	}

	// Übernimmt die Werte einer Phase; die Angriffslogik bleibt dieselbe
	private void ApplyPhase(int index)
	{
		if (index < 0 || index >= Phases.Count || Phases[index] == null) return;
		BossPhase p = Phases[index];
		Speed = p.Speed;
		PreferredDistance = p.PreferredDistance;
		ProjectileSpeed = p.ProjectileSpeed;
		ProjectileDamage = p.ProjectileDamage;
		ProjectileColor = p.ProjectileColor;
		AimedInterval = p.AimedInterval;
		AimedShots = p.AimedShots;
		AimedSpreadDegrees = p.AimedSpreadDegrees;
		RingInterval = p.RingInterval;
		RingCount = p.RingCount;
		GroundInterval = p.GroundInterval;
		GroundAtPlayer = p.GroundAtPlayer;
		GroundScatterCount = p.GroundScatterCount;
		GroundScatterRadius = p.GroundScatterRadius;
		GroundLineCount = p.GroundLineCount;
		GroundLineStagger = p.GroundLineStagger;
		GroundRadius = p.GroundRadius;
		GroundWarningTime = p.GroundWarningTime;
		GroundDamage = p.GroundDamage;
		GroundColor = p.GroundColor;
		DashInterval = p.DashInterval;
		DashWindup = p.DashWindup;
		DashSpeed = p.DashSpeed;
		DashDuration = p.DashDuration;
		MinionScene = p.MinionScene;
		SummonInterval = p.SummonInterval;
		MinionsPerSummon = p.MinionsPerSummon;
		MaxMinionsAlive = p.MinionMaxAlive;
		_entryMinionCount = p.EntryMinionCount;
		MinionTotal = p.MinionTotal;
		ResetMinionTotal();
		ReinforcementQuota = p.ReinforcementQuota;
		ReinforcementMaxAlive = p.ReinforcementMaxAlive;
		ReinforcementInterval = p.ReinforcementInterval;
		ReinforcementCount = p.ReinforcementCount;
		ReinforcementMix = p.ReinforcementMix;
		// neues Kontingent: Gegner der vorigen Phase zählen nicht mehr mit
		_phaseGeneration++;
		_phaseAlive.Clear();
		PhaseEnemiesSpawned = 0;

		_baseColor = p.Tint;
		if (_sprite != null) _sprite.Modulate = _baseColor;

		// Angriffe der neuen Phase nach einem vollen Intervall (versetzt), Helfer-Takt neu
		_aimedLeft = AimedInterval;
		_ringLeft = RingInterval * 1.3;
		_groundLeft = GroundInterval * 0.8;
		_dashLeft = DashInterval;
		_reinforcementLeft = p.ReinforcementFirstDelay >= 0 ? p.ReinforcementFirstDelay : ReinforcementInterval;
		ResetSummonTimer();
		EmitPhaseRemaining();
	}
}
