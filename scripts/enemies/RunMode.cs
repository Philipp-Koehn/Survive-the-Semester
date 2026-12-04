using Godot;

// Spielmodus eines Runs: normales Semester oder Endlos-Modus.
// Das Hauptmenü (Philipp) setzt RunMode.Current, bevor es main.tscn lädt, der WaveManager liest den Wert in _Ready.
// Standard ist das Semester. Wichtig: Der "Start"-Button setzt ausdrücklich Semester, sonst bliebe nach
// einem Endlos-Run der Endlos-Modus eingestellt (statische Werte überleben den Szenenwechsel).
//
// Beispiel (Menü):
//   RunMode.Current = GameMode.Endless;
//   GetTree().ChangeSceneToFile("res://main.tscn");
public enum GameMode
{
	Semester,
	Endless,
}

public static class RunMode
{
	public static GameMode Current { get; set; } = GameMode.Semester;
}
