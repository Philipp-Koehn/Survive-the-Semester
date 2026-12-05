using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

/// <summary>One line of the shop: a starter weapon or a passive upgrade.</summary>
public sealed class PurchaseEntry
{
	/// <summary>True for a starter weapon, false for a passive upgrade.</summary>
	public bool IsStarterWeapon { get; init; }

	/// <summary>Index into <see cref="PassiveUpgrades.StarterWeapons"/> or the <see cref="PassiveKind"/> value.</summary>
	public int Index { get; init; }

	/// <summary>Display name.</summary>
	public string Name { get; init; }

	/// <summary>Starter weapon: its icon. Passive upgrade: null.</summary>
	public Texture2D Icon { get; init; }

	/// <summary>Credits for the next purchase. 0 when nothing can be bought any more.</summary>
	public int Price { get; init; }

	/// <summary>Starter weapon: true once unlocked. Passive upgrade: true once at the highest level.</summary>
	public bool Owned { get; init; }

	/// <summary>Passive upgrade: bought level. Starter weapon: 0.</summary>
	public int Level { get; init; }

	/// <summary>Passive upgrade: highest level. Starter weapon: 0.</summary>
	public int MaxLevel { get; init; }

	/// <summary>True when the entry is not owned and the credits suffice.</summary>
	public bool CanBuy { get; init; }

	/// <summary>Starter weapon: true when this is the chosen one.</summary>
	public bool IsSelected { get; init; }
}

/// <summary>State of one skill tree node, see <see cref="MetaProgress.GetNodeState"/>.</summary>
public enum SkillNodeState
{
	/// <summary>Bought with exactly this side.</summary>
	Owned,

	/// <summary>The node is bought, but with the other side.</summary>
	NotChosen,

	/// <summary>An earlier node is not bought yet. Also the answer for a node or side the tree does not have.</summary>
	Locked,

	/// <summary>It is the next node, but the credits do not cover its price.</summary>
	TooExpensive,

	/// <summary>It is the next node and the credits suffice.</summary>
	Buyable,
}

/// <summary>
/// Credits, unlocked starter weapons, passive upgrade levels and weapon skill trees, kept across runs (stories 008,
/// 029 and 035, design/upgrade-konzept.md). Saved as JSON under <c>user://</c>. A missing or corrupt file means
/// 0 credits and no unlocks; only the pen is free. The shop UI (story 022) uses <see cref="Instance"/>,
/// the signals and <see cref="GetPurchaseList"/>; it needs no node in any scene.
/// Tests create their own object with <see cref="Open"/> (own save path and data) and make it the
/// <see cref="Instance"/> with <see cref="MakeCurrent"/>, so the real save file stays untouched.
/// </summary>
/// <example>
/// <c>MetaProgress.Instance.TryBuyPassive(PassiveKind.Health);</c>
/// </example>
public partial class MetaProgress : RefCounted
{
	private const string DefaultSavePath = "user://meta_progress.json";
	private const string CatalogPath = "res://data/Player/PassiveUpgrades.tres";
	private const string SkillTreePath = "res://data/Player/SkillTree.tres";

	/// <summary>Raised whenever the credits changed.</summary>
	/// <param name="credits">The new credits.</param>
	[Signal]
	public delegate void CreditsChangedEventHandler(int credits);

	/// <summary>Raised when a starter weapon was unlocked or chosen, a passive upgrade was bought, or a skill tree changed.</summary>
	[Signal]
	public delegate void UnlocksChangedEventHandler();

	private sealed class SaveData
	{
		public int Credits { get; set; }
		public string[] UnlockedStarters { get; set; }
		public string SelectedStarter { get; set; }
		public int[] PassiveLevels { get; set; }

		// Story 029: weapon scene path -> bought sides in node order. Read as a raw element, so that a broken
		// entry never costs the credits and unlocks above. Missing in older saves.
		public JsonElement? SkillTrees { get; set; }

		// Story 035: weapon scene path -> price paid per bought node, so a reset pays back what was paid even when
		// the prices change later. null for a node of an older save: the current price counts. Read raw like above.
		public JsonElement? SkillPrices { get; set; }
	}

	private static MetaProgress _instance;
	private readonly HashSet<string> _unlockedStarters = new();
	private readonly Dictionary<string, List<SkillSide>> _skills = new();

	// Price paid per bought node, same length as the list in _skills. null means unknown (older save).
	private readonly Dictionary<string, List<int?>> _paid = new();

	// Saved trees and prices of weapons the data does not know (renamed scene, tree resource missing). Written back
	// unchanged, so the bought nodes are not lost while the data is out of step.
	private readonly Dictionary<string, JsonElement> _unreadSkills = new();
	private readonly Dictionary<string, JsonElement> _unreadPrices = new();
	private string _savePath = DefaultSavePath;
	private int[] _passiveLevels;

	/// <summary>The one instance, loaded from the save file on first use.</summary>
	public static MetaProgress Instance => _instance ??= Create();

	/// <summary>
	/// Makes this object the <see cref="Instance"/> the game uses (weapons, run end, shop). For tests that run the game
	/// with their own save path.
	/// </summary>
	public void MakeCurrent()
	{
		_instance = this;
	}

	/// <summary>Shop data: starter weapons, prices and passive upgrades.</summary>
	public PassiveUpgrades Catalog { get; private set; }

	/// <summary>Data of the weapon skill trees: choices, prices and reset fee.</summary>
	public SkillTree SkillTree { get; private set; }

	/// <summary>Credits the player owns.</summary>
	public int Credits { get; private set; }

	/// <summary>Scene path of the chosen starter weapon. Empty means the pen.</summary>
	public string SelectedStarterPath { get; private set; } = "";

	private static MetaProgress Create()
	{
		var progress = new MetaProgress();
		progress.Open(DefaultSavePath, null, null);
		return progress;
	}

	/// <summary>
	/// Sets the save path and the data and loads the save file. Call once, on a new object. The game does this
	/// itself for <see cref="Instance"/>; tests call it with their own path and data.
	/// </summary>
	/// <param name="savePath">Where the progress is read from and written to, for example <c>user://test.json</c>.</param>
	/// <param name="skillTree">The skill tree data. null loads <c>data/Player/SkillTree.tres</c>.</param>
	/// <param name="catalog">The shop data. null loads <c>data/Player/PassiveUpgrades.tres</c>.</param>
	public void Open(string savePath, SkillTree skillTree, PassiveUpgrades catalog)
	{
		_savePath = savePath;
		Catalog = catalog;
		if (Catalog == null)
		{
			Catalog = ResourceLoader.Exists(CatalogPath) ? GD.Load<PassiveUpgrades>(CatalogPath) : null;
		}

		if (Catalog == null)
		{
			GD.PushWarning($"MetaProgress: Katalog '{CatalogPath}' nicht gefunden, es gibt nur den Stift.");
			Catalog = new PassiveUpgrades();
		}

		SkillTree = skillTree;
		if (SkillTree == null)
		{
			SkillTree = ResourceLoader.Exists(SkillTreePath) ? GD.Load<SkillTree>(SkillTreePath) : null;
		}

		if (SkillTree == null)
		{
			// Saved nodes stay in the file untouched (_unreadSkills), nothing can be bought without the tree.
			GD.PushWarning($"MetaProgress: Skilltree '{SkillTreePath}' nicht gefunden, es gibt keine Waffen-Knoten.");
			SkillTree = new SkillTree();
		}

		_passiveLevels = new int[Enum.GetValues<PassiveKind>().Length];
		Load();
	}

	/// <summary>Adds credits (for example the award at the end of a run) and saves. Zero or negative amounts are ignored.</summary>
	public void AddCredits(int amount)
	{
		if (amount <= 0)
		{
			return;
		}

		Credits += amount;
		Save();
		EmitSignal(SignalName.CreditsChanged, Credits);
	}

	/// <summary>True when starter weapon <paramref name="index"/> may be used. The pen (index 0) always is.</summary>
	public bool IsStarterUnlocked(int index)
	{
		return index == 0 || _unlockedStarters.Contains(Catalog.StarterWeapons[index].ResourcePath);
	}

	/// <summary>
	/// Buys starter weapon <paramref name="index"/> for good. Returns false and changes nothing when the index is invalid,
	/// the weapon is already free or the credits are too few.
	/// </summary>
	public bool TryUnlockStarter(int index)
	{
		if (index <= 0 || index >= Catalog.StarterWeapons.Length || IsStarterUnlocked(index))
		{
			return false;
		}

		int price = Catalog.StarterWeaponPrices[index];
		if (Credits < price)
		{
			GD.Print($"[Meta] Zu wenig Credits ({Credits}/{price}).");
			return false;
		}

		Credits -= price;
		_unlockedStarters.Add(Catalog.StarterWeapons[index].ResourcePath);
		Save();
		EmitSignal(SignalName.CreditsChanged, Credits);
		EmitSignal(SignalName.UnlocksChanged);
		return true;
	}

	/// <summary>Chooses the starter weapon for the next runs. Returns false when the index is invalid or the weapon is not unlocked.</summary>
	public bool SelectStarter(int index)
	{
		if (index < 0 || index >= Catalog.StarterWeapons.Length || !IsStarterUnlocked(index))
		{
			return false;
		}

		SelectedStarterPath = Catalog.StarterWeapons[index].ResourcePath;
		Save();
		EmitSignal(SignalName.UnlocksChanged);
		return true;
	}

	/// <summary>Bought level of a passive upgrade.</summary>
	public int GetPassiveLevel(PassiveKind kind)
	{
		return _passiveLevels[(int)kind];
	}

	/// <summary>
	/// Buys the next level of a passive upgrade. Returns false and changes nothing when it is at the highest level
	/// or the credits are too few.
	/// </summary>
	public bool TryBuyPassive(PassiveKind kind)
	{
		int level = _passiveLevels[(int)kind];
		if (level >= Catalog.MaxLevel[(int)kind])
		{
			return false;
		}

		int price = Catalog.GetCost(kind, level);
		if (Credits < price)
		{
			GD.Print($"[Meta] Zu wenig Credits ({Credits}/{price}).");
			return false;
		}

		Credits -= price;
		_passiveLevels[(int)kind]++;
		Save();
		EmitSignal(SignalName.CreditsChanged, Credits);
		EmitSignal(SignalName.UnlocksChanged);
		return true;
	}

	/// <summary>
	/// The bought skill tree nodes of a weapon in order: entry 0 is node 1. Empty without a purchase.
	/// </summary>
	/// <param name="weaponPath">Scene path of the weapon.</param>
	public IReadOnlyList<SkillSide> GetSkills(string weaponPath)
	{
		return _skills.TryGetValue(weaponPath, out List<SkillSide> bought) ? bought : Array.Empty<SkillSide>();
	}

	/// <summary>
	/// The state of one node of a weapon's tree: the single source of the purchase rules for
	/// <see cref="TryBuyNode"/> and the shop page. Nodes are bought in order, so only the next one can be
	/// <see cref="SkillNodeState.Buyable"/>.
	/// </summary>
	/// <param name="weaponPath">Scene path of the weapon.</param>
	/// <param name="node">Node number, 1 to <see cref="SkillTree.NodeCount"/>.</param>
	/// <param name="side">The side of the node.</param>
	public SkillNodeState GetNodeState(string weaponPath, int node, SkillSide side)
	{
		if (SkillTree.Find(weaponPath) == null || node < 1 || node > SkillTree.NodeCount
			|| (int)side < 0 || (int)side >= SkillTree.SideCount(node))
		{
			return SkillNodeState.Locked;
		}

		IReadOnlyList<SkillSide> bought = GetSkills(weaponPath);
		if (node <= bought.Count)
		{
			return bought[node - 1] == side ? SkillNodeState.Owned : SkillNodeState.NotChosen;
		}

		if (node > bought.Count + 1)
		{
			return SkillNodeState.Locked;
		}

		return Credits < SkillTree.Prices[node - 1] ? SkillNodeState.TooExpensive : SkillNodeState.Buyable;
	}

	/// <summary>
	/// Buys the next node of a weapon's tree with one of its two sides (the ultimate node only has
	/// <see cref="SkillSide.A"/>). Returns false and changes nothing unless the node is
	/// <see cref="SkillNodeState.Buyable"/>. The price paid is saved with the node for the refund of a reset.
	/// </summary>
	/// <param name="weaponPath">Scene path of the weapon.</param>
	/// <param name="side">The chosen side.</param>
	public bool TryBuyNode(string weaponPath, SkillSide side)
	{
		int node = GetSkills(weaponPath).Count + 1;
		SkillNodeState state = GetNodeState(weaponPath, node, side);
		if (state != SkillNodeState.Buyable)
		{
			if (state == SkillNodeState.TooExpensive)
			{
				GD.Print($"[Meta] Zu wenig Credits ({Credits}/{SkillTree.Prices[node - 1]}).");
			}

			return false;
		}

		int price = SkillTree.Prices[node - 1];
		Credits -= price;
		if (!_skills.TryGetValue(weaponPath, out List<SkillSide> bought))
		{
			_skills[weaponPath] = bought = new List<SkillSide>();
			_paid[weaponPath] = new List<int?>();
		}

		bought.Add(side);
		_paid[weaponPath].Add(price);
		Save();
		EmitSignal(SignalName.CreditsChanged, Credits);
		EmitSignal(SignalName.UnlocksChanged);
		return true;
	}

	/// <summary>
	/// The credits a reset of this weapon's tree pays back, before the fee: the price paid for each node at its
	/// purchase. Nodes of an older save without a saved price count with the current price.
	/// </summary>
	public int GetResetRefund(string weaponPath)
	{
		int refund = 0;
		for (int i = 0; i < GetSkills(weaponPath).Count; i++)
		{
			refund += _paid[weaponPath][i] ?? SkillTree.Prices[i];
		}

		return refund;
	}

	/// <summary>True when the weapon has a bought node and the credits plus the refund cover the reset fee.</summary>
	public bool CanResetTree(string weaponPath)
	{
		return GetSkills(weaponPath).Count > 0 && Credits + GetResetRefund(weaponPath) >= SkillTree.ResetFee;
	}

	/// <summary>
	/// Removes every node of this weapon's tree, pays the node prices back and takes the reset fee, which is set
	/// off against the refund. Returns false and changes nothing when <see cref="CanResetTree"/> is false.
	/// </summary>
	public bool TryResetTree(string weaponPath)
	{
		if (!CanResetTree(weaponPath))
		{
			return false;
		}

		Credits += GetResetRefund(weaponPath) - SkillTree.ResetFee;
		_skills.Remove(weaponPath);
		_paid.Remove(weaponPath);
		Save();
		EmitSignal(SignalName.CreditsChanged, Credits);
		EmitSignal(SignalName.UnlocksChanged);
		return true;
	}

	/// <summary>Applies the bought passive upgrades to the stats. Call once at run start.</summary>
	public void ApplyPassivesTo(PlayerStats stats)
	{
		Catalog.ApplyTo(stats, _passiveLevels);
	}

	/// <summary>The shop contents: every starter weapon, then every passive upgrade, with price and state.</summary>
	public List<PurchaseEntry> GetPurchaseList()
	{
		var list = new List<PurchaseEntry>();

		for (int i = 0; i < Catalog.StarterWeapons.Length; i++)
		{
			PackedScene scene = Catalog.StarterWeapons[i];
			var weapon = scene.Instantiate<Weapon>();
			string name = weapon.WeaponName;
			Texture2D icon = weapon.Icon;
			weapon.Free();

			bool owned = IsStarterUnlocked(i);
			int price = i == 0 ? 0 : Catalog.StarterWeaponPrices[i];
			list.Add(new PurchaseEntry
			{
				IsStarterWeapon = true,
				Index = i,
				Name = name,
				Icon = icon,
				Price = price,
				Owned = owned,
				CanBuy = !owned && Credits >= price,
				IsSelected = scene.ResourcePath == SelectedStarterPath || (i == 0 && SelectedStarterPath == ""),
			});
		}

		foreach (PassiveKind kind in Enum.GetValues<PassiveKind>())
		{
			int level = _passiveLevels[(int)kind];
			int max = Catalog.MaxLevel[(int)kind];
			bool maxed = level >= max;
			int price = maxed ? 0 : Catalog.GetCost(kind, level);
			list.Add(new PurchaseEntry
			{
				Index = (int)kind,
				Name = Catalog.PassiveNames[(int)kind],
				Price = price,
				Owned = maxed,
				Level = level,
				MaxLevel = max,
				CanBuy = !maxed && Credits >= price,
			});
		}

		return list;
	}

	private void Load()
	{
		try
		{
			string file = ProjectSettings.GlobalizePath(_savePath);
			if (!File.Exists(file))
			{
				return;
			}

			SaveData data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(file))
				?? throw new JsonException("Speicherdatei ist leer.");

			// Validate everything before assigning, so a bad file leaves the clean start state.
			var unlocked = new HashSet<string>();
			foreach (string path in data.UnlockedStarters ?? Array.Empty<string>())
			{
				if (!string.IsNullOrEmpty(path))
				{
					unlocked.Add(path);
				}
			}

			var levels = new int[_passiveLevels.Length];
			int[] saved = data.PassiveLevels ?? Array.Empty<int>();
			for (int i = 0; i < levels.Length && i < saved.Length; i++)
			{
				levels[i] = Math.Clamp(saved[i], 0, Catalog.MaxLevel[i]);
			}

			Dictionary<string, List<SkillSide>> skills = ReadSkills(data.SkillTrees);
			foreach ((string path, List<int?> prices) in ReadPaid(data.SkillPrices, skills))
			{
				_paid[path] = prices;
			}

			foreach ((string path, List<SkillSide> bought) in skills)
			{
				_skills[path] = bought;
			}

			Credits = Math.Max(0, data.Credits);
			foreach (string path in unlocked)
			{
				_unlockedStarters.Add(path);
			}

			_passiveLevels = levels;
			string selected = data.SelectedStarter ?? "";
			bool selectedValid = selected == "" || unlocked.Contains(selected) || IsPen(selected);
			SelectedStarterPath = selectedValid ? selected : "";
		}
		catch (Exception e)
		{
			GD.PushError($"MetaProgress: Speicherdatei konnte nicht gelesen werden, starte mit 0 Credits: {e.Message}");
			Credits = 0;
			_unlockedStarters.Clear();
			_skills.Clear();
			_paid.Clear();
			_unreadSkills.Clear();
			_unreadPrices.Clear();
			_passiveLevels = new int[_passiveLevels.Length];
			SelectedStarterPath = "";
		}
	}

	// Entries of unknown weapons are kept raw in _unreadSkills. In a known entry, the nodes before the first bad
	// value stay and the rest is cut, so one bad value never costs the whole tree.
	private Dictionary<string, List<SkillSide>> ReadSkills(JsonElement? saved)
	{
		var skills = new Dictionary<string, List<SkillSide>>();
		if (saved is not { ValueKind: JsonValueKind.Object } trees)
		{
			return skills;
		}

		foreach (JsonProperty entry in trees.EnumerateObject())
		{
			if (SkillTree.Find(entry.Name) == null)
			{
				_unreadSkills[entry.Name] = entry.Value;
				continue;
			}

			if (entry.Value.ValueKind != JsonValueKind.Array)
			{
				continue;
			}

			var bought = new List<SkillSide>();
			foreach (JsonElement element in entry.Value.EnumerateArray())
			{
				int node = bought.Count + 1;
				if (node > SkillTree.NodeCount
					|| element.ValueKind != JsonValueKind.Number
					|| !element.TryGetInt32(out int side)
					|| side < 0
					|| side >= SkillTree.SideCount(node))
				{
					break;
				}

				bought.Add((SkillSide)side);
			}

			if (bought.Count > 0)
			{
				skills[entry.Name] = bought;
			}
		}

		return skills;
	}

	// The saved price of every bought node; a missing or bad value stays null, so the current price counts for it.
	// Prices of unknown weapons are kept raw in _unreadPrices.
	private Dictionary<string, List<int?>> ReadPaid(JsonElement? saved, Dictionary<string, List<SkillSide>> skills)
	{
		var paid = new Dictionary<string, List<int?>>();
		foreach ((string path, List<SkillSide> bought) in skills)
		{
			paid[path] = new List<int?>(new int?[bought.Count]);
		}

		if (saved is not { ValueKind: JsonValueKind.Object } prices)
		{
			return paid;
		}

		foreach (JsonProperty entry in prices.EnumerateObject())
		{
			if (SkillTree.Find(entry.Name) == null)
			{
				_unreadPrices[entry.Name] = entry.Value;
			}
			else if (paid.TryGetValue(entry.Name, out List<int?> list) && entry.Value.ValueKind == JsonValueKind.Array)
			{
				int node = 0;
				foreach (JsonElement element in entry.Value.EnumerateArray().Take(list.Count))
				{
					if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int price) && price >= 0)
					{
						list[node] = price;
					}

					node++;
				}
			}
		}

		return paid;
	}

	private bool IsPen(string path)
	{
		return Catalog.StarterWeapons.Length > 0 && Catalog.StarterWeapons[0].ResourcePath == path;
	}

	private void Save()
	{
		try
		{
			var trees = new Dictionary<string, object>();
			foreach ((string path, JsonElement raw) in _unreadSkills)
			{
				trees[path] = raw;
			}

			foreach ((string path, List<SkillSide> bought) in _skills)
			{
				trees[path] = bought;
			}

			var prices = new Dictionary<string, object>();
			foreach ((string path, JsonElement raw) in _unreadPrices)
			{
				prices[path] = raw;
			}

			foreach ((string path, List<int?> paid) in _paid)
			{
				prices[path] = paid;
			}

			var data = new SaveData
			{
				Credits = Credits,
				UnlockedStarters = new List<string>(_unlockedStarters).ToArray(),
				SelectedStarter = SelectedStarterPath,
				PassiveLevels = _passiveLevels,
				SkillTrees = JsonSerializer.SerializeToElement(trees),
				SkillPrices = JsonSerializer.SerializeToElement(prices),
			};

			string file = ProjectSettings.GlobalizePath(_savePath);
			string temp = file + ".tmp";
			File.WriteAllText(temp, JsonSerializer.Serialize(data));
			File.Move(temp, file, true);
		}
		catch (Exception e)
		{
			GD.PushError($"MetaProgress: Speichern fehlgeschlagen: {e.Message}");
		}
	}
}
