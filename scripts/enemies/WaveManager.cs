using Godot;
using System.Collections.Generic;

// Steuert den Ablauf des Semesters. Jede Woche hat eine feste Zahl an Gegnern (EnemyCount in Balance).
// Die Woche ist geschafft, wenn alle besiegt (oder entkommen) sind, in Bosswochen zusätzlich der Boss.
// Danach kurze Pause (vor Bosswochen mit Boss-Warnung), dann die nächste Woche.
// Damit keine Woche hängen bleibt: Nachzügler werden zum Spieler geholt, und eine Notbremse beendet
// die Woche spätestens nach MaxWeekDuration Sekunden.
// Mit jeder Woche spawnen mehr Gegner, sie werden zäher, neue Gegnertypen kommen dazu
// (alle Werte als Daten in Balance, siehe SemesterBalance / data/Enemies/semester_balance.tres),
// in bestimmten Wochen erscheinen Zwischenprüfungen, und der Ort (Arena) wechselt nach Plan.
// Nach der letzten Woche beginnt die Prüfungsphase mit dem Endboss (ExamBosses, heute nur "Der Professor"
// mit drei Phasen). Ist der letzte Boss der Liste besiegt, ist das Semester geschafft.
// Endlos-Modus (RunMode bzw. TestMode): Runde 1 ist dieses Semester. Statt des Semesterendes folgen Semesterferien
// und die nächste Runde (10 Wochen + Prüfungsphase). Ablauf und Werte ab Woche 15 kommen aus EndlessPlan
// (data/Enemies/endless_balance.tres); der WaveManager fragt ihn nur: Werte/Ort/Boss einer Woche, Ende der Runde
// (Prüfungsphase statt nächster Woche) und was nach dem letzten Prüfungs-Boss kommt.
public partial class WaveManager : Node
{
	// Signale, z. B. für die UI (Fabian)
	[Signal] public delegate void WeekChangedEventHandler(int week);
	[Signal] public delegate void LocationChangedEventHandler(int index, string locationName);
	[Signal] public delegate void BossSpawnedEventHandler(Boss boss);
	[Signal] public delegate void BossWarningEventHandler(string bossName, double secondsUntilSpawn);
	[Signal] public delegate void ExamPhaseStartedEventHandler();
	[Signal] public delegate void SemesterFinishedEventHandler();
	[Signal] public delegate void EnemiesRemainingChangedEventHandler(int remaining, int total); // Fortschritt der Woche (UI)
	[Signal] public delegate void WeekClearedEventHandler(int week);                             // alle Gegner der Woche erledigt
	[Signal] public delegate void StragglersRelocatedEventHandler(int count);                    // Nachzügler zum Spieler geholt
	[Signal] public delegate void BossSpawnMarkedEventHandler(string bossName, Vector2 position, double seconds); // Marker, wo der Boss erscheint
	// Nur im Endlos-Modus (HUD, Endbildschirm, Jingles)
	[Signal] public delegate void EndlessRoundStartedEventHandler(int round);  // Runde beginnt (beim Start und nach den Semesterferien)
	[Signal] public delegate void EndlessRoundClearedEventHandler(int round);  // Professor der Runde besiegt, Semesterferien beginnen

	[Export] public EnemySpawner Spawner;

	// Schwierigkeitskurve: Spawn-Intervall, Gruppengröße, Obergrenze, Leben und Gegnermix pro Woche
	[Export] public SemesterBalance Balance;
	private const string DefaultBalancePath = "res://data/Enemies/semester_balance.tres";

	// Endlos-Modus: Kurve ab Woche 15, Runden, Semesterferien (wird nur im Endlos-Modus geladen)
	[Export] public EndlessBalance EndlessCurve;
	private const string DefaultEndlessCurvePath = "res://data/Enemies/endless_balance.tres";

	// Zwischenprüfungen: gleicher Index = gleiche Prüfung, erscheint zu Beginn der Woche
	[Export] public PackedScene[] MidtermBosses = new PackedScene[0];
	[Export] public int[] MidtermWeeks = { 5, 10 };

	// Prüfungsphase nach der letzten Woche: Bosse nacheinander, der letzte ist der Endboss
	[Export] public PackedScene[] ExamBosses = new PackedScene[0];
	[Export] public double ExamBossDelay = 5.0;          // Pause (mit Warnung) vor jedem Klausur-Boss
	[Export] public double BossWarningTime = 5.0;        // so viele Sekunden vor einer Zwischenprüfung warnen
	[Export] public float BossMinPlayerDistance = 350f;  // Boss erscheint nie näher am Spieler

	// Wochenablauf
	[Export] public double WeekBreak = 3.0;              // Pause nach einer geschafften Woche (vor Bosswochen mind. BossWarningTime)
	[Export] public double MaxWeekDuration = 240.0;      // Notbremse: Woche gilt spätestens dann als geschafft (0 = aus)
	[Export] public int StragglerCount = 5;              // Nachzügler holen, wenn höchstens so viele übrig sind ...
	[Export] public double StragglerTime = 15.0;         // ... und so lange keiner erledigt wurde
	[Export] public float StragglerMinDistance = 600f;   // nur Gegner, die weiter weg sind, werden geholt

	// Test-Option: in dieser Woche starten (und damit am passenden Ort). 1 = normales Spiel.
	// Größer als TotalWeeks = direkt in die Prüfungsphase.
	[Export] public int TestStartWeek = 1;
	// Test-Option: Gegnerzahl pro Woche mit diesem Faktor (1 = normales Spiel, 0 = Wochen sofort geschafft)
	[Export] public float TestEnemyCountFactor = 1f;
	// Test-Option: Spielmodus erzwingen. Auto = RunMode.Current (vom Menü gesetzt), sonst Semester bzw. Endlos.
	public enum ModeOverride { Auto, Semester, Endless }
	[Export] public ModeOverride TestMode = ModeOverride.Auto;

	[Export] public int TotalWeeks = 14;

	// Orte im Semester: gleicher Index = gleicher Ort
	[Export] public string[] LocationNames = { "Gänge", "Outdoor-Campus", "Bibliothek", "Mensa", "Hörsaal" };
	[Export] public int[] LocationStartWeeks = { 1, 3, 6, 9, 12 };
	[Export] public string[] LocationArenaPaths =
	{
		"res://scenes/level/arena_gaenge.tscn",
		"res://scenes/level/arena_campus.tscn",
		"res://scenes/level/arena_bibliothek.tscn",
		"res://scenes/level/arena_mensa.tscn",
		"res://scenes/level/arena_hoersaal.tscn",
	};

	public int CurrentWeek { get; private set; }
	public int CurrentLocation { get; private set; } = -1;
	public bool InExamPhase { get; private set; }

	public int WeekTotal { get; private set; }       // Gegner dieser Woche
	public int WeekResolved { get; private set; }    // davon erledigt (besiegt oder entkommen)
	public int WeekRemaining => Mathf.Max(0, WeekTotal - WeekResolved);
	public bool InWeekBreak { get; private set; }

	// Endlos-Modus (RunMode oder TestMode): nach dem Professor geht es mit der nächsten Runde weiter
	public bool IsEndless { get; private set; }
	public EndlessPlan Endless { get; private set; }            // null im Semester
	public int CurrentRound { get; private set; } = 1;          // Runde 1 = Semester
	public int WeekInRound => Endless?.WeekInRound(CurrentWeek) ?? CurrentWeek;
	public bool InSemesterBreak { get; private set; }           // Pause zwischen zwei Runden
	// Notbremse der laufenden Woche: im Endlos-Modus ab Woche 15 eigener Wert (mehr Gegner), 0 bleibt "aus"
	public double WeekDurationLimit =>
		MaxWeekDuration > 0 && IsEndlessWeek(CurrentWeek) ? Endless.Balance.MaxWeekDuration : MaxWeekDuration;
	private int RoundEndWeek => Endless?.LastWeekOfRound(CurrentRound) ?? TotalWeeks; // danach Prüfungsphase
	private bool _roundAnnounced;

	private double _timeLeft;
	private bool _finished;
	private readonly Dictionary<ulong, Node2D> _weekEnemies = new(); // noch nicht erledigte Gegner der Woche
	private Boss _weekBoss;                                          // Zwischenprüfung dieser Woche
	private double _weekTime;
	private double _sinceProgress;
	private bool _emergencyStopped;
	private Vector2? _plannedBossPosition;     // vorab festgelegte (und markierte) Stelle für den nächsten Boss
	private int _examIndex = -1;   // aktueller Klausur-Boss
	private bool _waitingForExam;  // Pause vor dem nächsten Klausur-Boss läuft

	public override void _Ready()
	{
		IsEndless = TestMode switch
		{
			ModeOverride.Semester => false,
			ModeOverride.Endless => true,
			_ => RunMode.Current == GameMode.Endless,
		};
		GD.Print($"WaveManager: Modus {(IsEndless ? "Endlos" : "Semester")}");

		if (Spawner == null)
		{
			GD.PushWarning("WaveManager: Kein Spawner im Inspektor zugewiesen!");
			_finished = true;
			return;
		}
		if (Balance == null)
		{
			Balance = GD.Load<SemesterBalance>(DefaultBalancePath);
			GD.PushWarning($"WaveManager: Keine Balance im Inspektor zugewiesen, nutze {DefaultBalancePath}.");
		}
		if (Balance == null)
		{
			GD.PushWarning("WaveManager: Keine Schwierigkeitskurve gefunden, es spawnen keine Gegner!");
		}
		else
		{
			foreach (string problem in Balance.Validate(TotalWeeks))
				GD.PushWarning($"WaveManager: Schwierigkeitskurve unvollständig: {problem}");
		}

		if (IsEndless)
		{
			EndlessCurve ??= GD.Load<EndlessBalance>(DefaultEndlessCurvePath);
			if (EndlessCurve == null)
			{
				GD.PushWarning("WaveManager: Keine Endlos-Daten gefunden, es läuft das normale Semester.");
				IsEndless = false;
			}
			else
			{
				foreach (string problem in EndlessCurve.Validate())
					GD.PushWarning($"WaveManager: Endlos-Daten: {problem}");
				Endless = new EndlessPlan(EndlessCurve, TotalWeeks);
			}
		}

		Spawner.EnemySpawned += OnEnemySpawned;
		Spawner.OffspringSpawned += OnOffspringSpawned;

		// Woche 1 startet im ersten Frame, wenn alle Nodes bereit sind
		CurrentWeek = 0;
		_timeLeft = 0;
	}

	public override void _Process(double delta)
	{
		if (_finished) return;

		if (InSemesterBreak)
		{
			_timeLeft -= delta;
			if (_timeLeft > 0) return;
			InSemesterBreak = false;
			StartWeek(Endless.FirstWeekOfRound(CurrentRound + 1));
			return;
		}

		if (InExamPhase)
		{
			ProcessExamPhase(delta);
			return;
		}

		if (CurrentWeek == 0)
		{
			// Endlos-Modus: jede Woche ist ein gültiger Start (z. B. 25 = erste Woche von Runde 3)
			StartWeek(Endless != null ? Mathf.Max(1, TestStartWeek) : Mathf.Clamp(TestStartWeek, 1, TotalWeeks));
			if (TestStartWeek > 1)
				GD.Print($"[Test] Start in Woche {CurrentWeek} (TestStartWeek = {TestStartWeek})");
			if (Endless == null && TestStartWeek > TotalWeeks)
				StartExamPhase();
			return;
		}

		if (InWeekBreak)
		{
			_timeLeft -= delta;
			if (_timeLeft > 0) return;
			InWeekBreak = false;
			if (CurrentWeek < RoundEndWeek)
				StartWeek(CurrentWeek + 1);
			else
				StartExamPhase();
			return;
		}

		ProcessWeek(delta);
	}

	private void StartWeek(int week)
	{
		CurrentWeek = week;
		int round = Endless?.RoundOfWeek(week) ?? 1;
		bool newRound = Endless != null && (round != CurrentRound || !_roundAnnounced);
		CurrentRound = round;

		// Erst den Ort prüfen, damit Gegner und Bosse schon in der neuen Arena entstehen
		int location = LocationOf(week);
		if (location != CurrentLocation)
			ChangeLocation(location);

		WeekBalance values = BalanceOf(week);
		ApplyBalance(values, EnemyListOf(week));
		WeekTotal = Mathf.Max(0, Mathf.RoundToInt((values?.EnemyCount ?? 0) * TestEnemyCountFactor));
		WeekResolved = 0;
		_weekEnemies.Clear();
		_weekBoss = null;
		_weekTime = 0;
		_sinceProgress = 0;
		_emergencyStopped = false;
		Spawner.StartQuota(WeekTotal);

		GD.Print($"Woche {week} beginnt ({WeekTotal} Gegner, Spawn alle {Spawner.SpawnInterval:0.00} s, je {Spawner.EnemiesPerSpawn}, " +
				 $"max. {Spawner.MaxEnemies} gleichzeitig, Gegner-Leben ×{Spawner.HealthMultiplier:0.00})");
		if (newRound)
		{
			_roundAnnounced = true;
			GD.Print($"Runde {round} beginnt (Woche {week})");
			EmitSignal(SignalName.EndlessRoundStarted, round);
		}
		EmitSignal(SignalName.WeekChanged, week);
		EmitSignal(SignalName.EnemiesRemainingChanged, WeekRemaining, WeekTotal);

		PackedScene midterm = MidtermForWeek(week);
		if (midterm != null)
			_weekBoss = SpawnBoss(midterm);
	}

	// ---------- Wochenablauf: zählen, Nachzügler, Notbremse ----------

	private void OnEnemySpawned(Node2D enemy)
	{
		if (InExamPhase || InWeekBreak || CurrentWeek == 0) return;
		ulong id = enemy.GetInstanceId();
		_weekEnemies[id] = enemy;
		// Verlässt die Szene = erledigt: besiegt (Died, dann QueueFree) oder entkommen (Trittbrettfahrer)
		enemy.TreeExiting += () => OnWeekEnemyGone(id);
	}

	// Teilung (Hausaufgabenstapel): Gehört der sterbende Gegner zur laufenden Woche, zählen die neuen mit.
	// Die Gesamtzahl der Woche wächst, das Spawn-Kontingent bleibt gleich. Kommt synchron im Die() des
	// Elternteils, also bevor er die Szene verlässt: Die Woche kann dazwischen nicht enden.
	// Boss-Helfer und Nachschub der Prüfungsphase gehören nicht zur Woche, ihre Teilung zählt hier nicht.
	private void OnOffspringSpawned(Node2D child, Node2D parent)
	{
		if (InExamPhase || InWeekBreak || CurrentWeek == 0 || parent == null) return;
		if (!_weekEnemies.ContainsKey(parent.GetInstanceId())) return;
		WeekTotal++;
		ulong id = child.GetInstanceId();
		_weekEnemies[id] = child;
		child.TreeExiting += () => OnWeekEnemyGone(id);
		EmitSignal(SignalName.EnemiesRemainingChanged, WeekRemaining, WeekTotal);
	}

	private void OnWeekEnemyGone(ulong id)
	{
		if (!_weekEnemies.Remove(id)) return; // gehört nicht (mehr) zur laufenden Woche
		WeekResolved++;
		_sinceProgress = 0;
		EmitSignal(SignalName.EnemiesRemainingChanged, WeekRemaining, WeekTotal);
	}

	private void ProcessWeek(double delta)
	{
		_weekTime += delta;
		_sinceProgress += delta;

		bool bossAlive = _weekBoss != null && IsInstanceValid(_weekBoss) && _weekBoss.Health > 0;

		// Geschafft: alle Gegner der Woche gespawnt und erledigt, und kein Boss mehr übrig
		if (Spawner.QuotaReached && WeekRemaining == 0 && !bossAlive)
		{
			ClearWeek();
			return;
		}

		// Notbremse: Gegner der Woche gelten als erledigt, übrige bleiben als normale Gegner.
		// Ein Boss wird davon nicht beendet, eine Bosswoche endet immer mit seinem Sieg.
		double limit = WeekDurationLimit;
		if (!_emergencyStopped && limit > 0 && _weekTime >= limit)
		{
			_emergencyStopped = true;
			GD.PushWarning($"WaveManager: Woche {CurrentWeek} per Notbremse nach {limit:0} s beendet " +
						   $"({WeekRemaining} Gegner nicht erledigt).");
			Spawner.StopQuota();      // nichts mehr nachspawnen
			WeekResolved = WeekTotal; // Gesamtzahl bleibt für die Anzeige stehen
			_weekEnemies.Clear();
			EmitSignal(SignalName.EnemiesRemainingChanged, 0, WeekTotal);
			return;
		}

		// Nachzügler: wenige übrig und lange kein Fortschritt -> weit entfernte zum Spieler holen
		int remaining = WeekRemaining + (bossAlive ? 1 : 0);
		if (Spawner.QuotaReached && remaining > 0 && remaining <= StragglerCount && _sinceProgress >= StragglerTime)
		{
			_sinceProgress = 0;
			RelocateStragglers(bossAlive);
		}
	}

	private void RelocateStragglers(bool includeBoss)
	{
		if (GetTree().GetFirstNodeInGroup("player") is not Node2D player) return;

		var candidates = new List<Node2D>(_weekEnemies.Values);
		if (includeBoss) candidates.Add(_weekBoss);

		int moved = 0;
		foreach (Node2D enemy in candidates)
		{
			if (!IsInstanceValid(enemy) || !enemy.IsInsideTree() || enemy.GlobalPosition.DistanceTo(player.GlobalPosition) <= StragglerMinDistance)
				continue;
			if (enemy is Enemy e) e.Waypoint = null;
			enemy.GlobalPosition = Spawner.FindPositionNearPlayer(enemy);
			moved++;
		}
		if (moved == 0) return;
		GD.Print($"Nachzügler geholt: {moved} Gegner in Woche {CurrentWeek}");
		EmitSignal(SignalName.StragglersRelocated, moved);
	}

	private void ClearWeek()
	{
		InWeekBreak = true;
		GD.Print($"Woche {CurrentWeek} geschafft!");
		EmitSignal(SignalName.WeekCleared, CurrentWeek);

		_timeLeft = WeekBreak;
		int next = CurrentWeek + 1;
		PackedScene midterm = next <= RoundEndWeek ? MidtermForWeek(next) : null;
		if (midterm != null)
		{
			// Vor einer Bosswoche: Pause mindestens so lang wie die Warnung
			_timeLeft = Mathf.Max(WeekBreak, BossWarningTime);
			WarnBoss(midterm, _timeLeft);
			float radius = RadiusOf(midterm);
			MarkBoss(midterm, Spawner.FindSpawnPositionForRadius(radius), _timeLeft);
		}
	}

	private PackedScene MidtermForWeek(int week)
	{
		if (IsEndlessWeek(week))
		{
			int index = Endless.MidtermIndexForWeek(week);
			return index >= 0 && index < MidtermBosses.Length ? MidtermBosses[index] : null;
		}
		for (int i = 0; i < MidtermWeeks.Length && i < MidtermBosses.Length; i++)
		{
			if (MidtermWeeks[i] == week)
				return MidtermBosses[i];
		}
		return null;
	}

	// ---------- Prüfungsphase ----------

	private void StartExamPhase()
	{
		InExamPhase = true;
		Spawner.StartQuota(0); // kein Dauer-Spawn: Nachschub kommt nur noch vom Endboss (pro Phase, BossPhase)
		// eigene Werte für die Bosskämpfe (etwas mehr Luft), Gegnermix wie in der letzten Woche.
		// Endlos ab Runde 2: Leben/Schaden der kleinen Gegner wie in der letzten Woche der Runde
		if (IsEndlessWeek(CurrentWeek))
			ApplyBalance(Endless.ExamValues(Balance?.ExamPhase, CurrentWeek), EnemyListOf(CurrentWeek));
		else
			ApplyBalance(Balance?.ExamPhase ?? Balance?.ForWeek(TotalWeeks), Balance?.BuildEnemyList(TotalWeeks + 1));
		GD.Print("Prüfungsphase beginnt!");
		EmitSignal(SignalName.ExamPhaseStarted);
		QueueNextExam();
	}

	private void QueueNextExam()
	{
		_examIndex++;
		if (_examIndex >= ExamBosses.Length)
		{
			if (Endless != null)
				FinishRound();    // Endlos: Semesterferien, dann die nächste Runde
			else
				FinishSemester(); // alle Klausuren bestanden (oder keine eingetragen)
			return;
		}

		_waitingForExam = true;
		_timeLeft = ExamBossDelay;
		WarnBoss(ExamBosses[_examIndex], ExamBossDelay);
		// Marker an der Stelle, an der der Boss erscheinen wird (normale Spawn-Stelle, frei, mit Abstand zum Spieler)
		float radius = RadiusOf(ExamBosses[_examIndex]);
		MarkBoss(ExamBosses[_examIndex], Spawner.FindSpawnPositionForRadius(radius), ExamBossDelay);
	}

	private void ProcessExamPhase(double delta)
	{
		if (!_waitingForExam) return; // ein Klausur-Boss lebt, warten auf sein Died

		_timeLeft -= delta;
		if (_timeLeft > 0) return;

		_waitingForExam = false;
		Boss boss = SpawnBoss(ExamBosses[_examIndex]);
		if (boss == null)
			QueueNextExam(); // Szene fehlt: überspringen statt hängen zu bleiben
		else
		{
			boss.Died += _ => QueueNextExam();
			// Restzahl der Phase für die vorhandene Anzeige (Fabian) wie eine Woche weitergeben
			if (boss is ExamBoss exam)
			{
				exam.PhaseEnemiesRemainingChanged += (remaining, total) =>
					EmitSignal(SignalName.EnemiesRemainingChanged, remaining, total);
				EmitSignal(SignalName.EnemiesRemainingChanged, exam.PhaseEnemiesRemaining, exam.PhaseEnemiesTotal);
			}
		}
	}

	// Letzter Ort, dessen Startwoche erreicht ist
	private int LocationForWeek(int week)
	{
		int result = 0;
		for (int i = 0; i < LocationStartWeeks.Length; i++)
		{
			if (week >= LocationStartWeeks[i])
				result = i;
		}
		return result;
	}

	// Ersetzt die aktuelle Arena durch die des neuen Ortes
	private void ChangeLocation(int index)
	{
		if (index < 0 || index >= LocationArenaPaths.Length) return;

		var scene = GD.Load<PackedScene>(LocationArenaPaths[index]);
		if (scene == null)
		{
			GD.PushWarning($"WaveManager: Arena nicht gefunden: {LocationArenaPaths[index]}");
			return;
		}

		// Alte Arena sofort aus dem Baum nehmen: Ihre Hindernisse und Sperrzonen dürfen die
		// Platzierung in der neuen Arena nicht mehr beeinflussen (QueueFree allein wirkt erst am Frame-Ende)
		foreach (Node old in GetTree().GetNodesInGroup("arena"))
		{
			old.GetParent()?.RemoveChild(old);
			old.QueueFree();
		}

		// Neue Arena ganz nach hinten in die Hauptszene setzen
		var arena = scene.Instantiate<ArenaFloor>();
		Node parent = GetParent();
		parent.AddChild(arena);
		parent.MoveChild(arena, 0);
		arena.Position = Vector2.Zero;

		// Spieler in die Mitte setzen (bzw. die nächste freie Stelle, falls dort etwas steht)
		if (GetTree().GetFirstNodeInGroup("player") is Node2D player)
			player.GlobalPosition = SpawnPlacement.FindFreeNear(GetTree(), arena.GlobalPosition, SpawnPlacement.BodyRadius(player));

		// Boss-Marker der alten Arena entfernen (die Stelle wird beim Spawn neu geprüft)
		foreach (Node marker in GetTree().GetNodesInGroup("spawn_markers"))
			marker.QueueFree();

		// Geschosse und Bodenangriffe der Bosse entfernen
		foreach (Node attack in GetTree().GetNodesInGroup("enemy_attacks"))
			attack.QueueFree();

		// Normale Gegner entfernen, Bosse in die neue Arena schieben
		foreach (Node node in GetTree().GetNodesInGroup("enemies"))
		{
			if (node.IsInGroup("bosses") && node is Node2D boss)
			{
				// in die Arena schieben, dann eine Stelle suchen, an der der ganze Boss frei steht
				float radius = SpawnPlacement.BodyRadius(boss);
				Vector2 inside = arena.ClampInside(boss.GlobalPosition, Mathf.Max(150f, radius));
				boss.GlobalPosition = SpawnPlacement.FindFreeNear(GetTree(), inside, radius);
			}
			else
				node.QueueFree();
		}

		CurrentLocation = index;
		string locationName = index < LocationNames.Length ? LocationNames[index] : $"Ort {index + 1}";
		GD.Print($"Neuer Ort: {locationName}");
		EmitSignal(SignalName.LocationChanged, index, locationName);
	}

	// ---------- Werte einer Woche: Semester-Daten, im Endlos-Modus ab Woche 15 aus EndlessPlan ----------

	private bool IsEndlessWeek(int week) => Endless != null && Endless.IsAfterSemester(week);

	private WeekBalance BalanceOf(int week) => IsEndlessWeek(week) ? Endless.BalanceForWeek(week) : Balance?.ForWeek(week);

	private PackedScene[] EnemyListOf(int week) =>
		IsEndlessWeek(week) ? Endless.EnemyListForWeek(week, Balance) : Balance?.BuildEnemyList(week);

	private int LocationOf(int week) =>
		IsEndlessWeek(week) ? Endless.LocationForWeek(week, LocationArenaPaths.Length) : LocationForWeek(week);

	// Überträgt die Werte einer Woche (oder der Prüfungsphase) und den Gegnermix auf den Spawner
	private void ApplyBalance(WeekBalance values, PackedScene[] enemies)
	{
		if (values == null) return;
		Spawner.SpawnInterval = values.SpawnInterval;
		Spawner.EnemiesPerSpawn = Mathf.Max(1, values.EnemiesPerSpawn);
		Spawner.MaxEnemies = values.MaxEnemies;
		Spawner.HealthMultiplier = values.HealthMultiplier;
		Spawner.DamageMultiplier = values.DamageMultiplier;
		Spawner.EnemyScenes = enemies ?? new PackedScene[0];
	}

	private Boss SpawnBoss(PackedScene scene)
	{
		if (scene == null) return null;

		// Endlos-Modus: Boss vor dem Einfügen für die Runde stärker machen (Runde 1 bleibt unverändert)
		var instance = scene.Instantiate<Node2D>();
		if (instance is Boss scaled)
			Endless?.ScaleBoss(scaled, CurrentRound);

		Boss boss;
		if (_plannedBossPosition is Vector2 planned)
		{
			// markierte Stelle nochmal prüfen: inzwischen blockiert oder Spieler zu nah? -> nächste freie Stelle
			Vector2 pos = Spawner.FindBossPosition(planned, RadiusOf(scene), BossMinPlayerDistance);
			if (pos.DistanceTo(planned) > 1f)
				GD.Print($"Boss-Stelle angepasst: {planned.Round()} -> {pos.Round()}");
			_plannedBossPosition = null;
			boss = Spawner.PlaceAt(instance, pos) as Boss;
		}
		else
		{
			boss = Spawner.Place(instance) as Boss;
		}
		if (boss == null) return null;

		EmitSignal(SignalName.BossSpawned, boss);
		return boss;
	}

	// Legt die Stelle für den nächsten Boss fest und zeigt sie mit einem Marker am Boden an
	private void MarkBoss(PackedScene scene, Vector2 desired, double seconds)
	{
		float radius = RadiusOf(scene);
		Vector2 pos = Spawner.FindBossPosition(desired, radius, BossMinPlayerDistance);
		_plannedBossPosition = pos;
		var marker = new SpawnMarker { Radius = radius, Duration = seconds, Label = BossNameOf(scene) };
		GetParent().AddChild(marker);
		marker.GlobalPosition = pos;
		GD.Print($"Boss-Marker: {BossNameOf(scene)} bei {pos.Round()} in {seconds:0.#} s");
		EmitSignal(SignalName.BossSpawnMarked, BossNameOf(scene), pos, seconds);
	}

	// Radius eines Bosses aus seiner Szene (Kollisionsform). Liest nur die Szenen-Beschreibung und erzeugt nichts
	// (auch bei geerbten Szenen: erst die eigene, dann die Basisszene).
	private static float RadiusOf(PackedScene scene)
	{
		while (scene != null)
		{
			SceneState state = scene.GetState();
			for (int n = 0; n < state.GetNodeCount(); n++)
			{
				if (state.GetNodeName(n) != "CollisionShape2D") continue;
				for (int p = 0; p < state.GetNodePropertyCount(n); p++)
				{
					if (state.GetNodePropertyName(n, p) != "shape") continue;
					switch (state.GetNodePropertyValue(n, p).AsGodotObject())
					{
						case CircleShape2D circle: return circle.Radius;
						case RectangleShape2D rect: return rect.Size.Length() / 2f;
					}
				}
			}
			scene = state.GetNodeInstance(0);
		}
		return SpawnPlacement.DefaultRadius;
	}

	private void WarnBoss(PackedScene scene, double seconds)
	{
		string name = BossNameOf(scene);
		GD.Print($"Achtung: {name} in {seconds:0} s!");
		EmitSignal(SignalName.BossWarning, name, seconds);
	}

	// Liest BossName aus der Szene, ohne sie zu erzeugen (auch aus geerbten Szenen)
	private static string BossNameOf(PackedScene scene)
	{
		while (scene != null)
		{
			SceneState state = scene.GetState();
			for (int i = 0; i < state.GetNodePropertyCount(0); i++)
			{
				if (state.GetNodePropertyName(0, i) == "BossName")
					return state.GetNodePropertyValue(0, i).AsString();
			}
			scene = state.GetNodeInstance(0);
		}
		return "Prüfung";
	}

	// Endlos-Modus: Professor der Runde besiegt. Die kleinen Gegner lösen sich auf, der Spieler wird etwas
	// geheilt, nach den Semesterferien beginnt die nächste Runde (StartWeek wechselt dabei in die Gänge).
	private void FinishRound()
	{
		InExamPhase = false;
		_waitingForExam = false;
		_examIndex = -1;
		InSemesterBreak = true;
		_timeLeft = Endless.Balance.BreakDuration;
		GD.Print($"Runde {CurrentRound} geschafft! Semesterferien ({_timeLeft:0.#} s)");
		EmitSignal(SignalName.EndlessRoundCleared, CurrentRound);

		foreach (Node node in GetTree().GetNodesInGroup("enemies"))
		{
			if (node is Enemy enemy && !node.IsInGroup("bosses") && !enemy.IsDissolving)
				enemy.Dissolve();
		}
		HealPlayer();
	}

	// Semesterferien: Schild voll und ein Teil der Leben zurück (öffentliche Methoden von PlayerStats)
	private void HealPlayer()
	{
		if (GetTree().GetFirstNodeInGroup("player") is not Node player) return;
		var stats = player.GetNodeOrNull<PlayerStats>("PlayerStats");
		if (stats == null || stats.IsDead) return;
		if (Endless.Balance.BreakRefillShield)
			stats.RestoreShield(stats.MaxShield);
		int heal = Mathf.RoundToInt(stats.MaxHealth * Endless.Balance.BreakHealFraction);
		if (heal > 0)
			stats.Heal(heal);
	}

	private void FinishSemester()
	{
		if (_finished) return;
		_finished = true;
		Spawner.SetProcess(false); // keine neuen Gegner mehr
		GD.Print("Semester geschafft!");
		EmitSignal(SignalName.SemesterFinished);
	}
}
