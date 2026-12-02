using Godot;
using System.Collections.Generic;

// Weiches Auseinanderschieben der Gegner. Gegner kollidieren nicht miteinander (eigene Ebene), überlappen sich
// zwei Körper, bekommt jeder einen Schub weg vom anderen. Der Schub wird nur zur Geschwindigkeit addiert und ist
// begrenzt, er blockiert also nie. Bosse schieben kleine Gegner (doppelt so stark), werden selbst aber nicht geschoben.
//
// Einmal pro Physikschritt werden alle Gegner in ein Raster (CellSize) einsortiert. Jeder Gegner prüft nur seine
// Zelle und die 8 Nachbarn, bei 60 Gegnern sind das grob 500 Abstandsrechnungen pro Schritt.
public static class EnemySeparation
{
	private const float CellSize = 160f; // größer als die größte Summe zweier Radien gegen einen kleinen Gegner (25 + 112)
	private static readonly Dictionary<Vector2I, List<Enemy>> _grid = new();
	private static ulong _builtFrame = ulong.MaxValue;
	private static SceneTree _builtTree;

	public static Vector2 Push(Enemy self, float speed)
	{
		if (self.SeparationStrength <= 0 || speed <= 0) return Vector2.Zero;
		Build(self.GetTree());

		Vector2 pos = self.GlobalPosition;
		float r = self.BodyRadiusCached;
		Vector2I cell = CellOf(pos);
		Vector2 push = Vector2.Zero;
		for (int x = -1; x <= 1; x++)
		for (int y = -1; y <= 1; y++)
		{
			if (!_grid.TryGetValue(cell + new Vector2I(x, y), out List<Enemy> list)) continue;
			foreach (Enemy other in list)
			{
				if (other == self || !GodotObject.IsInstanceValid(other)) continue;
				float min = r + other.BodyRadiusCached;
				Vector2 diff = pos - other.GlobalPosition;
				float dist = diff.Length();
				if (dist >= min) continue;
				// genau übereinander: feste, je Paar verschiedene Richtung statt Zufall (reproduzierbar)
				Vector2 dir = dist > 0.01f ? diff / dist
					: Vector2.FromAngle((self.GetInstanceId() % 360) * Mathf.Pi / 180f);
				float weight = other is Boss ? 2f : 1f;
				push += dir * (1f - dist / min) * weight;
			}
		}
		if (push == Vector2.Zero) return push;
		return (push * self.SeparationStrength).LimitLength(speed * self.SeparationMaxFactor);
	}

	private static Vector2I CellOf(Vector2 p) => new(Mathf.FloorToInt(p.X / CellSize), Mathf.FloorToInt(p.Y / CellSize));

	private static void Build(SceneTree tree)
	{
		ulong frame = Engine.GetPhysicsFrames();
		if (frame == _builtFrame && tree == _builtTree) return;
		_builtFrame = frame;
		_builtTree = tree;
		foreach (List<Enemy> list in _grid.Values) list.Clear();
		foreach (Node node in tree.GetNodesInGroup("enemies"))
		{
			if (node is not Enemy e || e.IsQueuedForDeletion()) continue;
			Vector2I c = CellOf(e.GlobalPosition);
			if (!_grid.TryGetValue(c, out List<Enemy> list)) _grid[c] = list = new List<Enemy>();
			list.Add(e);
		}
	}
}
