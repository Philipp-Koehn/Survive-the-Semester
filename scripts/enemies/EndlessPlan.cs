using Godot;

// Ablauf des Endlos-Modus. Reine Rechenklasse, der WaveManager fragt sie nur im Endlos-Modus
// (im Semester gibt es kein EndlessPlan-Objekt, dort bleibt alles wie bisher).
//
// Runde 1 = das normale Semester: Woche 1-14 nach SemesterBalance, dann die Prüfungsphase mit dem Professor.
// Ab Runde 2: RoundWeeks Wochen (Standard 10), dann wieder die Prüfungsphase. Die Wochen zählen fortlaufend:
// Runde 2 = Woche 15-24, Runde 3 = Woche 25-34 usw. Die Orte laufen im Kreis (je WeeksPerLocation Wochen),
// die Zwischenprüfungen kommen in den Wochen MidtermRoundWeeks der Runde. Nach dem Professor einer Runde
// folgen die Semesterferien (kurze Pause, etwas Heilung), dann die nächste Runde in den Gängen.
public class EndlessPlan
{
	public EndlessBalance Balance { get; }
	public int SemesterWeeks { get; }

	private int RoundWeeks => Mathf.Max(1, Balance.RoundWeeks);
	private int WeeksPerLocation => Mathf.Max(1, Balance.WeeksPerLocation);

	public EndlessPlan(EndlessBalance balance, int semesterWeeks)
	{
		Balance = balance;
		SemesterWeeks = Mathf.Max(1, semesterWeeks);
	}

	// Liegt die Woche hinter dem Semester (also in Runde 2 oder später)?
	public bool IsAfterSemester(int week) => week > SemesterWeeks;

	public int RoundOfWeek(int week) =>
		IsAfterSemester(week) ? 2 + (week - SemesterWeeks - 1) / RoundWeeks : 1;

	// 1 = erste Woche der Runde
	public int WeekInRound(int week) =>
		IsAfterSemester(week) ? (week - SemesterWeeks - 1) % RoundWeeks + 1 : Mathf.Max(1, week);

	public int FirstWeekOfRound(int round) =>
		round <= 1 ? 1 : SemesterWeeks + 1 + (round - 2) * RoundWeeks;

	public int LastWeekOfRound(int round) =>
		round <= 1 ? SemesterWeeks : SemesterWeeks + (round - 1) * RoundWeeks;

	// Ort einer Woche hinter dem Semester (Index in WaveManager.LocationArenaPaths)
	public int LocationForWeek(int week, int locationCount) =>
		Mathf.Clamp((WeekInRound(week) - 1) / WeeksPerLocation, 0, Mathf.Max(0, locationCount - 1));

	// Index der Zwischenprüfung (WaveManager.MidtermBosses) in einer Woche hinter dem Semester, -1 = keine
	public int MidtermIndexForWeek(int week)
	{
		int inRound = WeekInRound(week);
		for (int i = 0; i < Balance.MidtermRoundWeeks.Length; i++)
		{
			if (Balance.MidtermRoundWeeks[i] == inRound)
				return i;
		}
		return -1;
	}

	public WeekBalance BalanceForWeek(int week) => Balance.ForWeek(week, SemesterWeeks);

	public PackedScene[] EnemyListForWeek(int week, SemesterBalance semester) => Balance.BuildEnemyList(week, semester);

	// ---------- Bosse pro Runde ----------

	public float BossHealthFactor(int round) => 1f + Balance.BossHealthPerRound * Mathf.Max(0, round - 1);

	public float BossIntervalFactor(int round) =>
		Mathf.Max(Balance.BossIntervalFactorMin, Mathf.Pow(Balance.BossIntervalFactorPerRound, Mathf.Max(0, round - 1)));

	public float BossDamageFactor(int round)
	{
		float f = 1f + Balance.BossDamagePerRound * Mathf.Max(0, round - 1);
		return Balance.BossDamageMax > 0 ? Mathf.Min(f, Balance.BossDamageMax) : f;
	}

	public float BossSpeedFactor(int round) =>
		1f + Mathf.Min(Balance.BossSpeedMax, Balance.BossSpeedPerRound * Mathf.Max(0, round - 1));

	public float BossReinforcementFactor(int round) => 1f + Balance.BossReinforcementPerRound * Mathf.Max(0, round - 1);

	public int BossMinionsAlive(int value, int round)
	{
		if (value <= 0) return value;
		int raised = Mathf.Min(value + Balance.BossMinionsAlivePerRound * Mathf.Max(0, round - 1), Balance.BossMinionsAliveMax);
		return Mathf.Max(value, raised); // nie weniger als in der Szene
	}

	private static int Scaled(int value, float factor) => value <= 0 ? value : Mathf.Max(1, Mathf.RoundToInt(value * factor));

	// Macht einen Boss für seine Runde stärker (Runde 1 = unverändert). Muss vor _Ready laufen, also bevor
	// der Boss in den Baum kommt: dort übernimmt er Leben und die Werte der ersten Phase.
	// Die Phasen (BossPhase) sind gemeinsame Ressourcen der Szene. Sie werden deshalb kopiert und nur die Kopien
	// geändert, sonst wären danach auch alle anderen Professoren (und das normale Semester) stärker.
	public void ScaleBoss(Boss boss, int round)
	{
		if (boss == null || round <= 1) return;
		float hp = BossHealthFactor(round);
		float interval = BossIntervalFactor(round);
		float damage = BossDamageFactor(round);
		float speed = BossSpeedFactor(round);
		float reinforcement = BossReinforcementFactor(round);

		boss.MaxHealth = Scaled(boss.MaxHealth, hp);
		boss.ContactDamage = Scaled(boss.ContactDamage, damage);
		boss.Speed *= speed;
		boss.SummonInterval *= interval;
		boss.MaxMinionsAlive = BossMinionsAlive(boss.MaxMinionsAlive, round);

		if (boss is not ExamBoss exam) return;
		exam.ProjectileDamage = Scaled(exam.ProjectileDamage, damage);
		exam.GroundDamage = Scaled(exam.GroundDamage, damage);
		exam.AimedInterval *= interval;   // 0 = aus bleibt 0
		exam.RingInterval *= interval;
		exam.GroundInterval *= interval;
		exam.DashInterval *= interval;
		exam.DashSpeed *= speed;
		exam.ReinforcementQuota = Scaled(exam.ReinforcementQuota, reinforcement);

		var phases = new Godot.Collections.Array<BossPhase>();
		foreach (BossPhase original in exam.Phases)
		{
			if (original == null) { phases.Add(null); continue; }
			var p = (BossPhase)original.Duplicate();
			p.Speed *= speed;
			p.DashSpeed *= speed;
			p.ProjectileDamage = Scaled(p.ProjectileDamage, damage);
			p.GroundDamage = Scaled(p.GroundDamage, damage);
			p.AimedInterval *= interval;
			p.RingInterval *= interval;
			p.GroundInterval *= interval;
			p.DashInterval *= interval;
			p.SummonInterval *= interval;
			p.MinionMaxAlive = BossMinionsAlive(p.MinionMaxAlive, round);
			p.ReinforcementQuota = Scaled(p.ReinforcementQuota, reinforcement);
			p.EnterHealth = Scaled(p.EnterHealth, hp);
			phases.Add(p);
		}
		exam.Phases = phases;
		GD.Print($"Endlos Runde {round}: {boss.BossName} × Leben {hp:0.##}, Intervalle {interval:0.##}, " +
				 $"Schaden {damage:0.##}, Tempo {speed:0.##}, Nachschub {reinforcement:0.##}");
	}

	// Werte der Prüfungsphase am Ende einer Runde ab Runde 2: Takt und Obergrenze wie in der Semester-Prüfung,
	// Leben und Schaden der kleinen Gegner (Nachschub, Helfer) wie in der letzten Woche der Runde
	public WeekBalance ExamValues(WeekBalance semesterExam, int lastWeekOfRound)
	{
		WeekBalance week = BalanceForWeek(lastWeekOfRound);
		if (semesterExam == null) return week;
		return new WeekBalance
		{
			EnemyCount = semesterExam.EnemyCount,
			SpawnInterval = semesterExam.SpawnInterval,
			EnemiesPerSpawn = semesterExam.EnemiesPerSpawn,
			MaxEnemies = semesterExam.MaxEnemies,
			HealthMultiplier = week.HealthMultiplier,
			DamageMultiplier = week.DamageMultiplier,
		};
	}
}
