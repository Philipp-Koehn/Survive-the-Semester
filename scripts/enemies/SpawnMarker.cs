using Godot;

// Markierung am Boden, wo gleich ein Boss (später auch andere Gegner) erscheint.
// Ein Kreis in Größe des Gegners pulsiert, eine innere Füllung wächst wie ein Countdown.
// Verschwindet nach Duration Sekunden von selbst. Kein Schaden, nur Anzeige.
public partial class SpawnMarker : Node2D
{
	[Export] public float Radius = 90f;
	[Export] public double Duration = 5.0;
	[Export] public Color Color = new(1f, 0.2f, 0.2f);
	[Export] public string Label = "";

	public double TimeLeft => Mathf.Max(0, Duration - _time);

	private double _time;

	public override void _Ready()
	{
		ZAsRelative = false;
		ZIndex = LevelElement.ElementZ;
		AddToGroup("spawn_markers");
		Tween pulse = CreateTween().SetLoops();
		pulse.TweenProperty(this, "scale", new Vector2(1.08f, 1.08f), 0.4).SetTrans(Tween.TransitionType.Sine);
		pulse.TweenProperty(this, "scale", Vector2.One, 0.4).SetTrans(Tween.TransitionType.Sine);
	}

	public override void _Process(double delta)
	{
		_time += delta;
		if (_time >= Duration)
		{
			QueueFree();
			return;
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		float progress = (float)Mathf.Clamp(_time / Duration, 0, 1);
		DrawCircle(Vector2.Zero, Radius, new Color(Color, 0.12f));
		DrawCircle(Vector2.Zero, Radius * progress, new Color(Color, 0.3f));
		DrawArc(Vector2.Zero, Radius, 0, Mathf.Tau, 48, new Color(Color, 0.9f), 4f);
		// Kreuz in der Mitte
		DrawLine(new Vector2(-14, 0), new Vector2(14, 0), new Color(Color, 0.9f), 3f);
		DrawLine(new Vector2(0, -14), new Vector2(0, 14), new Color(Color, 0.9f), 3f);
	}
}
