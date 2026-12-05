extends SceneTree
# Test Story 035: Geld-Logik des Skilltrees (Kauf, Reset, Laden), Ultimate-Freischaltung, Füllkarten, Zwei-Klick-Kauf im Shop.
# Aufruf aus dem Projektordner (nach "dotnet build"):
#   Godot --headless --path . --quit-after 3000 -s res://tests/integration/spieler/skilltree_test.gd
# Ohne die Zeile "ERGEBNIS:" am Ende ist der Lauf nicht durchgelaufen und gilt als fehlgeschlagen.
# Der echte Spielstand wird nie angefasst: jedes MetaProgress bekommt eine eigene Datei unter user://test_saves/,
# und der Test prüft am Ende, dass user://meta_progress.json unverändert ist.
# Zustände von MetaProgress.GetNodeState: 0 Owned, 1 NotChosen, 2 Locked, 3 TooExpensive, 4 Buyable.

const DIR := "user://test_saves/"
const REAL := "user://meta_progress.json"
const PEN := "res://scenes/Player/Weapons/Pen.tscn"
const LAPTOP := "res://scenes/Player/Weapons/Laptop.tscn"
const GONE := "res://scenes/Player/Weapons/Gone.tscn"
const SHOP := "res://scenes/ui/shop.tscn"
const OWNED := 0
const NOT_CHOSEN := 1
const LOCKED := 2
const TOO_EXPENSIVE := 3
const BUYABLE := 4

var data_tree: Resource
var prices: PackedInt32Array
var fee: int
var real_before := ""
var checks := 0
var fails := 0
var main: Node


func _initialize() -> void:
	if FileAccess.file_exists(REAL):
		real_before = FileAccess.get_file_as_string(REAL)
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(DIR))
	data_tree = load("res://data/Player/SkillTree.tres")
	prices = data_tree.get("Prices")
	fee = data_tree.get("ResetFee")
	_run()


func _finalize() -> void:
	var dir := DirAccess.open(DIR)
	if dir != null:
		for f in dir.get_files():
			dir.remove(f)
	dir = null  # offenes Verzeichnis lässt sich unter Windows nicht löschen
	DirAccess.remove_absolute(ProjectSettings.globalize_path(DIR))


func _run() -> void:
	_test_buy_rules()
	_test_reset()
	_test_paid_price_survives_price_change()
	_test_loading()
	await _test_shop_two_clicks()
	await _test_ultimate_and_fillers()
	var real_after := FileAccess.get_file_as_string(REAL) if FileAccess.file_exists(REAL) else ""
	_check("Der echte Spielstand ist unverändert", real_after == real_before)
	_finish()


# --- Kauf ---

func _test_buy_rules() -> void:
	var m := _meta("kauf_vorgaenger.json", _json(1000))
	_check("Kauf: Stufe 2 ist ohne Stufe 1 gesperrt", m.call("GetNodeState", PEN, 2, 0) == LOCKED)
	_check("Kauf: Stufe 4 ist ohne die Stufen davor gesperrt", m.call("GetNodeState", PEN, 4, 0) == LOCKED)
	_check("Kauf: Waffe ohne Baum wird abgelehnt", not m.call("TryBuyNode", GONE, 0))
	_check("Kauf: abgelehnter Kauf ändert die Credits nicht", m.get("Credits") == 1000)

	m = _meta("kauf_zu_teuer.json", _json(prices[0] - 1))
	_check("Kauf: zu wenig Credits ist 'zu teuer'", m.call("GetNodeState", PEN, 1, 0) == TOO_EXPENSIVE)
	_check("Kauf: einen Credit zu wenig wird abgelehnt", not m.call("TryBuyNode", PEN, 0))
	_check("Kauf: ohne genug Credits bleiben Credits unverändert", m.get("Credits") == prices[0] - 1)
	_check("Kauf: ohne genug Credits bleibt der Baum leer", m.call("GetResetRefund", PEN) == 0 and _saved_tree("kauf_zu_teuer.json", PEN) == [])

	m = _meta("kauf_genau.json", _json(prices[0]))
	_check("Kauf: Preis genau gleich den Credits ist kaufbar", m.call("GetNodeState", PEN, 1, 0) == BUYABLE)
	_check("Kauf: Preis genau gleich den Credits klappt", m.call("TryBuyNode", PEN, 0))
	_check("Kauf: danach 0 Credits", m.get("Credits") == 0)
	_check("Kauf: gewählte Seite ist gekauft, die andere nicht gewählt",
		m.call("GetNodeState", PEN, 1, 0) == OWNED and m.call("GetNodeState", PEN, 1, 1) == NOT_CHOSEN)
	_check("Kauf: gespeichert sind Seite und gezahlter Preis",
		_saved_tree("kauf_genau.json", PEN) == [0] and _saved_prices("kauf_genau.json", PEN) == [prices[0]])

	m = _meta("kauf_ultimate.json", _json(1000))
	for node in 3:
		_check("Kauf: Stufe %d mit Seite B" % (node + 1), m.call("TryBuyNode", PEN, 1))
	_check("Kauf: die Ultimate hat keine Seite B", m.call("GetNodeState", PEN, 4, 1) == LOCKED)
	var before: int = m.get("Credits")
	_check("Kauf: Seite B der Ultimate wird abgelehnt", not m.call("TryBuyNode", PEN, 1))
	_check("Kauf: abgelehnte Seite B ändert die Credits nicht", m.get("Credits") == before)
	_check("Kauf: Seite A der Ultimate klappt", m.call("TryBuyNode", PEN, 0))
	_check("Kauf: ein vollständiger Baum nimmt keinen Kauf mehr an", not m.call("TryBuyNode", PEN, 0))
	_check("Kauf: Reihenfolge im Spielstand", _saved_tree("kauf_ultimate.json", PEN) == [1, 1, 1, 0])


# --- Reset ---

func _test_reset() -> void:
	var m := _meta("reset_rueckzahlung.json", _json(1000))
	m.call("TryBuyNode", PEN, 0)
	m.call("TryBuyNode", PEN, 1)
	var refund: int = prices[0] + prices[1]
	var credits: int = m.get("Credits")
	_check("Reset: Rückzahlung ist die Summe der Knotenpreise", m.call("GetResetRefund", PEN) == refund)
	_check("Reset klappt", m.call("TryResetTree", PEN))
	_check("Reset: Credits plus Rückzahlung minus Gebühr", m.get("Credits") == credits + refund - fee)
	_check("Reset: der Baum ist leer", m.call("GetNodeState", PEN, 1, 0) == BUYABLE and m.call("GetResetRefund", PEN) == 0)
	_check("Reset: gespeichert", _saved_tree("reset_rueckzahlung.json", PEN) == [] and int(_saved("reset_rueckzahlung.json")["Credits"]) == credits + refund - fee)

	# Grenzfall: Credits + Rückzahlung = Gebühr
	m = _meta("reset_grenze.json", _json(fee))
	m.call("TryBuyNode", PEN, 0)
	_check("Reset Grenzfall: Credits + Rückzahlung = Gebühr", int(m.get("Credits")) + int(m.call("GetResetRefund", PEN)) == fee)
	_check("Reset Grenzfall: erlaubt", m.call("CanResetTree", PEN) and m.call("TryResetTree", PEN))
	_check("Reset Grenzfall: danach 0 Credits", m.get("Credits") == 0)

	# Einen Credit darunter
	m = _meta("reset_zu_wenig.json", _json(fee - 1))
	m.call("TryBuyNode", PEN, 0)
	var left: int = m.get("Credits")
	_check("Reset knapp darunter: nicht erlaubt", not m.call("CanResetTree", PEN) and not m.call("TryResetTree", PEN))
	_check("Reset knapp darunter: nichts ändert sich", m.get("Credits") == left and m.call("GetNodeState", PEN, 1, 0) == OWNED)

	# Ohne gekaufte Knoten
	m = _meta("reset_leer.json", _json(1000))
	_check("Reset ohne gekaufte Knoten wird abgelehnt", not m.call("CanResetTree", PEN) and not m.call("TryResetTree", PEN))
	_check("Reset ohne gekaufte Knoten: Credits unverändert", m.get("Credits") == 1000)


# Teil 1: der gezahlte Preis zählt, nicht der aktuelle.
func _test_paid_price_survives_price_change() -> void:
	var m := _meta("preis_aenderung.json", _json(1000))
	m.call("TryBuyNode", PEN, 0)
	var paid: int = prices[0]
	var dearer := _tree_with_prices(2)
	var m2 := _meta_on("preis_aenderung.json", dearer)
	_check("Preisänderung: Rückzahlung ist der gezahlte Preis", m2.call("GetResetRefund", PEN) == paid)
	m2.call("TryBuyNode", PEN, 0)
	var paid2: int = prices[1] * 2
	_check("Preisänderung: neuer Kauf zahlt den neuen Preis", _saved_prices("preis_aenderung.json", PEN) == [paid, paid2])
	var credits: int = m2.get("Credits")
	m2.call("TryResetTree", PEN)
	_check("Preisänderung: Reset zahlt beide gezahlten Preise zurück", m2.get("Credits") == credits + paid + paid2 - fee)

	# Alter Spielstand ohne gespeicherte Preise: die aktuellen Preise gelten.
	var old := _json(1000, {PEN: [0, 1]})
	m = _meta("preis_alt.json", old)
	_check("Alter Stand: lädt, Knoten sind gekauft", m.call("GetNodeState", PEN, 1, 0) == OWNED and m.call("GetNodeState", PEN, 2, 1) == OWNED)
	_check("Alter Stand: Rückzahlung mit den aktuellen Preisen", m.call("GetResetRefund", PEN) == prices[0] + prices[1])
	m = _meta("preis_alt.json", old, dearer)
	_check("Alter Stand: ändert sich der Preis, gilt der neue", m.call("GetResetRefund", PEN) == (prices[0] + prices[1]) * 2)
	m.call("TryBuyNode", PEN, 0)
	_check("Alter Stand: ein neuer Kauf mischt alt und neu", m.call("GetResetRefund", PEN) == (prices[0] + prices[1]) * 2 + prices[2] * 2)
	var saved := _saved_prices("preis_alt.json", PEN)
	_check("Alter Stand: gespeichert wird null für alte, der Preis für neue Knoten", saved == [null, null, prices[2] * 2])


# --- Laden ---

func _test_loading() -> void:
	var m := _meta("laden_alt.json", '{"Credits":123,"UnlockedStarters":[],"SelectedStarter":"","PassiveLevels":[0,0,0]}')
	_check("Laden: Stand ohne SkillTrees behält die Credits", m.get("Credits") == 123)
	_check("Laden: Stand ohne SkillTrees hat keine Knoten", m.call("GetResetRefund", PEN) == 0 and not m.call("CanResetTree", PEN))

	m = _meta("laden_abgeschnitten.json", _json(500, {PEN: [0, 5, 1]}))
	_check("Laden: abgeschnittener Eintrag behält Knoten 1", m.call("GetNodeState", PEN, 1, 0) == OWNED)
	_check("Laden: abgeschnittener Eintrag verliert den Rest", m.call("GetResetRefund", PEN) == prices[0])
	_check("Laden: abgeschnittener Eintrag kostet keine Credits", m.get("Credits") == 500)
	m.call("AddCredits", 1)
	_check("Laden: gespeichert ist [0]", _saved_tree("laden_abgeschnitten.json", PEN) == [0])

	m = _meta("laden_unbekannt.json", _json(500, {GONE: [1, 0], PEN: [0]}, {GONE: [50, 60]}))
	m.call("AddCredits", 1)
	_check("Laden: unbekannte Waffe bleibt beim Speichern erhalten", _saved_tree("laden_unbekannt.json", GONE) == [1, 0])
	_check("Laden: ihre Preise bleiben auch erhalten", _saved_prices("laden_unbekannt.json", GONE) == [50, 60])
	_check("Laden: die bekannte Waffe daneben bleibt", _saved_tree("laden_unbekannt.json", PEN) == [0])

	var empty: Resource = load("res://scripts/Player/SkillTree.cs").new()
	m = _meta("laden_ohne_baum.json", _json(500, {PEN: [0, 0]}, {PEN: [70, 120]}), empty)
	_check("Fehlende SkillTree.tres: Credits bleiben", m.get("Credits") == 500)
	_check("Fehlende SkillTree.tres: nichts ist kaufbar", not m.call("TryBuyNode", PEN, 0))
	m.call("AddCredits", 1)
	_check("Fehlende SkillTree.tres: Credits im Spielstand", int(_saved("laden_ohne_baum.json")["Credits"]) == 501)
	_check("Fehlende SkillTree.tres: gekaufte Knoten und Preise bleiben im Spielstand",
		_saved_tree("laden_ohne_baum.json", PEN) == [0, 0] and _saved_prices("laden_ohne_baum.json", PEN) == [70, 120])


# --- Shop: Zwei-Klick-Kauf ---

func _test_shop_two_clicks() -> void:
	var path: String = data_tree.get("Weapons")[0].Weapon.resource_path
	var meta := _meta("shop.json", _json(prices[0] + prices[1] + prices[2] - 1))
	meta.call("MakeCurrent")
	var shop: Node = load(SHOP).instantiate()
	root.add_child(shop)
	await _frames(3)
	shop.get_node("%SkillTreeButton").pressed.emit()
	await _frames(3)
	var nodes: Control = shop.get_node("%Nodes")
	var cards := nodes.get_children().filter(func(c): return c is Button)
	var info: Control = nodes.get_children().filter(func(c): return c is PanelContainer)[0]
	var speech: Label = shop.get_node("%TreeSpeech")
	var reset: Button = shop.get_node("%ResetButton")
	var start: int = meta.get("Credits")
	_check("Shop: 7 Knoten (3 Paare und die Ultimate)", cards.size() == 7)

	cards[0].pressed.emit()
	_check("Shop: der erste Klick kauft nicht", meta.get("Credits") == start and meta.call("GetNodeState", path, 1, 0) == BUYABLE)
	_check("Shop: der erste Klick armiert den Knoten", cards[0].theme_type_variation == &"SkillNodeArmed" and "Sicher" in speech.text)
	cards[0].pressed.emit()
	_check("Shop: der zweite Klick kauft", meta.get("Credits") == start - prices[0] and meta.call("GetNodeState", path, 1, 0) == OWNED)
	_check("Shop: gekaufter Knoten sieht gekauft aus", cards[0].theme_type_variation == &"SkillNodeOwned")

	# Die Armierung verfällt, wenn der Fokus den Knoten verlässt.
	cards[2].grab_focus()
	cards[2].pressed.emit()
	_check("Shop: Knoten 2 ist armiert", cards[2].theme_type_variation == &"SkillNodeArmed")
	reset.grab_focus()
	_check("Shop: Fokus weg, Armierung verfällt", cards[2].theme_type_variation == &"SkillNode" and not info.visible)
	cards[2].pressed.emit()
	_check("Shop: danach braucht der Kauf wieder zwei Klicks", meta.get("Credits") == start - prices[0] and cards[2].theme_type_variation == &"SkillNodeArmed")

	# Mit Tastaturfokus bleiben Armierung und Info-Kasten beim Verlassen der Maus.
	cards[2].grab_focus()
	cards[2].mouse_exited.emit()
	_check("Shop: Maus weg bei Fokus, Armierung und Info bleiben", cards[2].theme_type_variation == &"SkillNodeArmed" and info.visible)

	# Ohne Fokus verfällt die Armierung beim Verlassen der Maus.
	reset.grab_focus()
	cards[2].pressed.emit()
	_check("Shop: wieder armiert", cards[2].theme_type_variation == &"SkillNodeArmed" and info.visible)
	cards[2].mouse_exited.emit()
	_check("Shop: Maus weg ohne Fokus, Armierung und Info verfallen", cards[2].theme_type_variation == &"SkillNode" and not info.visible)

	cards[2].pressed.emit()
	cards[2].pressed.emit()
	_check("Shop: Knoten 2 gekauft", meta.get("Credits") == start - prices[0] - prices[1] and meta.call("GetNodeState", path, 2, 0) == OWNED)

	# Der Hinweis nennt den wirklichen Grund.
	cards[4].pressed.emit()
	_check("Shop: zu teuer sagt, dass die Credits nicht reichen", "Credits" in speech.text and cards[4].theme_type_variation == &"SkillNodeLocked")
	_check("Shop: zu teuer wird nicht armiert und nicht gekauft", meta.get("Credits") == prices[2] - 1)
	cards[6].pressed.emit()
	_check("Shop: gesperrt sagt 'der Reihe nach'", "Reihe" in speech.text)
	cards[1].pressed.emit()
	_check("Shop: nicht gewählte Seite sagt 'anders entschieden'", "anders" in speech.text)
	cards[0].pressed.emit()
	_check("Shop: gekaufter Knoten sagt 'schon'", "schon" in speech.text)

	shop.queue_free()
	await _frames(2)


# --- Ultimate-Freischaltung und Füllkarten im Run ---

func _test_ultimate_and_fillers() -> void:
	var meta := _meta("run.json", _json(0, {LAPTOP: [0, 0, 0, 0]}, null, [LAPTOP]))
	meta.call("MakeCurrent")
	main = load("res://main.tscn").instantiate()
	for n in ["WaveManager", "EnemySpawner"]:
		var node = main.get_node(n)
		main.remove_child(node)
		node.free()
	root.add_child(main)
	await _frames(5)
	var player := main.get_node("PlayerController")
	var inventory := player.get_node("WeaponInventory")
	var upgrades := player.get_node("UpgradeManager")
	var stats := player.get_node("PlayerStats")
	upgrades.set("OptionCount", 10)

	inventory.call("TryAddWeapon", load(PEN))
	inventory.call("TryAddWeapon", load(PEN))
	var weapons: Array = inventory.get_children().filter(func(c): return not c.is_queued_for_deletion())
	_check("Run: Laptop mit gekauftem Baum und zwei Stifte ohne Baum", weapons.size() == 3 and weapons[0].get("IsUltimateUnlocked") and not weapons[1].get("IsUltimateUnlocked"))
	for w in weapons:
		while not w.get("IsMaxLevel"):
			w.call("LevelUp")

	var cards := await _offer(upgrades)
	_check("Ultimate: ohne Freischaltung wird sie nicht angeboten (nur der Laptop)", cards.size() == 1 and "Ultimatives Upgrade" in cards[0] and "Laptop" in cards[0])
	var pen: Node = weapons[1]
	var damage: int = pen.get("Damage")
	pen.call("ApplyUltimate")
	_check("Ultimate: ApplyUltimate wirkt ohne Freischaltung nicht", not pen.get("HasUltimate") and pen.get("Damage") == damage)
	_check("Ultimate: die Waffe endet bei Level 4", pen.get("Level") == pen.get("MaxLevel") and pen.get("IsMaxLevel"))
	upgrades.call("Choose", 0)
	_check("Ultimate: mit Freischaltung wirkt sie", weapons[0].get("HasUltimate"))

	# Nichts mehr zur Wahl: Pause machen und Nebenjob
	cards = await _offer(upgrades)
	_check("Füllkarten: Pause machen und Nebenjob", cards.size() == 2 and "Pause machen" in cards[0] and "Nebenjob" in cards[1])
	var heal: int = upgrades.get("BreakHeal")
	stats.call("TakeDamage", int(stats.get("MaxShield")) + heal + 5)
	var health: int = stats.get("Health")
	upgrades.call("Choose", 0)
	_check("Pause machen: heilt und füllt den Schild", stats.get("Health") == health + heal and stats.get("Shield") == stats.get("MaxShield"))

	cards = await _offer(upgrades)
	upgrades.call("Choose", 1)
	var side_job: int = upgrades.get("SideJobCredits")
	_check("Nebenjob: wird gesammelt", upgrades.get("SideJobCreditsEarned") == side_job)

	var run := player.get_node("RunManager")
	var before: int = meta.get("Credits")
	var expected: int = int(player.get_node("ExperienceSystem").get("Level")) * int(run.get("CreditsPerLevel")) + side_job
	stats.call("TakeDamage", 100000)
	await _frames(3)
	_check("Run-Ende: Nebenjob wird mit den Credits ausgezahlt", int(meta.get("Credits")) - before == expected)
	_check("Run-Ende: Auszahlung steht im Spielstand", int(_saved("run.json")["Credits"]) == before + expected)


# Öffnet ein Level-Up und gibt die Texte der angezeigten Karten zurück
func _offer(upgrades: Node) -> Array:
	upgrades.call("TriggerLevelUp")
	await _frames(3)
	return main.find_child("Cards", true, false).get_children().map(func(c): return c.text)


# --- Hilfen ---

# Spielstand als Text: Credits, Skilltrees (Pfad -> Seiten), optional gezahlte Preise, Startwaffen
func _json(credits: int, trees: Dictionary = {}, paid: Variant = null, starters: Array = []) -> String:
	var data := {"Credits": credits, "UnlockedStarters": starters, "SelectedStarter": starters[0] if not starters.is_empty() else "",
		"PassiveLevels": [0, 0, 0], "SkillTrees": trees}
	if paid != null:
		data["SkillPrices"] = paid
	return JSON.stringify(data)


# Neues MetaProgress mit eigener Datei; tree null nimmt die Daten aus data/Player/SkillTree.tres
func _meta(file: String, json: String, tree: Variant = null) -> RefCounted:
	_write(DIR + file, json)
	return _meta_on(file, tree)


# Neues MetaProgress auf einer vorhandenen Testdatei
func _meta_on(file: String, tree: Variant = null) -> RefCounted:
	var m: RefCounted = load("res://scripts/Player/MetaProgress.cs").new()
	m.call("Open", DIR + file, tree, null)
	return m


# Kopie der Skilltree-Daten mit allen Preisen mal factor
func _tree_with_prices(factor: int) -> Resource:
	var t := data_tree.duplicate()
	var scaled := PackedInt32Array()
	for p in prices:
		scaled.append(p * factor)
	t.set("Prices", scaled)
	return t


func _saved(file: String) -> Dictionary:
	return JSON.parse_string(FileAccess.get_file_as_string(DIR + file))


# Gekaufte Seiten einer Waffe aus dem Spielstand, als ints
func _saved_tree(file: String, weapon: String) -> Array:
	return _saved(file)["SkillTrees"].get(weapon, []).map(func(v): return int(v))


# Gezahlte Preise einer Waffe aus dem Spielstand, null bleibt null
func _saved_prices(file: String, weapon: String) -> Array:
	return _saved(file)["SkillPrices"].get(weapon, []).map(func(v): return null if v == null else int(v))


func _write(path: String, text: String) -> void:
	var f := FileAccess.open(path, FileAccess.WRITE)
	f.store_string(text)
	f.close()


func _frames(count: int) -> void:
	for i in count:
		await process_frame
		await physics_frame


func _check(text: String, ok: bool) -> void:
	checks += 1
	if not ok:
		fails += 1
	print("[%s] %s" % ["OK" if ok else "FEHLER", text])


func _finish() -> void:
	print("ERGEBNIS: %d Prüfungen, %d Fehler" % [checks, fails])
	quit(1 if fails > 0 else 0)
