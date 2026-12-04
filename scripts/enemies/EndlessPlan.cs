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
