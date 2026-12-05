# Balance: Waffen, Spielerwerte und Fortschritt

Story 009 · Stand 2026-11-16, Waffen Stand 2026-12-04 (Story 018, alle 6 Waffen; Laptop Story 023; Waffen-Level Story 028) · Werte aus den Szenen und Skripten gerechnet, nicht geschätzt.
Quellen: `Weapon.cs` mit `PenWeapon.cs`, `CalculatorWeapon.cs`, `LaptopWeapon.cs`, `HolePunchWeapon.cs`, `EraserWeapon.cs`, `EraserProjectile.cs`, `CoffeeWeapon.cs`, `PlayerStats.cs`,
`Pen/Calculator/Laptop/HolePunch/Eraser/Coffee.tscn`, `ExperienceSystem.cs`,
`PassiveUpgrades.tres`, `RunManager.cs`, Gegner nur gelesen (`scenes/enemies/*.tscn`, `WaveManager.cs`).

## 1. Waffen-DPS (Level 1 bis 4 und Ultimate)

Formel: Schaden = Basis + `DamagePerLevel` × (L − 1). Abklingzeit = max(0,15; Basis − 0,05 × (L − 1)).
Ultimate (nur auf Level 4): Schaden × 2, Reichweite × 1,5. DPS = Schaden / Abklingzeit.
Ausnahmen beim Schadensfaktor der Ultimate: Locher × 1,0 (dafür zwei Salven und Brand), Radiergummi × 1,0 (dafür Teilung).
Krit (10 % × Faktor 2) erhöht den Erwartungswert um ×1,10, Schadens-Multiplikator 1,0.

| Waffe | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|
| Stift (10, +10 pro Level, 2,0 s) | 10 / 2,00 = 5,00 | 20 / 1,95 = 10,26 | 30 / 1,90 = 15,79 | 40 / 1,85 = 21,62 | 80 / 1,85 = 43,24 |
| Taschenrechner (5, +2, 1,2 s), pro Gegner im Radius (100 / 115 / 130 / 145 px, Story 028) | 5 / 1,20 = 4,17 | 7 / 1,15 = 6,09 | 9 / 1,10 = 8,18 | 11 / 1,05 = 10,48 | 22 / 1,05 = 20,95 |
| Laptop (5, +2, 2,5 s), nur das Ziel, 350 px | 5 / 2,50 = 2,00 | 7 / 2,45 = 2,86 | 9 / 2,40 = 3,75 | 11 / 2,35 = 4,68 | 22 / 2,35 = 9,36 |
| Locher ganz nah (26, +10, 2,4 s), pro Gegner im Kegel (50° / 60° / 70° / 80°, Story 028) | 26 / 2,40 = 10,83 | 36 / 2,35 = 15,32 | 46 / 2,30 = 20,00 | 56 / 2,25 = 24,89 | 2 × 56 / 2,25 = 49,78, mit Brand 59,78 |
| Locher am Rand der Reichweite (30 %) | 8 / 2,40 = 3,33 | 11 / 2,35 = 4,68 | 14 / 2,30 = 6,09 | 17 / 2,25 = 7,56 | 2 × 17 / 2,25 = 15,11, mit Brand 25,11 |
| Radiergummi (6, +2, 1,8 s), pro getroffenem Gegner, 400 px | 6 / 1,80 = 3,33 | 8 / 1,75 = 4,57 | 10 / 1,70 = 5,88 | 12 / 1,65 = 7,27 | 12 / 1,65 = 7,27 |
| Radiergummi, gesamt bei vollen Treffern (2 / 3 / 4 / 5 seit Story 028, Ultimate 10) | 6,67 | 13,71 | 23,53 | 36,36 | 72,73 |
| Stift, gesamt bei Gegnern auf einer Linie (1 / 1 / 2 / 3 Gegner seit Story 028, Ultimate alle) | 5,00 | 10,26 | 31,58 | 64,86 | 43,24 je Gegner |
| Kaffeebecher | kein Schaden | kein Schaden | kein Schaden | kein Schaden | kein Schaden |

- Rollen: Der Stift ist der Boss-Töter, aus der Entfernung ab Level 2 die stärkste Waffe gegen ein einzelnes Ziel (direkt am Gegner ist der Locher stärker). Er tötet einen Standardgegner (10 HP) mit einem Treffer, einen Hausaufgaben-Stapel (40 HP) mit 4 (L2 und L3 mit 2, L4 mit 1), jeweils ohne die Wochen-Skalierung der Gegner. Er schafft aber nur etwa 0,5 Kills pro Sekunde und liegt damit schon ab Woche 1 unter der Spawnrate (0,67 pro Sekunde). Stehenbleiben reicht also nicht, Flächenschaden wird früh gebraucht.
- Der Taschenrechner ist die Waffe gegen Schwärme: Standardgegner nach 2 Pulsen, Deadline nach 1 Puls. Er schlägt den Stift schon ab 2 Gegnern im Radius, auf jeder Stufe.
- Der Laptop ist die Support-Waffe: bewusst wenig Schaden, dafür bremst er Gegner. Das gilt auch, wenn er die Startwaffe ist. Auf L1 braucht er 2 Treffer für einen Standardgegner, der zweite folgt nach 2,5 s.

### Laptop „Absturz“ (Story 023, Stand 2026-12-03)

Quellen: `LaptopWeapon.cs`, `CrashZoneChain.cs`, `Laptop.tscn`. Startwerte, noch nicht erprobt. Das Einfrieren aus Story 017 ist entfallen.

- Schießt auf einen Gegner in Reichweite und legt an der Trefferstelle eine Zone, die `ZoneDuration` = 2,0 s liegen bleibt. Sie bewegt sich nicht und entsteht auch, wenn das Ziel am Treffer stirbt.
- Gegner, deren Mittelpunkt in der Zone liegt, laufen mit `ZoneSpeedFactor` = 0,5 (auch im Sturmangriff), Bosse (Group `"bosses"`) mit `BossSpeedFactor` = 0,75. Wer die Zone verlässt, ist wieder normal schnell. Schießen und Helfer rufen kann er weiter.
- Ziel: zuerst Gegner, die in keiner Zone des Laptops stehen, davon der nächste. Stehen alle in Reichweite in einer Zone, der nächste. Zonen am Campus zählen dabei nicht.
- Die Bremse läuft über `Enemy.SetSpeedModifier`, Quelle ist ein Knoten je Schuss. Mehrere Zonen bremsen nicht doppelt, der kleinste Faktor gilt, auch gegenüber Zonen am Campus.
- Die Zonen sind Kinder der Waffe: Sie bleiben nach einem Waffenwechsel liegen und stehen in der Level-Up-Pause still.

| | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|
| Schaden | 5 | 7 | 9 | 11 | 22 |
| Cooldown | 2,50 s | 2,45 s | 2,40 s | 2,35 s | 2,35 s |
| Reichweite | 350 px | 350 px | 350 px | 350 px | 525 px |
| Zonenradius | 80 px | 100 px | 120 px | 140 px | 140 px |
| Zonen pro Schuss, höchstens | 1 | 1 | 1 | 2 (Story 028) | 4 |
| Anteil der Zeit, in der eine Zone liegt (2,0 s / Cooldown) | 80 % | 82 % | 83 % | 85 % | 85 % |
| Durchschnittstempo eines Bosses, der in jeder Zone stehen bleibt | 80 % | 80 % | 79 % | 79 % | 79 % |

- Die letzten beiden Zeilen sind Obergrenzen der Wirkung: Gegner laufen aus der Zone heraus. Bei 120 px/s und halbem Tempo braucht ein Standardgegner von der Mitte bis zum Rand 1,3 s (L1) bis 2,3 s (L4), wenn er geradeaus läuft.
- Die Zonendauer (2,0 s) ist kürzer als jeder Cooldown ohne Buff. Beim nächsten Schuss liegt dann keine Zone mehr, die Regel „Gegner außerhalb zuerst“ wirkt also erst, wenn der Cooldown unter 2,0 s fällt (mit Kaffee-Buff ab L2: 1,96 bis 1,88 s).

**Zone.** Radius `ZoneRadius` = 80 px plus `ZoneRadiusPerLevel` = 20 px je Level. Er wächst nicht mit der Reichweite. Auf der höchsten Level (L4, auch ohne Ultimate) springt die Kette einmal weiter (`MaxLevelJumps` = 1, Story 028), also zwei Zonen pro Schuss. **Schaden nimmt nur das Ziel**, die DPS gelten also für einen Gegner.

**Ultimate „Netzwerk-Absturz“.** Von der letzten Zone springt die Kette auf den nächsten Gegner (zum Mittelpunkt dieser Zone), dessen Mittelpunkt in keiner Zone der Kette liegt und höchstens `JumpRange` = 120 px vom Zonenrand entfernt ist (bei 140 px Radius also 260 px von der Mitte). Höchstens `MaxJumps` = 3 Sprünge, also 4 Zonen. Alle entstehen gleichzeitig. Die Ultimate gibt weiterhin Schaden × 2 und Reichweite × 1,5.

**Sichtbar (Platzhalter bis zur Grafik):** kurze blaue Linie zum Ziel, blaue durchscheinende Kreise unter den Gegnern für die Dauer der Zone, bei der Kette Linien zwischen den Zonenmitten.

### Locher, Radiergummi, Kaffeebecher (Story 018, Stand 2026-12-03)

Startwerte aus `waffen-konzept.md`, noch nicht erprobt.

**Locher (Schrotflinte, geändert am 03.12.2026).** Konfetti-Kegel von `ConeAngleDegrees` = 50° plus `ConeAnglePerLevel` = 10° je Level (50° / 60° / 70° / 80°, Story 028; vorher fest 60°) in Richtung des nächsten Gegners. Jeder Gegner, dessen Mittelpunkt im Kegel liegt, wird einmal getroffen, ein Schadenswurf pro Salve. Alle Entfernungen zählen vom Spieler bis zum Gegnerrand (Mittelpunktabstand minus Körperradius). Reichweite 140 px (am 04.12.2026 von 110 vergrößert), Ultimate 210 px. Voller Schaden bis `FullDamageDistance` = 45 px (Berührung = 28 px), dann linear bis `MinDamageFactor` = 0,3 an der Reichweitengrenze. Ultimate „Doppellochung“: zweite Salve nach `SecondSalvoDelay` = 0,25 s in dieselbe Richtung, mit eigenem Schadenswurf. Sie entfällt, wenn bis dahin eine andere Waffe gewählt ist. Die Ultimate-Werte gelten, wenn beide Salven treffen.

**Brand (nur Ultimate).** `BurnDamage` = 5 alle `BurnInterval` = 0,5 s, `BurnDuration` = 3 s (6 Ticks), Quellen `BurnEffect.cs`, `HolePunchWeapon.cs`. Der Brandschaden wird je Salve mit Schadens-Multiplikator, Buff und Krit gewürfelt. Er fällt nicht mit der Entfernung ab und stapelt nicht. Solange der Abstand zwischen zwei Treffern unter 3 s liegt, brennt das Ziel dauerhaft (10 DPS).

**Radiergummi.** Zuerst der am weitesten entfernte Gegner in Reichweite (400 px, Ultimate 600 px), dann der nächste im Umkreis `SearchRadius` = 200 px. `FlightSpeed` 450 px/s, `Lifetime` 2,5 s, `HitRadius` 16 px, höchstens `MaxHits` = 2 plus `MaxHitsPerLevel` = 1 je Level Treffer (2 / 3 / 4 / 5, Story 028; vorher fest 4), jeder Gegner einmal pro Wurf, ein Schadenswurf pro Wurf. Ohne nächstes Ziel fliegt es geradeaus, prallt von Wänden und Hindernissen ab und sucht weiter. Ultimate „Krümel-Teilung“: beim ersten Treffer `SplitCount` = 3 Teilstücke (`SplitSpreadDegrees` = 40°), je `SplitHits` = 3 Treffer, mit neuer Lebensdauer. Höchstens 10 Treffer pro Wurf.

**Kaffeebecher.** Wird getrunken, wenn er gewählt und bereit ist. Schaden × `BuffDamageMultiplier` 1,25, Angriffs-Cooldown × `BuffCooldownMultiplier` 0,8 (nur für Cooldowns, die im Buff beginnen), Ultimate zusätzlich Lauftempo × 1,3 und keine Verlangsamung. Der eigene Cooldown wird nicht verkürzt.

| | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|
| Buff-Dauer | 5 s | 5,5 s | 6 s | 6,5 s | 8 s |
| Cooldown | 20 s | 19 s | 18 s | 17 s | 17 s |
| Schild zurück (von 25) | 8 | 10 | 12 | 14 | 14 |
| Ø mehr Schaden, immer sofort getrunken | 14,1 % | 16,3 % | 18,8 % | 21,5 % | 26,5 % |

- Formel für die letzte Zeile: Dauer / Cooldown × (1,25 / 0,8 − 1).
- **Rundung:** Treffer sind ganze Zahlen, bei ,5 wird zur geraden Zahl gerundet. Bei kleinen Werten weicht der echte Faktor deshalb von 1,25 ab, ohne Krit und passive Upgrades zum Beispiel Stift 10 → 12 (+20 %), Radiergummi 6 → 8 (+33 %), Taschenrechner 5 → 6 (+20 %), Locher 26 → 32 (+23 %). Die letzte Zeile ist der Rechenwert ohne Rundung.
- Mit Buff liegt der Cooldown des Taschenrechners auf Level 4 bei 0,84 s und damit unter der Felddauer des Nachleuchtens (1,0 s). Die Felder überlappen sich dann kurz (für Story 011 prüfen).

### Ultimate-Eigenschaften (Story 014, Stand 2026-12-02)

Stift und Taschenrechner bekommen mit der Ultimate zusätzlich zu Schaden × 2 und Reichweite × 1,5 eine Spezialeigenschaft (der Laptop: siehe oben). Die Spalte „Ultimate“ in der Tabelle oben zeigt nur den direkten Treffer auf **einen** Gegner, die Eigenschaften kommen dazu. Die Werte unten sind ohne Krit und mit Schadens-Multiplikator 1,0. Quellen: `PenWeapon.cs`, `CalculatorWeapon.cs`, `AfterglowField.cs`, `Pen.tscn`, `Calculator.tscn`.

**Durchschlag (Stift).** Ein Schuss trifft alle Gegner auf der Linie vom Spieler durch den nächsten Gegner bis zur vollen Reichweite (375 px). Ein Gegner zählt, wenn sein Mittelpunkt höchstens `PierceHalfWidth` = 20 px neben der Linie liegt, nicht hinter dem Spieler und höchstens 375 px entfernt. Jeder wird pro Schuss genau einmal getroffen, mit demselben Schadenswurf (ein Krit gilt für alle).

DPS = Gegner auf der Linie × 80 / 1,85.

| Gegner auf der Linie | 1 | 2 | 3 | 5 |
|---|---|---|---|---|
| Gesamt-DPS | 43,24 | 86,49 | 129,73 | 216,22 |

Gegen ein einzelnes Ziel (Boss) ändert sich nichts.

**Nachleuchten (Taschenrechner).** Jeder Puls lässt an der Pulsstelle ein Feld mit dem Radius der Waffe liegen (seit Story 028 auf Level 4 mit Ultimate 217,5 px, vorher 180 px). Es folgt dem Spieler nicht, bleibt `AfterglowDuration` = 1,0 s und macht alle `AfterglowTickInterval` = 0,5 s Schaden, also 2 Treffer (nach 0,5 s und 1,0 s). Tickschaden = max(1; Pulsschaden × `AfterglowDamageFraction` 0,25), gerundet mit `Mathf.RoundToInt` (bei ,5 zur geraden Zahl). Pulsschaden ist der gewürfelte Wert, ein Krit-Puls gibt also auch ein stärkeres Feld.

Ohne Krit: Puls 22, Tick 6 (aus 5,5). DPS pro Gegner = (22 + Ticks × 6) / 1,05.

| Gegner bleibt im Feld für | DPS pro Gegner | gegenüber ohne Nachleuchten |
|---|---|---|
| keinen Tick (nur Puls) | 22 / 1,05 = 20,95 | ± 0 % |
| 1 Tick | 28 / 1,05 = 26,67 | + 27 % |
| beide Ticks | 34 / 1,05 = 32,38 | + 55 % |

- Mit Krit (10 %: Puls 44, Tick 11, zusammen 66) ist der Erwartungswert bei beiden Ticks (0,9 × 34 + 0,1 × 66) / 1,05 = 35,43 statt 23,05 ohne Nachleuchten.
- Mehrere Gegner: der Wert gilt pro Gegner, bei 3 Gegnern mit beiden Ticks 97,14 DPS, bei 5 Gegnern 161,90.
- Die Abklingzeit (1,05 s) ist länger als die Felddauer (1,0 s), Felder überlappen sich deshalb ohne Kaffee-Buff nicht. Wird die Abklingzeit kürzer als die Dauer, addiert sich der Schaden mehrerer Felder.

**Folgen für die Rollen (für Story 011 prüfen):**

- Seit Story 017 liegt der Stift gegen ein **einzelnes** Ziel wieder klar vorne (43,24 gegen höchstens 32,38 DPS des Taschenrechners mit Nachleuchten).
- Der Stift mit Ultimate trifft Gruppen nur, wenn die Gegner in einer Linie stehen, dann aber mit mehr Schaden pro Gegner als der Taschenrechner (43,24 gegen höchstens 32,38 DPS). Reichweite 375 gegen 180 px.

### Waffen-Level sichtbar (Story 028, Stand 2026-12-04)

Quellen: `upgrade-konzept.md` Abschnitt 3, `Weapon.cs` (`RangePerLevel`), `PenWeapon.cs`, `LaptopWeapon.cs`, `HolePunchWeapon.cs`, `EraserWeapon.cs`, `CoffeeWeapon.cs` und die sechs Szenen. Startwerte, noch nicht erprobt (Story 011). Schaden und Cooldown je Level bleiben, die DPS je Gegner in der Tabelle oben ändern sich nicht. Neu ist, wie viele Gegner oder wie viel Fläche ein Schuss erreicht. Ohne Krit, Schadens-Multiplikator 1,0, ohne Skilltree.

| Waffe | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|
| Stift: Größe, Tempo | 0,7, 600 px/s | 1,0, 700 px/s | 1,0, 700 px/s | 1,0, 700 px/s | wie L4 |
| Stift: Gegner pro Schuss auf einer Linie | 1 | 1 | 2 | 3 | alle auf der Linie |
| Stift: Gesamt-DPS, Gegner auf der Linie | 5,00 | 10,26 | 2 × 15,79 = 31,58 | 3 × 21,62 = 64,86 | n × 43,24 |
| Taschenrechner: Radius | 100 px | 115 px | 130 px | 145 px | 217,5 px (145 × 1,5) |
| Taschenrechner: Fläche gegenüber bisher (120 px) | 0,69 | 0,92 | 1,17 | 1,46 | 3,29 (Radius 217,5 gegen 120) |
| Taschenrechner: DPS je Gegner | 4,17 | 6,09 | 8,18 | 10,48 | 20,95 |
| Taschenrechner: Gesamt-DPS bei gleicher Gegnerdichte (Gegner im alten Radius = 1) | 2,89 | 5,59 | 9,60 | 15,30 | |
| Laptop: Zonenradius | 80 px | 100 px | 120 px | 140 px | 140 px |
| Laptop: Zonen pro Schuss, höchstens | 1 | 1 | 1 | 2 | 4 |
| Laptop: Zonenfläche pro Schuss, höchstens (px², bei Überlappung weniger) | 20 106 | 31 416 | 45 239 | 123 150 | 246 301 |
| Laptop: DPS aufs Ziel | 2,00 | 2,86 | 3,75 | 4,68 | 9,36 |
| Locher: Kegel | 50° | 60° | 70° | 80° | 80° |
| Locher: Fläche gegenüber bisher (60°, 110 px) | 1,35 | 1,62 | 1,89 | 2,16 | 4,86 (Radius 210 px) |
| Locher: DPS je Gegner ganz nah | 10,83 | 15,32 | 20,00 | 24,89 | 49,78 + 10 Brand |
| Locher: Gesamt-DPS ganz nah bei gleicher Gegnerdichte (Gegner im alten 60°-Kegel mit 110 px = 1) | 14,62 | 24,82 | 37,78 | 53,69 | |
| Radiergummi: Treffer pro Wurf | 2 | 3 | 4 | 5 | 10 (Teilung) |
| Radiergummi: DPS je Treffer | 3,33 | 4,57 | 5,88 | 7,27 | 7,27 |
| Radiergummi: Gesamt-DPS bei vollen Treffern | 6,67 | 13,71 | 23,53 | 36,36 | 72,73 |
| Kaffeebecher: Dampfschwaden, zweiter Ring | 1, nein | 2, nein | 3, nein | 3, ja | wie L4 |

- **Stift:** Der Durchschlag trifft Gegner, deren Mittelpunkt höchstens `PierceHalfWidth` = 20 px neben der Linie Spieler–Einschlag liegt, hinter dem Ziel und höchstens `Range` vom Spieler entfernt, die nächsten zuerst, mit demselben Schadenswurf. Ein Boss zählt je Schuss einmal. Gegen ein einzelnes Ziel (Boss) bleibt der Stift bei 5,00 / 10,26 / 15,79 / 21,62 DPS, die Rolle als Boss-Töter ändert sich nicht, nur das Geschoss ist auf Level 1 langsamer und dünner. Der Gesamt-DPS gilt nur, wenn alle auf einer Linie stehen. Zum Vergleich auf Level 3: 2 Gegner im Radius bringen dem Taschenrechner 2 × 8,18 = 16,36 DPS, dem Stift 31,58, wenn beide auf einer Linie stehen. Der Stift braucht die Linie, der Taschenrechner nur den Radius, die Schwarm-Rolle bleibt beim Taschenrechner (er trifft ab 4 Gegnern im Radius mehr als der Stift mit voller Linie: 4 × 8,18 = 32,73).
- **Taschenrechner:** Die Ultimate gibt Reichweite × 1,5. Der Radius des Pulses und des Nachleuchten-Felds wächst deshalb von 180 auf 217,5 px (Fläche × 1,46). Das ist eine Folge des Level-Radius, keine eigene Änderung der Ultimate. Bleibt das Feld zu groß, ist die Stellschraube `Range` und `RangePerLevel` in `Calculator.tscn`. Die Reichweite zum Zielen (`FindNearestEnemy`) ist dieselbe Zahl: Auf Level 1 pulst die Waffe erst, wenn ein Gegner im Umkreis von 100 px steht (vorher 120 px).
- **Laptop:** Der Radius wuchs schon vorher mit dem Level. Neu ist nur der Sprung auf Level 4. Er springt zum nächsten Gegner außerhalb der Zone, höchstens `JumpRange` = 120 px vom Zonenrand, und legt dort eine zweite Zone von 140 px. Ohne passenden Gegner bleibt es bei einer Zone. Der Laptop macht weiter nur dem Ziel Schaden.
- **Locher:** Die Fläche gilt für den vollen Radius, der Schaden fällt mit der Entfernung ab (siehe oben). Der Gesamt-DPS ist daher die Obergrenze für Gegner ganz nah. Skilltree „+20 % Reichweite“ multipliziert die Reichweite, der Winkel bleibt.
- **Radiergummi:** Auf Level 1 trifft ein Wurf nur 2 Gegner (vorher 4), auf Level 4 5 (vorher 4). Ultimate und Skilltree unverändert.
- **Kaffeebecher:** nur Optik, die Werte der Tabelle in Abschnitt 1 bleiben.
- **Skilltree (Story 029):** Die Wahlen wirken auf die Level-Werte. „+15 % Radius“ des Taschenrechners und „+20 % Reichweite“ von Locher und Radiergummi multiplizieren die Reichweite auch für den Pro-Level-Zuwachs (`Weapon.RangePerLevel` wird mit dem Reichweiten-Faktor des Skilltrees multipliziert, die Ultimate folgt danach).

## 2. Spielerwerte gegen Gegnerschaden pro Woche

Effektives Leben: 100 Leben + 25 Schild = 125, keine Regeneration. Jeder Gegner trifft einmal pro Sekunde (`DamageCooldown` 1,0).

| Gegner | Kontaktschaden | Treffer bis zum Tod | Vorkommen |
|---|---|---|---|
| Standardgegner (10 HP) | 5 | 25 | ab Woche 1 |
| Deadline (5 HP) | 3 | 42 | ab Woche 3 |
| Hausaufgaben-Stapel (40 HP) | 10 | 13 | ab Woche 5 |
| Zwischenprüfung (150 HP) | 15 | 9 | Woche 7 |
| Endklausur (400 HP) | 20 | 7 | Woche 14 |

| Woche | Spawn-Intervall | Gegner-Mix (Ø Schaden pro Treffer) | Treffer bis zum Tod, Ø | Zeit bis zum Tod bei 3 Gegnern im Kontakt |
|---|---|---|---|---|
| 1–2 | 1,5–1,4 s | Standard (5,0) | 25 | 8,3 s |
| 3–4 | 1,3–1,2 s | Standard, Deadline (4,3) | 29 | 9,6 s |
| 5–8 | 1,1–0,8 s | + Hausaufgaben (5,8) | 22 | 7,2 s |
| 9–13 | 0,7–0,3 s | Hausaufgaben und Deadline häufiger (6,0) | 21 | 6,9 s |
| 14 | 0,3 s | wie 9–13, Endklausur 20 | 7 (Boss) | – |

Bewertung: Leben, Schild und Krit bleiben vorerst unverändert. Ob sie reichen, zeigt der Probelauf (Abschnitt 6). Stirbt der Spieler vor Woche 7, ist die erste Stellschraube `MaxShield` oder `MaxHealth`.

## 3. XP-Kurve

Bedarf für Level n → n+1: `XpForLevel2` + `XpGrowthPerLevel` × (n − 1). Annahme der Tabelle: alle gespawnten Gegner werden besiegt, Boss-Zuschlag 100 XP in Woche 7.

| Woche | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 14 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Level Ausgangswert (30, +15) | 3 | 4 | 6 | 7 | 9 | 10 | 12 | 14 | 16 | 18 | 31 |
| Level erste Runde (60, +12) | 2 | 3 | 5 | 6 | 8 | 9 | 12 | 13 | 16 | 18 | 32 |
| Level zweite Runde (80, +15) | 2 | 3 | 4 | 5 | 6 | 8 | 10 | 11 | 13 | 15 | 28 |
| Level aktuell (120, +20) | 1 | 2 | 3 | 4 | 5 | 6 | 8 | 9 | 11 | 13 | 23 |

Eine Waffe auf Level 4 braucht 3 Level-Ups auf dieselbe Waffe. Mit der aktuellen Kurve ist das frühestens in Woche 4 möglich (Spieler-Level 4), typisch eher in Woche 5–6, je nachdem, welche Upgrades angeboten werden. Die Tabelle nimmt an, dass alle Gegner besiegt werden. Im echten Spiel liegt das Level eher darunter.

## 4. Credits und Preise

Credits am Run-Ende: Level × 5 + Woche × 10 + besiegte Bosse × 25. Ein Run bis Woche 7 mit Level 8 (Kurve aus Runde 3) bringt etwa 110 Credits (+25 mit Zwischenprüfung).

- Taschenrechner 150: nach etwa 2 Runs.
- Laptop 300: nach etwa 3–4 Runs. Als Startwaffe macht er seit Story 017 deutlich weniger Schaden (L1 2,0 statt 7,5 DPS).
- Radiergummi 450: nach etwa 4 Runs. Locher 600: nach etwa 5–6 Runs.
- Der Kaffeebecher ist keine Startwaffe, er kommt nur beim Level-Up.
- Passive Upgrades unverändert (Basis 20/25/30, Wachstum 10/12/15, max. 10 Stufen): erste Käufe schon nach dem ersten Run.

## 5. Änderungen (alt → neu)

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
Runde 1 (2026-11-16):

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
| `Damage` Stift | `scenes/Player/Weapons/Pen.tscn` | 5 → 4 | Am Anfang war der Stift zu stark. |
| `DamagePerLevel` Stift | `Pen.tscn` | 2 (Standard) → 3 | Ab Level 2 ausgleichen, später stärker. |
| `XpForLevel2` | `scripts/Player/ExperienceSystem.cs` | 30 → 60 | Levelling am Anfang langsamer. |
| `XpGrowthPerLevel` | `ExperienceSystem.cs` | 15 → 12 | Flachere Kurve, ab Woche 7 wieder auf dem alten Niveau. |
| `StarterWeaponPrices` | `data/Player/PassiveUpgrades.tres` | 0/50/100 → 0/150/300 | Erste Freischaltung nach wenigen Runs statt nach dem ersten. |

Runde 2 (2026-11-16, nach Rückmeldung: Levelling noch zu schnell, Stift soll Einzelziel sein, Taschenrechner braucht einen Sinn):

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
| `Cooldown` Stift | `Pen.tscn` | 0,6 → 1,2 s | Stift schießt viel langsamer und kann Schwärme nicht mehr allein halten. |
| `Damage` Stift | `Pen.tscn` | 4 → 10 | Harte Einzeltreffer: ein Standardgegner pro Schuss, Hausaufgaben-Stapel in 4 Schüssen. |
| `DamagePerLevel` Stift | `Pen.tscn` | 3 → 5 | Passt zur höheren Basis. L4 23,8 DPS, Ultimate 47,6 DPS. |
| `Damage` Taschenrechner | `scenes/Player/Weapons/Calculator.tscn` | 3 → 5 | Die Waffe gegen Schwärme: Standardgegner in 2 Pulsen, Deadline in 1. |
| `XpForLevel2` | `ExperienceSystem.cs` | 60 → 80 | Levelling insgesamt langsamer. |
| `XpGrowthPerLevel` | `ExperienceSystem.cs` | 12 → 15 | Woche 7 jetzt Level 10 statt 12. |

Runde 3 (2026-11-16, nach Lauf 1: bis Woche 7 ohne Bewegung überlebt, Level 4 schon in Woche 3):

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
| `Cooldown` Stift | `Pen.tscn` | 1,2 → 2,0 s | Bei 0,83 Kills/s hielt der Stift die Spawnrate bis Woche 7 fast allein. Bei 0,5 Kills/s liegt er ab Woche 1 darunter. |
| `DamagePerLevel` Stift | `Pen.tscn` | 5 → 4 | Upgrades auf den Stift machen ihn langsamer stark. L4 11,9 statt 23,8 DPS. |
| `XpForLevel2` | `ExperienceSystem.cs` | 80 → 120 | Level 4 in Woche 3 war zu früh. Jetzt Level 3 in Woche 3. |
| `XpGrowthPerLevel` | `ExperienceSystem.cs` | 15 → 20 | Woche 7 jetzt Level 8 statt 10. |

Nicht geändert: Laptop (Platzhalter), Taschenrechner (seit Runde 2: 5 Schaden), Leben, Schild, Krit, Credit-Formel, passive Upgrades, Startwaffen-Preise aus Runde 1.

Zusätzlich (keine Balance-Änderung): Die Debug-Taste 0 (`scripts/Player/DebugShop.cs`) geht jetzt alle Startwaffen durch, den Stift eingeschlossen. Vorher ließ sie den Stift aus, deshalb war er nach dem ersten Kauf nicht mehr wählbar. Die Logik in `MetaProgress.SelectStarter(0)` war richtig.

Story 017 (2026-12-03, Werte aus `waffen-konzept.md`, noch nicht erprobt):

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
| `DamagePerLevel` Stift | `Pen.tscn` | 4 → 10 | Boss-Töter. Level 1 unverändert, L4 21,6 statt 11,9 DPS, Ultimate 43,2 statt 23,8. |
| `Damage` Laptop | `Laptop.tscn` | 12 → 5 | Support-Waffe, bewusst wenig Schaden. |
| `DamagePerLevel` Laptop | `Laptop.tscn` | 2 (Standard) → 2 | Jetzt in der Szene eingetragen. |
| `Cooldown` Laptop | `Laptop.tscn` | 1,6 → 2,5 s | L1 2,0 statt 7,5 DPS, L4 4,7 statt 12,4, Ultimate 9,4 statt 24,8. |
| `FreezeDuration` | `Laptop.tscn` | neu: 1,5 s | Eigene Funktion „Absturz“. |
| `BossSpeedFactor` | `Laptop.tscn` | neu: 0,5 | Bosse nur gebremst. |
| `CrashRadius` / `CrashRadiusPerLevel` | `Laptop.tscn` | neu: 80 px / +20 px | Sprung schon ab Level 1, damit der Laptop früh mehrere Gegner festhält (03.12.2026). |
| `NetworkCrashRadius` | `Laptop.tscn` | neu: 250 px (zuerst 120, am 03.12.2026 vergrößert, damit mehr Gegner einfrieren) | Ultimate „Netzwerk-Absturz“. |
| `NetworkCrashVisualDuration` | `Laptop.tscn` | neu: 0,35 s | Nur Anzeige. |

Story 018 (2026-12-03, Werte aus `waffen-konzept.md`, noch nicht erprobt):

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
| Locher | `scenes/Player/Weapons/HolePunch.tscn` | neu: Schaden 26 (+10), Ultimate-Faktor 1,0, Abfall ab 45 px auf 30 %, Brand 5 je 0,5 s für 3 s | Erste Werte (14 +5, ohne Abfall) waren zu schwach. Jetzt Schrotflinte mit Brand-Ultimate. |
| Radiergummi | `scenes/Player/Weapons/Eraser.tscn` | neu | Ferne und verstreute Ziele. |
| Kaffeebecher | `scenes/Player/Weapons/Coffee.tscn` | neu | Selbst-Buff ohne Schaden. |
| `StarterWeaponPrices` | `data/Player/PassiveUpgrades.tres` | 0/150/300 → 0/150/300/450/600 | Radiergummi und Locher als Startwaffen. |

Story 023 (2026-12-03, vom Nutzer geändert, noch nicht erprobt). Schaden, Cooldown und Reichweite des Laptops bleiben.

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
| `FreezeDuration` → `ZoneDuration` | `Laptop.tscn` | 1,5 → 2,0 s | Liegende Slow-Zone statt Einfrieren. |
| `ZoneSpeedFactor` | `Laptop.tscn` | neu: 0,5 (vorher Stillstand) | Gegner in der Zone laufen mit halbem Tempo. |
| `BossSpeedFactor` | `Laptop.tscn` | 0,5 → 0,75 | Bosse schwächer gebremst als normale Gegner. |
| `CrashRadius` / `CrashRadiusPerLevel` → `ZoneRadius` / `ZoneRadiusPerLevel` | `Laptop.tscn` | 80 px / +20 px, unverändert | Jetzt Radius der Zone. |
| `NetworkCrashRadius` | `Laptop.tscn` | 250 px → entfällt | Die Ultimate bildet eine Kette aus 140-px-Zonen. |
| `JumpRange` / `MaxJumps` | `Laptop.tscn` | neu: 120 px / 3 | Ultimate „Netzwerk-Absturz“. |
| `NetworkCrashVisualDuration` | `Laptop.tscn` | 0,35 s → entfällt | Die Zonen sind für ihre ganze Dauer zu sehen. |

Story 028 (2026-12-04, Werte aus `upgrade-konzept.md` Abschnitt 3, noch nicht erprobt):

| Wert | Datei | alt → neu | Begründung |
|---|---|---|---|
| `RangePerLevel` | `scripts/Player/Weapons/Weapon.cs` (Standard für alle Waffen) | neu: 0 | Reichweite je Level, vom Skilltree-Reichweiten-Faktor multipliziert. Nur der Taschenrechner nutzt es. |
| `Range` Taschenrechner | `Calculator.tscn` | 120 → 100 | Pulsradius auf Level 1: 100 px (L1 bewusst schwach). |
| `RangePerLevel` Taschenrechner | `Calculator.tscn` | neu: 15 px | Radius 100 / 115 / 130 / 145 px. Ultimate: bis 217,5 px statt 180. |
| `ProjectileSpeed` Stift | `Pen.tscn` | 700 (Code-Standard, nicht in der Szene) → 600 | Level 1: langsames Geschoss. |
| `ProjectileScale` Stift | `Pen.tscn` | neu: 0,7 | Level 1: dünnes Geschoss (vorher 1,0). |
| `GrownFromLevel` Stift | `Pen.tscn` | neu: 2 | Ab Level 2 größer und schneller. |
| `GrownProjectileSpeed` Stift | `Pen.tscn` | neu: 700 px/s | Entspricht dem bisherigen Tempo. |
| `GrownProjectileScale` Stift | `Pen.tscn` | neu: 1,0 | Entspricht der bisherigen Größe. |
| `FirstPierceLevel` Stift | `Pen.tscn` | neu: 3 | Durchschlag 1 Gegner auf Level 3, 2 auf Level 4. |
| `MaxLevelJumps` Laptop | `Laptop.tscn` | neu: 1 | Ein Sprung (zweite Zone) auf Level 4. `ZoneRadius` / `ZoneRadiusPerLevel` bleiben (80 / 100 / 120 / 140 px). |
| `ConeAngleDegrees` Locher | `HolePunch.tscn` | 60 → 50 | Kegel auf Level 1: 50°. |
| `ConeAnglePerLevel` Locher | `HolePunch.tscn` | neu: 10° | Kegel 50° / 60° / 70° / 80°. |
| `Range` Locher | `HolePunch.tscn` | 110 → 140 px | Nutzer nach dem Spieltest (04.12.2026): Reichweite soll größer sein. Ultimate 210 statt 165 px. Voller Schaden weiter bis 45 px, der Abfall auf 30 % liegt jetzt auf 140 px. |
| `MaxHits` Radiergummi | `Eraser.tscn` | 4 → 2 | Treffer pro Wurf auf Level 1: 2. |
| `MaxHitsPerLevel` Radiergummi | `Eraser.tscn` | neu: 1 | 2 / 3 / 4 / 5 Treffer pro Wurf. |
| `SteamCount`, `SteamCountPerLevel`, `MaxSteamCount` Kaffeebecher | `Coffee.tscn` | Dampf fest 3 (Konstante im Code) → 1 / +1 / höchstens 3 | Nur Optik: 1 / 2 / 3 / 3 Dampfschwaden. |
| `SecondRingFromLevel` Kaffeebecher | `Coffee.tscn` | neu: 4 | Nur Optik: zweiter Ring auf Level 4. |

## 6. Probelauf bis mindestens Woche 7

Noch offen. Eintragen, sobald gespielt:

| Lauf | Dauer | Woche erreicht | Level | Ausgang (Tod / Sieg) | Anmerkung |
|---|---|---|---|---|---|
| 1 (Werte aus Runde 2) | – | ≥ 7 | 4 in Woche 3 | überlebt bis Woche 7 | Ohne Bewegung möglich, nur Stift-Upgrades genommen, kaum Schaden erhalten. Führte zu Runde 3. |
| 2 (Werte aus Runde 3) | ca. 4,5–5 min | 10 | 10 | Tod in Woche 10 | Gegen Ende fast nur noch Taschenrechner, weil die Gegnermenge zu groß war. Stift ab etwa Woche 3 kaum noch nützlich. Gewollt so, Werte bleiben. Rückmeldung: „jetzt ist es gut“. |

Die Läufe oben liefen mit den Werten vor Story 017.

Bewertung: Der Stift fällt ab Woche 3 deutlich ab, das ist bewusst so. Er wird später über neue Upgrades wieder gestärkt (Abschnitt 7). Die Werte aus Runde 3 sind der aktuelle Stand.

## 7. Später geplant (nicht Teil dieser Story)

- **Skilltree und Waffen-Level** (`upgrade-konzept.md`, Stories 029 und 028): ersetzen die früher geplanten passiven Upgrades beim Level-Up.

Wenn diese Systeme da sind, wird die Balance aus diesem Dokument erneut geprüft, besonders Stift-DPS ab Woche 3.

## 8. Vorschläge an Mert (Gegnerwerte, nicht von mir geändert)

Stand Story 023:

- `HomeworkStack` prüft den Sturmweg mit dem Tempo-Faktor beim Sturmbeginn (`DashSpeed * SpeedFactor`). Verlässt er die Laptop-Zone oder endet sie während des Sturms, läuft er weiter als geprüft. Vorschlag: den Weg ohne Tempo-Faktor prüfen.

Stand Story 017 (die beiden Punkte zum Einfrieren sind seit Story 023 hinfällig, der Laptop friert nicht mehr ein):

- Der Stift ist gegen Bosse deutlich stärker (Ultimate 43 statt 24 DPS). Die Werte des Professors beruhen auf 24 bis 32 DPS je Waffe (`docs/gegner-ki.md`).

Älter (Story 009, die Zahlen gelten für die damaligen Werte):

- Die Gegner-HP wachsen nicht mit der Woche: Ein Standardgegner hat das ganze Spiel über 10 HP. Vorschlag: HP pro Woche leicht steigern.
- Zwischenprüfung (150 HP) fällt mit Stift L4 in etwa 12,6 s, mit Ultimate in 6,3 s. Die Endklausur (400 HP) fällt in etwa 34 s bzw. 17 s. Mit dem Laptop L4 dauern sie 12 s bzw. 32 s. Vorschlag als Richtwert: Zwischenprüfung etwa 500 HP, Endklausur etwa 1500 HP.
- Ab Woche 13 spawnt alle 0,3 s ein Gegner (Obergrenze 50). Das ist spielbar nur mit Flächenschaden (Taschenrechner). Wenn das nicht gewollt ist, `MinInterval` anheben.
