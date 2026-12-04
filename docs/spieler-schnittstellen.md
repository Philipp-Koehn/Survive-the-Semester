# Spieler- und UI-Schnittstellen (Stand: 04.12.2026)

> Written for: das Team. Menü und Ingame-Interface liegen seit dem 03.12.2026 bei Philipp.

## Screens

| Screen | Datei | Skript |
|---|---|---|
| Hauptmenü (Startszene) | `scenes/ui/hauptmenue.tscn` | `scripts/ui/MainMenu.cs` |
| Upgrade-Shop (Sprechstunde) | `scenes/ui/shop.tscn` | `scripts/ui/Shop.cs` |
| HUD | `scenes/ui/hud.tscn`, letzter Knoten in `main.tscn` | `scripts/ui/Hud.cs` |
| Level-Up-Auswahl | Teil von `hud.tscn` | `scripts/ui/LevelUpPanel.cs` |
| Niederlage und Sieg | Teil von `hud.tscn` | `scripts/ui/EndScreen.cs` |
| Boss-Leiste, Boss-Warnung, Ortsanzeige | Teil von `hud.tscn` | `scripts/ui/BossDisplay.cs` |
| Kaffee-Buff und Becher-Cooldown | Teil von `hud.tscn` | `scripts/ui/BuffDisplay.cs` |
| Pausenmenü | Teil von `hud.tscn` | `scripts/ui/PauseMenu.cs` |
| Einstellungen (Hauptmenü und Pause) | `scenes/ui/einstellungen.tscn` | `scripts/ui/SettingsPanel.cs`, `GameSettings.cs` |

Aussehen: `assets/ui/theme.tres` (Schrift Jersey 10, Lizenz liegt daneben). Neue Screens bitte mit diesem Theme bauen.

## Shop

Der Shop zeigt, was `MetaProgress.GetPurchaseList()` liefert. Preise und Namen stehen in `data/Player/PassiveUpgrades.tres`; die Spalte für Waffengrafik fehlt noch (Fabian, `Shop.AddRow`). Der Händler ist `assets/ui/professor.png`.

## Run-Ende

- `RunManager` gibt `RunEnded(won, level, week, credits)` aus, beim Tod und nach `WaveManager.SemesterFinished`. Das Spiel ist dann pausiert.
- `RunManager.LeaveToMenu()` hebt die Pause auf und lädt `MainMenuScenePath`.
- Ohne Endscreen (`HasEndScreen` ist false) wechselt der Tod nach `LeaveDelay` Sekunden selbst ins Menü.

## Pause

- Esc öffnet und schließt das Pausenmenü. Es öffnet nur, wenn `GetTree().Paused` false ist, also nie über Level-Up-Auswahl oder Endscreen.
- Kommt währenddessen `OptionsOffered` oder `RunEnded`, verschwindet das Menü und die Pause bleibt beim neuen Besitzer.
- Wer das Spiel selbst pausiert und dabei ein eigenes Fenster zeigt, braucht nichts weiter zu tun.
- "Hauptmenü" ruft `RunManager.LeaveToMenu()` auf; der abgebrochene Run gibt keine Credits.

## Einstellungen

- Gespeichert in `user://settings.cfg`: `[audio] master_volume` (0 bis 1) und `[video] fullscreen`.
- Die Lautstärke geht auf den Master-Bus. Eigene Busse sollten über `Master` laufen, damit der Regler weiter wirkt.

## Signale für Anzeigen

| Signal | Wann |
|---|---|
| `PlayerStats.VitalsChanged` | Leben, Schild oder Maximum geändert |
| `PlayerStats.Died` | Leben 0 |
| `ExperienceSystem.XpChanged(xp, xpNeeded, level)` | XP oder Level geändert |
| `UpgradeManager.OptionsOffered` | Level-Up-Auswahl öffnet, Optionen in `Offered` |
| `UpgradeManager.ChoiceClosed` | Auswahl gewählt oder verworfen |
| `WaveManager.BossWarning`, `BossSpawned`, `LocationChanged` | Warnung, Boss-Leiste, Ortsanzeige (`BossDisplay`) |
| `Boss.HealthChanged(health, maxHealth)` | Stand und Maximum der Boss-Leiste |

Ohne Signal liest die Buff-Anzeige `PlayerStats.BuffTimeLeft`, `IsBuffActive` und `Weapon.CooldownLeft` jeden Frame.

## Offen: Grafik für Waffen und Upgrades (Fabian)

Waffen-Slots und Level-Up-Karten zeigen bisher nur Namen als Text. Icons kommen in `AddSlot` (`Hud.cs`) und `CreateCard` (`LevelUpPanel.cs`) dazu.

## Offen: Menümusik (Tim)

In `scripts/audio/SoundManager.cs` die Zeile `MusikFuerSzene("hauptmenue", "menu_musik");` einkommentieren und eine zweite für den Shop ergänzen: `MusikFuerSzene("shop", "menu_musik");`. Beide Szenennamen passen. Klick- und Hover-Sound funktionieren schon.

## Waffen-Slots

- `WeaponInventory` (Kind des Spielers): `Weapons`, `ActiveIndex`, `Count`, `MaxSlots` (3).
- Jede `Weapon`: `WeaponName`, `Level`, `HasUltimate`.

## Eingaben

| Aktion | Taste |
|---|---|
| `move_left`, `move_right`, `move_up`, `move_down` | WASD und Pfeiltasten |
| `weapon_1` bis `weapon_3` | Zahlentasten 1 bis 3 |
| `weapon_next`, `weapon_prev` | Mausrad |
| `upgrade_pick_1` bis `upgrade_pick_3` | Zahlentasten 1 bis 3, nur während der Auswahl |
| `debug_level_up` | Taste 9, nur zum Testen |

Die Aktionen stehen in `project.godot` im Abschnitt `[input]`. Die Debug-Tasten 8 und 0 für den Shop gibt es noch, sie werden mit Story 020 entfernt.
