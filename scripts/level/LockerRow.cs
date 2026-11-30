using Godot;

// Spindreihe (Gänge): ein LootDispenser mit den Werten der Spinde.
// Eine Kachel = ein Spind. Jede Reihe springt alle 60–120 s auf und wirft 10 XP (60 %) oder 10 Schild (40 %) aus.
// Gedacht für waagerechte Reihen an der oberen/unteren Wand. FrontDirection zeigt in den Gang.
[Tool]
public partial class LockerRow : LootDispenser
{
	public LockerRow()
	{
		MinInterval = 60.0;
		MaxInterval = 120.0;
		XpWeight = 6;
		ShieldWeight = 4;
		HealWeight = 0;
		XpAmount = 10;
		ShieldAmount = 10;
		TriggerName = "spind_auf";
	}
}
