# Spieler- und UI-Schnittstellen (Stand: 04.12.2026, Story 029 Schritt 1)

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

## Waffen-Skilltree (Story 029)

Konzept: `design/upgrade-konzept.md`. Die Shop-Seite ist Teil von `shop.tscn` (`scripts/ui/SkillTreePanel.cs`), erreichbar über "Waffen-Skilltree".

**Daten:** `data/Player/SkillTree.tres` (`SkillTree` > `WeaponSkillTree` je Waffe > 7 `SkillChoice`: 1A, 1B, 2A, 2B, 3A, 3B, Ultimate). Dort stehen Knotentitel, Preise (70/120/160/220), Reset-Gebühr (150), Namen, Beschreibungen und die Werte der Wahl 1 (`Stat`, `Value`). Beschreibungen sind fester Text: bei Wertänderungen mitpflegen.

**Spielstand:** `MetaProgress`: `GetSkills(szenenpfad)`, `TryBuyNode(szenenpfad, seite)`, `GetResetRefund`, `CanResetTree`, `TryResetTree`. In `meta_progress.json` neu: `SkillTrees` (Szenenpfad -> Seiten je Knoten, 0 = A, 1 = B). Alte Stände laden mit leeren Bäumen; unbekannte oder kaputte Einträge fallen weg. Waffenszenen nicht umbenennen. Zurückgezahlt werden die **aktuellen** Preise aus der Datenressource.

**Symbole:** Jede Spezial-Wahl hat `SkillChoice.Symbol` (`assets/weapons/skills/`, 128 px = 32 Spielpixel, mit Mipmaps). Shop: auf der Karte. Im Spiel zeigt `SkillSymbol.Show` es kurz an (je Elternknoten und Schlüssel höchstens eines, insgesamt höchstens 16); die Laptop-Zone zeichnet Virus und Backup selbst. Nur Optik.

**Im Run:** `WeaponInventory` gibt jeder Waffe beim Einsetzen einmal ihre Knoten (`Weapon.ApplySkills`).

| Abfrage an `Weapon` | Bedeutung |
|---|---|
| `HasSkill(knoten, SkillSide.A oder B)` | Knoten 1 bis 4 mit dieser Seite gekauft |
| `IsUltimateUnlocked` | Knoten 4 gekauft; nur dann bietet das Level-Up die Ultimate an |
| `EffectiveCooldown` | Abklingzeit mit Wahl 1, nie unter `MinCooldown` |
| `SkillDurationBonus` (protected) | Zusatzsekunden für Laptop-Zone und Kaffee-Buff |

Der Schadensbonus zählt beim Treffer (`PlayerStats.RollDamage(basis, faktor)`), gerundet wird einmal am Ende.

**Spezialeffekte (Schritt 2a und 2b, Stand 04.12.2026):** Alle 36 Wahlen wirken, die Spezialeffekte stehen in `design/upgrade-konzept.md`, 2.4. Neu in 2b: `PlayerStats.SetBuffExtras(krit, schadensfaktor)` (nach `ApplyBuff` aufrufen, endet mit dem Buff), `Weapon.ReduceCooldown(sekunden)` (protected, nie unter `MinCooldown` zwischen zwei Angriffen), `EraserThrow` (gemeinsamer Zustand eines Wurfs), `ConfettiField`, `CrumbTrail`.

- Alle Werte sind Exporte in der Gruppe "Skilltree" an den sechs Waffenklassen (`PenWeapon`, `CalculatorWeapon`, `LaptopWeapon`, `HolePunchWeapon`, `EraserWeapon`, `CoffeeWeapon`) (nicht in `SkillTree.tres`).
- `TimedSlow.Apply(gegner, id, faktor, dauer, farbe)`: befristete Bremse als Kind des Gegners, nutzt `Enemy.SetSpeedModifier`; die stärkste Bremse gilt.
- `BurnEffect.Apply(..., kind)`: je `kind` stapelt nichts, verschiedene Arten laufen nebeneinander (Brand `burn`, Tintenklecks `tinte`).
- `Weapon.RollHitDamage(true)` ist ein sicherer Krit, `Weapon.HitDamageWithoutCrit()` der Waffenschaden ohne Krit (Virus).

## Level-Up ohne Auswahl

Ist nichts mehr zur Wahl, bietet `UpgradeManager` zwei Karten: `UpgradeKind.Break` (`BreakHeal` Leben, Schild voll) und `UpgradeKind.SideJob` (`SideJobCredits`, im Run gesammelt in `SideJobCreditsEarned`, ausgezahlt vom `RunManager` am Run-Ende). Beide Werte sind Exporte am `UpgradeManager`. Ein abgebrochener Run zahlt auch diese Credits nicht aus.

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
