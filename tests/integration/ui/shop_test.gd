extends SceneTree
# Test Story 022: Upgrade-Shop mit dem Professor.
# Aufruf aus dem Projektordner (nach "dotnet build"):
#   Godot --headless --path . --quit-after 6000 -s res://tests/integration/ui/shop_test.gd
# Mit Screenshots (ohne --headless), Größe als Argument:
#   Godot --path . -s res://tests/integration/ui/shop_test.gd -- bild 1920x1080
# Ohne die Zeile "ERGEBNIS:" am Ende ist der Lauf nicht durchgelaufen und gilt als fehlgeschlagen.
# Der lokale Spielstand wird gesichert, durch einen Teststand ersetzt und am Ende wiederhergestellt.

const OUT := "res://production/qa/evidence/story-022-shop/"
const MENU := "res://scenes/ui/hauptmenue.tscn"
const SHOP := "res://scenes/ui/shop.tscn"
const SAVE := "user://meta_progress.json"

var shots := false
var size_name := "1152x648"
var checks := 0
var fails := 0
var old_save: Variant = null


func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	shots = "bild" in args
	for a in args:
		if "x" in a:
			size_name = a
	var parts := size_name.split("x")
	if shots:
		DisplayServer.window_set_size(Vector2i(int(parts[0]), int(parts[1])))
	if FileAccess.file_exists(SAVE):
		old_save = FileAccess.get_file_as_string(SAVE)
	_write(SAVE, '{"Credits":200,"UnlockedStarters":[],"SelectedStarter":"","PassiveLevels":[0,0,0]}')
	_run()


func _finalize() -> void:
	if old_save != null:
		_write(SAVE, old_save)
	else:
		DirAccess.remove_absolute(ProjectSettings.globalize_path(SAVE))


func _write(path: String, text: String) -> void:
	var f := FileAccess.open(path, FileAccess.WRITE)
	f.store_string(text)
	f.close()


func _run() -> void:
	change_scene_to_file(MENU)
	await _frames(10)
	_click(current_scene.get_node("%UpgradesButton"))
	await _frames(10)
	_check("Menü: Mausklick auf Upgrades öffnet den Shop", current_scene.scene_file_path == SHOP)
	_check("Shop: 200 Credits", _text("Credits") == "200 Credits")
	_check("Shop: drei Upgrades und fünf Startwaffen", _rows("Passives").size() == 3 and _rows("Starters").size() == 5)
	_check("Shop: Professor ist da", current_scene.find_child("Professor", true, false).texture != null)
	_check("Shop: erster Kauf-Knopf hat den Fokus", _button("Passives", 0).has_focus())
	_check("Shop: Preis aus den Daten", _button("Passives", 0).text == "Kaufen: 20")
	await _shot("1-shop")

	_key(KEY_ENTER)
	await _frames(5)
	_check("Upgrade kaufen per Tastatur: 180 Credits, Stufe 1", _text("Credits") == "180 Credits" and _state("Passives", 0) == "Stufe 1/10")
	_check("Nächste Stufe kostet mehr", _button("Passives", 0).text == "Kaufen: 30")

	_click(_button("Starters", 1))
	await _frames(5)
	_check("Taschenrechner freischalten: 30 Credits, gewählt", _text("Credits") == "30 Credits" and _state("Starters", 1) == "gewählt")
	_check("Stift ist nicht mehr gewählt", _state("Starters", 0) == "frei")

	_click(_button("Starters", 2))
	await _frames(5)
	_check("Zu teuer: nichts ändert sich", _text("Credits") == "30 Credits" and _state("Starters", 2) == "gesperrt")
	_check("Zu teuer: Professor sagt warum", _text("Speech") == "Dafür reichen Ihre Credits nicht.")
	_check("Zu teuer: Knopf ist als gesperrt erkennbar", _button("Starters", 2).theme_type_variation == &"ShopButtonLocked")
	await _shot("2-shop-gekauft")

	_click(_button("Starters", 0))
	await _frames(5)
	_check("Stift wieder wählbar", _state("Starters", 0) == "gewählt" and _state("Starters", 1) == "frei")
	_click(_button("Starters", 1))
	await _frames(5)

	var saved: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(SAVE))
	_check("Gespeichert: Credits, Stufe, Startwaffe",
		int(saved["Credits"]) == 30 and int(saved["PassiveLevels"][0]) == 1 and "Calculator" in saved["SelectedStarter"])

	_key(KEY_ESCAPE)
	await _frames(10)
	_check("Esc führt ins Hauptmenü", current_scene.scene_file_path == MENU)
	await _shot("3-hauptmenue")

	current_scene.get_node("%UpgradesButton").pressed.emit()
	await _frames(10)
	_check("Erneut geöffnet: Stand bleibt", _text("Credits") == "30 Credits" and _state("Starters", 1) == "gewählt")
	_click(current_scene.get_node("%BackButton"))
	await _frames(10)
	_check("Zurück-Knopf führt ins Hauptmenü", current_scene.scene_file_path == MENU)

	current_scene.get_node("%StartButton").pressed.emit()
	await _frames(20)
	var player := current_scene.get_node("PlayerController")
	var weapon: Node = player.get_node("WeaponInventory").get("Weapons")[0] if player.get_node("WeaponInventory").get("Weapons") != null else player.get_node("WeaponInventory").get_child(0)
	_check("Neuer Run: Startwaffe ist der Taschenrechner", "Calculator" in weapon.scene_file_path)
	_check("Neuer Run: Mehr Leben wirkt", player.get_node("PlayerStats").get("MaxHealth") == 110)

	print("ERGEBNIS: %d Prüfungen, %d FAIL" % [checks, fails])
	quit(1 if fails > 0 else 0)


func _text(name: String) -> String:
	return current_scene.get_node("%" + name).text


func _rows(list: String) -> Array:
	return current_scene.get_node("%" + list).get_children()


func _state(list: String, i: int) -> String:
	return _rows(list)[i].get_child(1).text


func _button(list: String, i: int) -> Button:
	return _rows(list)[i].get_child(2)


func _key(code: Key) -> void:
	for pressed in [true, false]:
		var ev := InputEventKey.new()
		ev.physical_keycode = code
		ev.keycode = code
		ev.pressed = pressed
		Input.parse_input_event(ev)


func _click(control: Control) -> void:
	var pos := control.get_global_rect().get_center()
	for pressed in [true, false]:
		var ev := InputEventMouseButton.new()
		ev.button_index = MOUSE_BUTTON_LEFT
		ev.position = pos
		ev.global_position = pos
		ev.pressed = pressed
		root.push_input(ev, true)


func _frames(n: int) -> void:
	for i in n:
		await process_frame


func _shot(name: String) -> void:
	if not shots:
		return
	await _frames(5)
	await RenderingServer.frame_post_draw
	var dir := ProjectSettings.globalize_path(OUT)
	DirAccess.make_dir_recursive_absolute(dir)
	root.get_texture().get_image().save_png(dir + "%s-%s.png" % [name, size_name])


func _check(text: String, ok: bool) -> void:
	checks += 1
	if not ok:
		fails += 1
	print(("OK   " if ok else "FAIL ") + text)
