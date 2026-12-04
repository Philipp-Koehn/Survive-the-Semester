using Godot;

// Prüft und sucht Positionen, an denen ein Körper ganz frei steht:
// innerhalb der Arena (mit seinem Radius), nicht in einer NoSpawnZone (z. B. Seminarraum)
// und nicht überlappend mit einem Hindernis (Group "obstacles").
// Die Prüfung ist rein geometrisch über die Kollisionsformen der Hindernisse. Das funktioniert auch
// im selben Frame, in dem eine neue Arena geladen wurde (die Physik hat sie dann evtl. noch nicht).
// Genutzt von EnemySpawner (Spawns), Boss (Helfer) und WaveManager (Bosse und Spieler beim Ortswechsel).
public static class SpawnPlacement
{
	public const float DefaultRadius = 25f;

	// Radius des Körpers aus seiner Kollisionsform (Kreis: Radius, Rechteck: halbe Diagonale)
	public static float BodyRadius(Node body)
	{
		foreach (Node child in body.GetChildren())
		{
			if (child is not CollisionShape2D cs || cs.Shape == null) continue;
			float scale = Mathf.Max(Mathf.Abs(cs.Scale.X), Mathf.Abs(cs.Scale.Y));
			if (cs.Shape is CircleShape2D circle) return circle.Radius * scale;
			if (cs.Shape is RectangleShape2D rect) return rect.Size.Length() / 2f * scale;
		}
		return DefaultRadius;
	}

	// Steht ein Kreis mit diesem Radius an pos ganz frei? wallMargin = zusätzlicher Abstand zur Arenawand.
	public static bool IsFree(SceneTree tree, Vector2 pos, float radius, float wallMargin = 0f)
	{
		if (tree.GetFirstNodeInGroup("arena") is ArenaFloor arena && !arena.IsInside(pos, radius + wallMargin))
			return false;

		foreach (Node node in tree.GetNodesInGroup("no_spawn"))
		{
			if (node is NoSpawnZone zone && zone.GlobalRect.Grow(radius).HasPoint(pos))
				return false;
		}

		foreach (Node node in tree.GetNodesInGroup("obstacles"))
		{
			foreach (Node child in node.GetChildren())
			{
				if (child is CollisionShape2D cs && !cs.Disabled && Overlaps(cs, pos, radius))
					return false;
			}
		}
		return true;
	}

	// Überlappt ein Kreis ein Hindernis? (nur Hindernisse, keine Arena-Grenze und keine Sperrzonen)
	public static bool OverlapsObstacle(SceneTree tree, Vector2 pos, float radius)
	{
		foreach (Node node in tree.GetNodesInGroup("obstacles"))
		{
			foreach (Node child in node.GetChildren())
			{
				if (child is CollisionShape2D cs && !cs.Disabled && Overlaps(cs, pos, radius))
					return true;
			}
		}
		return false;
	}

	// Kann sich ein Körper mit diesem Radius auf gerader Linie von "from" nach "to" bewegen, ohne Hindernisse zu berühren?
	public static bool IsPathClear(SceneTree tree, Vector2 from, Vector2 to, float radius)
	{
		float length = from.DistanceTo(to);
		float step = Mathf.Max(radius, 16f);
		for (float d = step; d < length; d += step)
		{
			if (OverlapsObstacle(tree, from.Lerp(to, d / length), radius - 1f))
				return false;
		}
		return true;
	}

	// Wie FindFreeNear, aber die Stelle muss von "from" aus auf gerader Linie erreichbar sein (nicht hinter einer
	// Wand oder einem Hindernis) und im selben Bereich liegen: Steht "from" in einer NoSpawnZone (Seminarraum),
	// darf die Stelle dort auch liegen, sonst nicht. Gesucht wird höchstens maxDistance um "desired".
	// Keine freie Stelle: "from" selbst (z. B. die Stelle eines größeren Körpers, der dort stand).
	// Genutzt für die Teilung des Hausaufgabenstapels.
	public static Vector2 FindFreeReachable(SceneTree tree, Vector2 from, Vector2 desired, float radius, float maxDistance)
	{
		bool fromInZone = InNoSpawnZone(tree, from, 0f);
		bool Ok(Vector2 p) =>
			(tree.GetFirstNodeInGroup("arena") is not ArenaFloor arena || arena.IsInside(p, radius))
			&& InNoSpawnZone(tree, p, fromInZone ? 0f : radius) == fromInZone
			&& !OverlapsObstacle(tree, p, radius)
			&& IsPathClear(tree, from, p, radius);

		if (Ok(desired)) return desired;
		float step = Mathf.Max(radius * 0.75f, 12f);
		for (float d = step; d <= maxDistance; d += step)
		{
			int count = Mathf.Max(8, (int)(Mathf.Tau * d / step));
			for (int i = 0; i < count; i++)
			{
				Vector2 candidate = desired + Vector2.FromAngle(Mathf.Tau * i / count) * d;
				if (Ok(candidate)) return candidate;
			}
		}
		return from;
	}

	private static bool InNoSpawnZone(SceneTree tree, Vector2 pos, float grow)
	{
		foreach (Node node in tree.GetNodesInGroup("no_spawn"))
			if (node is NoSpawnZone zone && zone.GlobalRect.Grow(grow).HasPoint(pos)) return true;
		return false;
	}

	// Sucht ab "desired" in Ringen nach außen die nächste freie Stelle.
	// Gibt "desired" zurück, wenn es keine gibt (praktisch nur bei einer voll zugebauten Arena).
	public static Vector2 FindFreeNear(SceneTree tree, Vector2 desired, float radius, float wallMargin = 0f)
	{
		if (IsFree(tree, desired, radius, wallMargin)) return desired;

		float maxDistance = 3000f;
		if (tree.GetFirstNodeInGroup("arena") is ArenaFloor arena)
			maxDistance = arena.Bounds.Size.Length();

		float step = Mathf.Max(radius, 32f);
		for (float d = step; d <= maxDistance; d += step)
		{
			int count = Mathf.Max(8, (int)(Mathf.Tau * d / step));
			for (int i = 0; i < count; i++)
			{
				Vector2 candidate = desired + Vector2.FromAngle(Mathf.Tau * i / count) * d;
				if (IsFree(tree, candidate, radius, wallMargin))
					return candidate;
			}
		}
		GD.PushWarning($"SpawnPlacement: keine freie Stelle für Radius {radius} bei {desired} gefunden.");
		return desired;
	}

	// Überlappt ein Kreis (Mittelpunkt pos, Radius r) mit dieser Kollisionsform? (Hindernisse sind nicht gedreht)
	private static bool Overlaps(CollisionShape2D cs, Vector2 pos, float r)
	{
		Vector2 center = cs.GlobalPosition;
		Vector2 scale = cs.GlobalScale.Abs();
		switch (cs.Shape)
		{
			case RectangleShape2D rect:
			{
				Vector2 half = rect.Size * scale / 2f;
				Vector2 closest = pos.Clamp(center - half, center + half);
				return closest.DistanceSquaredTo(pos) < r * r;
			}
			case CircleShape2D circle:
			{
				float sum = circle.Radius * Mathf.Max(scale.X, scale.Y) + r;
				return center.DistanceSquaredTo(pos) < sum * sum;
			}
			default:
				return false;
		}
	}
}
