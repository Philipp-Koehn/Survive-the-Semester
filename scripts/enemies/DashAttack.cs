using Godot;

// Sturmangriff als wiederverwendbarer Baustein (ExamBoss, Hausaufgabenstapel).
// Ablauf: Aufladen (der Träger steht still und blinkt), dann Sprint in eine feste Richtung.
// Die Richtung wird erst am Ende des Aufladens festgelegt: Wer rechtzeitig zur Seite geht, weicht aus.
// Der Sprint endet nach der Dauer oder sofort, wenn der Träger gegen etwas stößt (Hindernis, Wand, Spieler).
// Der Träger fragt Direction/IsWindup/IsDashing in GetMoveDirection und GetMoveSpeed ab.
public class DashAttack
{
	public enum State { None, Windup, Dashing }

	public State Current { get; private set; } = State.None;
	public Vector2 Direction { get; private set; }
	public bool IsActive => Current != State.None;
	public bool IsWindup => Current == State.Windup;
	public bool IsDashing => Current == State.Dashing;

	private double _time;

	public void StartWindup(double windup)
	{
		Current = State.Windup;
		_time = windup;
	}

	public void Stop(Sprite2D sprite = null, Color baseColor = default)
	{
		if (Current == State.Windup && sprite != null) sprite.Modulate = baseColor;
		Current = State.None;
	}

	// Pro Physikschritt nach MoveAndSlide aufrufen. canDash (optional) prüft am Ende des Aufladens die Richtung,
	// false = abbrechen (z. B. Hindernis im Weg). Gibt true zurück, wenn der Angriff in diesem Schritt endet.
	public bool Update(double delta, CharacterBody2D body, Vector2 target, double duration,
					   Sprite2D sprite, Color baseColor, Color warningColor, System.Func<Vector2, bool> canDash = null)
	{
		if (Current == State.None) return false;
		_time -= delta;

		if (Current == State.Windup)
		{
			// Warnung: schnelles Blinken
			if (sprite != null)
				sprite.Modulate = ((int)(_time * 10) % 2 == 0) ? warningColor : baseColor;
			if (_time > 0) return false;

			if (sprite != null) sprite.Modulate = baseColor;
			Direction = body.GlobalPosition.DirectionTo(target);
			if (canDash != null && !canDash(Direction))
			{
				Current = State.None;
				return true;
			}
			Current = State.Dashing;
			_time = duration;
			return false;
		}

		if (_time <= 0 || HitSomething(body))
		{
			Current = State.None;
			return true;
		}
		return false;
	}

	// Gegen etwas gestoßen, das kein Gegner ist? (Gegner kollidieren ohnehin nicht miteinander)
	private static bool HitSomething(CharacterBody2D body)
	{
		for (int i = 0; i < body.GetSlideCollisionCount(); i++)
		{
			if (body.GetSlideCollision(i).GetCollider() is not Enemy)
				return true;
		}
		return false;
	}
}
