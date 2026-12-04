# Gegner & KI – Dokumentation (Mert Erbasaran)

## 1. Basis-Gegner und Verfolgungs-KI

> **Hinweis (30.11.2026):** Teilweise veraltet. Der Test-Spieler (`test_player.tscn`, `TestPlayer.cs`) wurde entfernt, siehe Abschnitt 10. Die Bewegung der Gegner ist inzwischen erweiterbar, siehe Abschnitt 13.

**Datum:** 28.10.2026
**Dateien:** `scenes/enemies/enemy.tscn`, `scripts/enemies/Enemy.cs`,
`scenes/test/test_player.tscn`, `scripts/test/TestPlayer.cs`

### Umsetzung
- Der Gegner ist ein `CharacterBody2D` mit Sprite (rot eingefärbt, halbe Größe)
  und kreisförmiger Kollision.
- Verfolgungs-KI: Jeden Physik-Frame wird die Richtung zum Spieler berechnet
  (`DirectionTo`), und der Gegner bewegt sich mit `MoveAndSlide()` dorthin.
- Kontaktschaden: Bei Kollision mit dem Spieler wird `TakeDamage()` aufgerufen,
  mit 1 Sekunde Abklingzeit, damit nicht jeden Frame Schaden entsteht.
- Werte (Geschwindigkeit, Leben, Schaden, Abklingzeit) sind per `[Export]`
  im Inspektor einstellbar, Balancing geht also ohne Code-Änderung.

### Designentscheidungen
- **Direkte Verfolgung statt Pathfinding:** Die Arena ist offen und hat kaum Hindernisse.
  Pathfinding wäre bei vielen Gegnern deutlich teurer und bringt im
  Vampire-Survivors-Stil keinen Vorteil.
- **Schnittstelle über Groups:** Spieler in `"player"`, Gegner in `"enemies"`, beide mit
  `TakeDamage(int)`. Spieler- und Gegnercode sind dadurch unabhängig und können
  parallel entwickelt werden.
- **Test-Spieler:** einfacher Platzhalter mit Kamera, damit die Gegner-KI getestet werden
  kann, bevor der echte Spieler fertig ist.
- **Skalierung nur am Sprite:** Der `CharacterBody2D` selbst bleibt auf Scale 1,
  weil skalierte Physik-Körper in Godot zu Kollisionsfehlern führen können.

### Test
- Drei Gegner und der Test-Spieler in `main.tscn` platziert.
- Ergebnis: Die Gegner verfolgen den Spieler, in der Ausgabe erscheint bei
  Kontakt jeweils „Spieler getroffen! HP: …“ im Abstand von 1 Sekunde pro Gegner.

### Probleme & Lösungen
- Der Spieler wurde beim Start nicht immer gefunden, weil die Reihenfolge der
  `_Ready()`-Aufrufe von der Szenenstruktur abhängt.
  → Lösung: Der Spieler wird in `_PhysicsProcess` gesucht, falls er noch fehlt.
- Der Test-Spieler hat keine Todeslogik, seine HP laufen ins Minus.
  Das ist gewollt: Tod und Game Over gehören zum echten Spieler (Philipp).

## 2. Gegner-Spawner

> **Hinweis (30.11.2026):** Teilweise veraltet. Den Test-Spieler gibt es nicht mehr (Abschnitt 10). Die Spawn-Position wird heute anders gesucht, siehe Abschnitt 30.

**Datum:** 28.10.2026
**Dateien:** `scripts/enemies/EnemySpawner.cs`, `main.tscn`,
`scenes/test/test_player.tscn`, `scenes/enemies/enemy.tscn` (Motion Mode)

### Umsetzung
- `EnemySpawner` ist ein `Node2D` in der Hauptszene. Er zählt jeden Frame
  einen Timer herunter und erzeugt nach Ablauf (`SpawnInterval`, Standard 1,5 s)
  einen Gegner.
- Der Gegnertyp wird als `PackedScene` im Inspektor zugewiesen, derselbe
  Spawner kann also später beliebige Gegnertypen erzeugen.
- Spawn-Position: zufälliger Winkel auf einem Kreis mit Radius `SpawnDistance`
  (700 px) um den Spieler. Der Kreis liegt außerhalb des sichtbaren Bereichs,
  die Gegner laufen also von außen ins Bild.
- `MaxEnemies` (50) begrenzt die Anzahl gleichzeitig lebender Gegner
  (Abfrage über die Group `"enemies"`).
- Die von Hand platzierten Test-Gegner wurden aus `main.tscn` entfernt.

### Designentscheidungen
- **Spawn außerhalb des Bildschirms:** Gegner tauchen nicht plötzlich neben dem
  Spieler auf. Das wirkt fairer und entspricht dem Vampire-Survivors-Vorbild.
- **Obergrenze statt unbegrenztem Spawn:** schützt die Performance auf
  schwächeren Rechnern.
- **Timer im Code statt Timer-Node:** weniger Abhängigkeiten in der Szene, und
  das Intervall kann später vom Wellensystem direkt geändert werden.
- **Motion Mode „Floating“:** Spieler und Gegner nutzen den Floating-Modus statt
  „Grounded“, weil es in der Top-Down-Ansicht keinen Boden und keine Schwerkraft gibt.

### Test
- Ergebnis: Gegner erscheinen regelmäßig außerhalb des Bildes, laufen auf den
  Spieler zu und sammeln sich um ihn.

### Probleme & Lösungen
- Die Spawn-Position wird erst nach `AddChild()` gesetzt, weil `GlobalPosition`
  nur zuverlässig funktioniert, wenn der Node bereits im Szenenbaum hängt.
- Die neuen `[Export]`-Felder erschienen erst nach einem Build (Hammer) im Inspektor.
- Die Bewegung des Spielers war nicht erkennbar, weil die Kamera ihm folgt und der
  Hintergrund leer ist. Ein Test mit deaktivierter Kamera bestätigte, dass die
  Steuerung funktioniert. Wird durch den Arena-Boden (Leveldesign) gelöst.

## 3. Platzhalter-Boden der Arena (Leveldesign)

> **Hinweis (30.11.2026):** Der offene Punkt „Rand nur optisch“ ist erledigt, siehe Abschnitt 9 (Wände). Die Arena ist eine eigene Szene je Ort, siehe Abschnitt 11.

**Datum:** 28.10.2026
**Dateien:** `scripts/level/ArenaFloor.cs`, `main.tscn`

### Umsetzung
- `ArenaFloor` ist ein `Node2D` in der Hauptszene, der in `_Draw()` ein
  Schachbrettmuster (Felder à 64 px) und einen roten Rand zeichnet.
- Die Arena ist 4000 × 4000 px groß und um den Nullpunkt zentriert.
  Der Spieler startet deshalb bei Position (0, 0).
- `ZIndex = -10` sorgt dafür, dass der Boden immer hinter Spieler und Gegnern liegt.
- Größe, Feldgröße und Farben sind per `[Export]` im Inspektor einstellbar.

### Designentscheidungen
- **Per Code gezeichnet statt Grafik:** Für den Prototyp werden keine Assets
  benötigt. Der Boden ist ein Platzhalter und wird später durch die richtige
  Arena-Grafik (Thema Hochschule) ersetzt.
- **Schachbrettmuster:** Durch den Kontrast ist die Bewegung des Spielers trotz
  mitlaufender Kamera klar erkennbar. Das löst das Problem aus Abschnitt 2.

### Test
- Ergebnis: Das Schachbrett ist im Spiel sichtbar und bewegt sich beim Laufen
  unter dem Spieler. Der rote Rand markiert die Grenze der Arena.

### Offene Punkte
- Der Rand ist bisher nur optisch, der Spieler kann noch hinauslaufen.
  Begrenzung durch Wände folgt.
- Der Boden ist nur im laufenden Spiel sichtbar, nicht im Editor.

## 4. Gegnertypen

> **Hinweis (02.12.2026, Abschnitt 44):** Der Hausaufgaben-Stapel hat jetzt ein eigenes Skript (`HomeworkStack.cs`) mit Sturmangriff und Tempo 65.

**Datum:** 28.10.2026
**Dateien:** `scenes/enemies/deadline.tscn`, `scenes/enemies/homework_stack.tscn`,
`scripts/enemies/EnemySpawner.cs` (Liste statt einzelner Szene), `main.tscn`

### Umsetzung
- Neue Gegnertypen sind **geerbte Szenen** von `enemy.tscn`. Sie übernehmen
  Verhalten und Aufbau des Basis-Gegners, nur Werte und Aussehen werden überschrieben.

| Typ | Rolle | Speed | Leben | Schaden | Aussehen |
|---|---|---|---|---|---|
| Enemy | Standard | 120 | 10 | 5 | rot, Scale 0.5 |
| Deadline | schnell, schwach | 220 | 5 | 3 | orange, Scale 0.35 |
| Hausaufgaben-Stapel | langsam, zäh | 60 | 40 | 10 | lila, Scale 0.8, Hitbox-Radius 50 |

- Der Spawner hat statt einer einzelnen Szene jetzt eine Liste `EnemyScenes`
  und wählt bei jedem Spawn zufällig einen Typ daraus.

### Designentscheidungen
- **Vererbung statt neuer Skripte:** Kein doppelter Code. Änderungen am
  Basis-Gegner (z. B. an der KI) wirken automatisch auf alle Typen.
- **Unterschiedliche Rollen:** Deadlines erzeugen Druck durch Tempo, Stapel
  blockieren Wege und halten viel aus. So muss der Spieler sich bewegen und
  priorisieren, statt stehen zu bleiben.
- **Gewichtung über die Liste:** Ein Typ, der mehrfach eingetragen ist, erscheint
  entsprechend häufiger. Das ist einfach und reicht für den Prototyp.

### Test
- Ergebnis: Alle drei Typen erscheinen gemischt und unterscheiden sich
  sichtbar in Größe, Farbe und Geschwindigkeit.

### Probleme & Lösungen
- Die Kreisform der Kollision wird zwischen Basis-Szene und geerbten Szenen
  geteilt. Eine Radius-Änderung beim Stapel hätte auch den Basis-Gegner vergrößert.
  → Lösung: Shape beim Stapel über „Einzigartig machen“ als eigene Kopie angelegt.
- **Aktualisierung 19.11.2026:** Die Deadline hat jetzt eine eigene Hitbox (Radius 18 statt 25),
  weil die geerbte Hitbox größer war als das verkleinerte Sprite. Normale Gegner werden außerdem
  pro Woche zäher (Abschnitt 13). Neue Typen: Trittbrettfahrer (Abschnitt 14), Müdigkeit (Abschnitt 15).
- Die Farben wirken dunkler als eingestellt, weil `Modulate` mit dem blauen
  Platzhalter-Sprite multipliziert wird. Wird mit eigenen Grafiken behoben.

## 5. Wellensystem (Semester-Wochen)

> **Hinweis (30.11.2026):** Veraltet. Wochen dauern nicht mehr `WeekDuration` (30 s), sondern enden, wenn alle Gegner der Woche erledigt sind, siehe Abschnitt 32.

**Datum:** 28.10.2026
**Dateien:** `scripts/enemies/WaveManager.cs`, `main.tscn`

### Umsetzung
- Der `WaveManager` (Node in der Hauptszene) teilt das Spiel in **14 Wochen**
  à 30 Sekunden ein (`WeekDuration`, `TotalWeeks`).
- Zu Beginn jeder Woche passt er den `EnemySpawner` an:
  - **Spawn-Intervall:** startet bei 1,5 s und wird pro Woche 0,1 s kürzer,
    mindestens 0,3 s.
  - **Gegnerliste:** bestimmt, welche Typen vorkommen und wie häufig.

| Woche | Gegner in der Liste |
|---|---|
| 1–2 | 2× Standard |
| 3–4 | 2× Standard, 1× Deadline |
| 5–8 | 2× Standard, 1× Deadline, 1× Stapel |
| 9–14 | 2× Standard, 2× Deadline, 2× Stapel |

- Nach Woche 14 wird der Spawner gestoppt und „Semester geschafft!“ ausgegeben.
- Signale `WeekChanged(int week)` und `SemesterFinished` werden ausgelöst,
  damit andere Teile des Spiels darauf reagieren können.

### Designentscheidungen
- **Wochen statt abstrakter Wellen:** passt zum Thema „Survive the Semester“
  und gibt dem Spieler eine verständliche Fortschrittsanzeige.
- **Getrennte Verantwortung:** Der Spawner weiß nur, *wie* er spawnt.
  Der WaveManager entscheidet, *was* und *wie schnell*. So bleiben beide
  Skripte einfach und unabhängig testbar.
- **Signale als Schnittstelle zur UI:** Fabian kann `WeekChanged` für die
  Wochenanzeige und `SemesterFinished` für den Sieg-Bildschirm nutzen,
  ohne den Gegnercode zu kennen.
- **Alle Werte im Inspektor einstellbar:** Wochenlänge, Anzahl der Wochen und
  Tempo-Steigerung lassen sich beim Balancing ohne Code-Änderung anpassen.

### Test
- Mit `WeekDuration = 5` getestet: Die Wochen 1 bis 14 laufen nacheinander durch,
  neue Gegnertypen erscheinen ab Woche 3 bzw. 5, danach erscheint
  „Semester geschafft!“ und es spawnen keine neuen Gegner mehr.
- Anschließend wieder auf 30 Sekunden zurückgestellt.

### Offene Punkte
- Prüfungs-Bosse (Zwischenprüfung, Klausur) werden als Nächstes ergänzt.
- Die Wochenanzeige auf dem Bildschirm übernimmt die UI (Fabian) über das
  Signal `WeekChanged`.
- **Aktualisierung 19.11.2026:** Die Gegnerliste pro Woche, die Bosswochen und die Prüfungsphase
  nach Woche 14 stehen jetzt in Abschnitt 20.

## 6. Gegner besiegen: Died-Signal und Test-Angriff

> **Hinweis (30.11.2026):** Der Test-Angriff auf der Leertaste ist mit dem Test-Spieler entfernt, siehe Abschnitt 10. Das `Died`-Signal gilt weiterhin.

**Datum:** 28.10.2026
**Dateien:** `scripts/enemies/Enemy.cs`, `scripts/test/TestPlayer.cs`

### Umsetzung
- `Enemy` hat jetzt ein Signal `Died(Enemy enemy)`, das beim Tod ausgelöst wird,
  und eine öffentliche Eigenschaft `Health`.
- `TakeDamage()` und `Die()` sind `virtual`, damit spezielle Gegner (Bosse)
  eigenes Verhalten ergänzen können. Doppeltes Sterben wird verhindert.
- Der Test-Spieler hat einen Platzhalter-Angriff auf der Leertaste: Alle Gegner
  im Umkreis von 150 px erhalten 5 Schaden.

### Designentscheidungen
- **Test-Angriff statt auf die Waffe zu warten:** Bosse und Semester-Ende
  setzen voraus, dass Gegner besiegt werden können. Der Angriff nutzt dieselbe
  Schnittstelle (`TakeDamage`), die später auch die echte Waffe (Philipp) aufruft.
  Er wird zusammen mit dem Test-Spieler entfernt.
- **Signal statt direkter Aufrufe:** Andere Systeme (Bosse, XP, Statistik) können
  auf `Died` reagieren, ohne dass der Gegner sie kennen muss.

### Test
- Deadline stirbt nach 1 Treffer, Standard-Gegner nach 2, Hausaufgaben-Stapel nach 8.

## 7. Prüfungs-Boss „Zwischenprüfung“

> **Hinweis (30.11.2026):** Teilweise veraltet. Die Zwischenprüfung heißt „Zwischenprüfung Mathe“, hat 500 HP und kommt in Woche 5, nicht in Woche 7. Die Endklausur gibt es nicht mehr. Siehe Abschnitte 17 und 20.

**Datum:** 28.10.2026
**Dateien:** `scripts/enemies/Boss.cs`, `scenes/enemies/midterm_exam.tscn`

### Umsetzung
- `Boss` erbt von `Enemy` und übernimmt Verfolgung und Kontaktschaden.
- Zusätzlich ruft der Boss alle 4 Sekunden 3 Deadlines („Prüfungsfragen“)
  gleichmäßig im Kreis um sich herum herbei (`MinionScene`, `SummonInterval`,
  `MinionsPerSummon`, `SummonRadius`).
- Signal `HealthChanged(int health, int maxHealth)` bei jedem Treffer,
  z. B. für eine Boss-Lebensleiste in der UI (Fabian).
- Bosse sind zusätzlich in der Group `"bosses"`.
- `midterm_exam.tscn` ist eine geerbte Szene von `enemy.tscn` mit `Boss.cs`
  als Skript: 150 HP, Speed 70, Kontaktschaden 15, Scale 1.2, eigene Hitbox (Radius 75).

### Designentscheidungen
- **Vererbung im Code (`Boss : Enemy`):** Die Grundlogik existiert nur einmal.
  Der Boss überschreibt nur, was anders ist (`_PhysicsProcess`, `TakeDamage`).
- **Herbeigerufene Gegner statt komplexer Angriffe:** einfach umzusetzen, passt
  zum Thema (eine Prüfung wirft viele Fragen auf) und erhöht den Druck,
  ohne neue Mechaniken zu brauchen.
- **Name als Export:** Derselbe Code dient für verschiedene Prüfungen.

### Test
- Boss testweise in `main.tscn` platziert, Test-Angriff auf 25 Schaden erhöht.
- Ergebnis: „Zwischenprüfung erscheint! (150 HP)“, pro Treffer −25 HP,
  nach 6 Treffern „Zwischenprüfung bestanden!“. Test-Boss danach wieder entfernt.

### Probleme & Lösungen
- „bestanden!“ wurde vor der letzten HP-Meldung ausgegeben, weil der Boss
  schon beim Schaden stirbt. → Meldung in `TakeDamage` nach der HP-Ausgabe verschoben.

### Offene Punkte
- Boss automatisch über den WaveManager spawnen (Woche 7).
- Endklausur als zweiter Boss in Woche 14, Semester endet erst nach ihrem Sieg.
- **Aktualisierung 19.11.2026:** Erledigt bzw. geändert. Die Zwischenprüfung heißt jetzt
  „Zwischenprüfung Mathe“, hat 500 HP (Richtwert aus Philipps Balancing) und kommt in Woche 5.
  Helfer entstehen nur noch innerhalb der Arena. Ohne `MinionScene` ruft ein Boss keine Helfer.
  Siehe Abschnitte 17 und 20.

## 8. Bosse im Semesterablauf

> **Hinweis (30.11.2026):** Veraltet. `MidtermWeek`, `MidtermBoss`, `FinalBoss` und die Endklausur (`final_exam.tscn`) gibt es nicht mehr. Der aktuelle Ablauf steht in Abschnitt 20: Zwischenprüfungen in Woche 5 und 10, nach Woche 14 die Prüfungsphase mit Klausur Mathe 1, Klausur Programmieren und dem Endboss (Abschnitte 18 und 19).

**Datum:** 11.11.2026
**Dateien:** `scripts/enemies/WaveManager.cs`, `scripts/enemies/EnemySpawner.cs`,
`scripts/enemies/Boss.cs`, `scenes/enemies/final_exam.tscn`, `main.tscn`

### Umsetzung
- Der `WaveManager` spawnt in Woche 7 (`MidtermWeek`) die **Zwischenprüfung**
  und in der letzten Woche die **Endklausur** (`MidtermBoss`, `FinalBoss`).
- Das Semester endet erst, wenn die Endklausur besiegt ist. Dafür verbindet der
  WaveManager sich mit ihrem `Died`-Signal.
- Neues Signal `BossSpawned(Boss boss)`, damit die UI z. B. eine Boss-Lebensleiste
  einblenden und mit `HealthChanged` verbinden kann.
- `EnemySpawner` hat eine öffentliche Methode `SpawnScene(PackedScene)`, über die
  der WaveManager Bosse außerhalb des Bildschirms erzeugt (ohne `MaxEnemies`-Grenze).
- Woche 1 startet jetzt im ersten Frame statt in `_Ready()`, damit beim Spawnen
  alle Nodes bereit sind.
- `final_exam.tscn` ist eine geerbte Szene der Zwischenprüfung: 400 HP, Speed 80,
  Kontaktschaden 20, ruft alle 5 s vier Standard-Gegner, Scale 1.5, Hitbox-Radius 95.

### Designentscheidungen
- **Sieg an den Endboss gekoppelt:** Das Semester ist erst „geschafft“, wenn die
  Klausur bestanden ist. Zeit überleben allein reicht nicht.
- **Endklausur als Platzhalter:** Später wird sie durch einen eigenen Endboss
  (Professor mit Projektilen) ersetzt. Im WaveManager muss dann nur die Szene
  bei `FinalBoss` getauscht werden.
- **Testwerte im Inspektor statt im Code:** Für den Test wurden `WeekDuration = 5`,
  `TotalWeeks = 3` und `MidtermWeek = 2` gesetzt und danach zurückgestellt.

### Test
- Ergebnis: Woche 2 Zwischenprüfung, Woche 3 Endklausur, nach deren Sieg
  „Endklausur: 0/400 HP“, „Endklausur bestanden!“ und „Semester geschafft!“
  in dieser Reihenfolge, danach keine neuen Gegner mehr.
- Beobachtung: Mit beiden Bossen gleichzeitig wird es sehr voll. Im echten Ablauf
  liegen sieben Wochen dazwischen. Feinabstimmung folgt mit dem echten Spieler.

### Probleme & Lösungen
- Bosse erschienen zunächst nicht, weil `MidtermBoss`/`FinalBoss` im Inspektor
  leer waren und `TotalWeeks` nicht übernommen wurde.
  → Felder zugewiesen, Werte mit Enter bestätigt und gespeichert.
- „Semester geschafft!“ erschien vor der letzten HP-Meldung des Bosses.
  → `Boss.TakeDamage` meldet jetzt zuerst die neuen HP und nimmt erst danach Schaden.
- Build-Fehler „} erwartet“ nach dem Ersetzen der Methode: Die schließende
  Klammer der Klasse fehlte. → Klammer ergänzt.

### Aktualisierung 19.11.2026
- Die Endklausur (`final_exam.tscn`) wurde durch den Endboss „Der Professor“ ersetzt und gelöscht.
  Vor dem Löschen wurde geprüft, dass keine Szene und kein Skript mehr darauf verweist.
- `MidtermBoss`/`MidtermWeek`/`FinalBoss` gibt es nicht mehr. Stattdessen `MidtermBosses`/`MidtermWeeks`
  (Zwischenprüfungen in Woche 5 und 10) und `ExamBosses` (Prüfungsphase *nach* Woche 14,
  wie in der Präsentation angekündigt). Siehe Abschnitt 20.

## 9. Arena-Begrenzung (Leveldesign)

> **Hinweis (30.11.2026):** Die beschriebene Spawn-Suche (10 Punkte, sonst in die Arena schieben) ist veraltet, siehe Abschnitt 30. Wände und `IsInside`/`ClampInside` gelten weiterhin.

**Datum:** 11.11.2026
**Dateien:** `scripts/level/ArenaFloor.cs`, `scripts/enemies/EnemySpawner.cs`

### Umsetzung
- `ArenaFloor` erzeugt beim Start einen `StaticBody2D` „Walls“ mit vier
  rechteckigen Kollisionsformen direkt außerhalb der Arena (Dicke `WallThickness`, 64 px).
- Kollision und Zeichnung nutzen dieselben Rechtecke (`GetWallRects`), damit
  sichtbare und tatsächliche Wand immer übereinstimmen.
- Die Arena ist in der Group `"arena"` und bietet `Bounds`, `IsInside()` und
  `ClampInside()` für andere Systeme an.
- Der `EnemySpawner` sucht jetzt bis zu 10 zufällige Punkte im Abstand
  `SpawnDistance` und nimmt den ersten, der mindestens 100 px innerhalb der Arena liegt.
  Findet er keinen (Spieler in einer Ecke), wird der Punkt in die Arena zurückgeschoben.

### Designentscheidungen
- **Wände per Code statt von Hand platziert:** Die Wände passen sich automatisch an
  `ArenaSize` an. Für jeden Ort kann die Arenagröße im Inspektor geändert werden.
- **Spawn nur innerhalb der Arena:** Ohne diese Prüfung wären Gegner hinter der Wand
  entstanden und dort hängen geblieben.

### Test
- Spieler kann die Arena nicht verlassen. In der Ecke stehend spawnen alle Gegner
  innerhalb der Arena.

### Probleme & Lösungen
- Beim Ersetzen von `SpawnScene` wurde versehentlich die ganze Datei überschrieben
  (Build-Fehler „public-Modifizierer nicht gültig“). → Datei komplett neu eingefügt.
- Grauer Streifen zwischen Boden und Wand: 4000 px ergeben 62,5 Kacheln (nur 62
  gezeichnet), und der Rahmen wurde mittig auf der Linie gezeichnet.
  → Kachelanzahl aufrunden und am Rand abschneiden, Wände als gefüllte Rechtecke
  an der Position der Kollision zeichnen.

## 10. Umstellung auf den echten Spieler

**Datum:** 16.11.2026

- Philipps `PlayerController` ersetzt in `main.tscn` den Test-Spieler. Er ist in der
  Group `"player"` und hat `TakeDamage(int)`. Die Gegner funktionieren ohne Änderung.
- Philipps Waffen treffen die Gegner über `TakeDamage`, sein XP-System nutzt das
  `Died`-Signal der Gegner.
- Test: Gegner verursachen Schaden (erst Schild, dann Leben), der Spieler stirbt bei 0,
  besiegte Gegner geben XP, der Semesterablauf startet nach dem Neustart wieder in Woche 1.
- `TestPlayer` und `test_player.tscn` wurden gelöscht, da sie nicht mehr benötigt werden.
- Ungültige UID für `icon.svg` in `enemy.tscn` behoben (Textur neu zugewiesen).

## 11. Orte im Semester (Leveldesign)

> **Hinweis (30.11.2026):** Im Test unten ist „Zwischenprüfung in Woche 7 in der Bibliothek“ veraltet. Heute: Woche 5 auf dem Campus und Woche 10 in der Mensa, siehe Abschnitt 20. Die Elemente der Orte stehen in den Abschnitten 23 und 25 bis 29.

**Datum:** 16.11.2026
**Dateien:** `scenes/level/arena.tscn`, `scenes/level/arena_gaenge.tscn`,
`arena_campus.tscn`, `arena_bibliothek.tscn`, `arena_mensa.tscn`, `arena_hoersaal.tscn`,
`scripts/enemies/WaveManager.cs`, `main.tscn`

### Umsetzung
- Die Arena ist eine eigene Szene (`arena.tscn`). Jeder Ort ist eine geerbte Szene
  davon mit eigener Größe und eigenen Farben:

| Wochen | Ort | Arena-Größe (px) |
|---|---|---|
| 1–2 | Gänge | 4000 × 1400 (lang und schmal) |
| 3–5 | Outdoor-Campus | 5000 × 5000 (weitläufig) |
| 6–8 | Bibliothek | 3000 × 3000 |
| 9–11 | Mensa | 3500 × 3500 |
| 12–14 | Hörsaal | 3500 × 2500 |

- Der `WaveManager` bestimmt zu Beginn jeder Woche den Ort (`LocationStartWeeks`).
  Wechselt er, wird die alte Arena entfernt und die neue geladen
  (`LocationArenaPaths`). Der Spieler wird in die Mitte gesetzt, normale Gegner
  werden entfernt, Bosse werden in die neue Arena verschoben.
- Neues Signal `LocationChanged(int index, string locationName)`, z. B. für eine
  Ortsanzeige in der UI (Fabian).
- Philipps alte Test-Arena `scenes/Arena.tscn` wurde nach Absprache gelöscht.

### Designentscheidungen
- **Geerbte Szenen pro Ort:** Größe, Farben und später Grafiken und Hindernisse
  können pro Ort im Inspektor geändert werden, Wände und Spawn-Logik bleiben gemeinsam.
- **Unterschiedliche Größen als Leveldesign:** Enge Gänge erzeugen Druck,
  der weite Campus erlaubt Ausweichen.
- **Platzhalter-Farben:** Die Böden werden später durch Pixel-Art von Fabian
  ersetzt (Kachelgröße 16 oder 32 px, noch offen).
- **Gegner beim Wechsel entfernen:** Sonst stünden sie außerhalb der neuen,
  eventuell kleineren Arena.

### Test
- Mit `WeekDuration = 5` getestet: Die Orte wechseln in den vorgesehenen Wochen
  (Ausgabe „Neuer Ort: …“), die Zwischenprüfung erscheint in Woche 7 in der Bibliothek,
  XP des Spielers laufen über den Wechsel weiter. Danach auf 30 s zurückgestellt.

## 12. Hindernisse (Leveldesign)

> **Hinweis (30.11.2026):** Die Punktabfrage (`IntersectPoint`) des Spawners ist veraltet. Heute wird der ganze Körper geprüft, siehe Abschnitt 30.

**Datum:** 16.11.2026
**Dateien:** `scripts/level/Obstacle.cs`, `scenes/level/obstacle.tscn`,
`scenes/level/arena_gaenge.tscn`, `scripts/enemies/EnemySpawner.cs`

### Umsetzung
- `Obstacle` ist ein `StaticBody2D` mit einstellbarer Größe in Kacheln (`SizeInTiles`)
  und Farbe. Es zeichnet ein Platzhalter-Rechteck und legt beim Spielstart eine
  passende rechteckige Kollision an. Alle Hindernisse sind in der Group `"obstacles"`.
- Durch `[Tool]` ist das Rechteck schon im Editor sichtbar, damit man es platzieren kann.
  Die Kollision wird nur im Spiel angelegt, damit sie nicht in der Szene mitgespeichert wird.
- Der `EnemySpawner` prüft vor dem Spawnen per Punktabfrage (`IntersectPoint`),
  ob an der Stelle ein Hindernis steht, und sucht sonst einen anderen Punkt.
- Gänge (4000 × 1400) bestückt mit:

| Hindernis | Größe (Kacheln) | Anzahl | Platzierung |
|---|---|---|---|
| Spindreihe | 3 × 2 | 8 | oben und unten an der Wand, versetzt |
| Schwarzes Brett | 2 × 1 | 1 | an der oberen Wand |
| Mülleimer | 1 × 1 | 3 | frei im Gang |

### Designentscheidungen
- **Ein Baustein für alle Hindernisse:** Ein Skript, beliebig oft in jede Arena gesetzt.
  Später wird nur das Rechteck durch Fabians Grafik ersetzt.
- **Versetzte Spindreihen:** erzeugen Engstellen, durch die man sich bewegen muss.
- **Mitte bleibt frei:** Der Spieler wird beim Ortswechsel in die Mitte gesetzt.
- **Hindernisse vor allem am Rand:** Die Gegner nutzen keine Wegfindung. Freistehende
  Hindernisse sind deshalb klein, damit Gegner nicht dauerhaft hängen bleiben.

### Test
- Spieler kann nicht durch Hindernisse laufen, Gegner spawnen nicht in Hindernissen.
- **Aktualisierung 20.11.2026:** Die acht Spindreihen sind jetzt `LockerRow` (erbt von `Obstacle`)
  und springen zufällig auf (Abschnitt 23).
## 13. Normale Gegner fertiggestellt: Erweiterbarer Basis-Gegner und Leben pro Woche

**Datum:** 19.11.2026
**Dateien:** `scripts/enemies/Enemy.cs`, `scripts/enemies/EnemySpawner.cs`,
`scripts/enemies/WaveManager.cs`, `scenes/enemies/deadline.tscn`

### Umsetzung
- `Enemy` hat drei überschreibbare Methoden, damit neue Typen nur ihr eigenes Verhalten ergänzen:
  - `GetMoveDirection()`: wohin der Gegner läuft (Standard: direkt zum Spieler),
  - `GetMoveSpeed()`: wie schnell (Standard: `Speed`),
  - `OnPlayerContact(Node player)`: was bei Berührung passiert (Standard: `TakeDamage(ContactDamage)`),
    höchstens alle `DamageCooldown` Sekunden.
- Das Verhalten von Standard-Gegner, Deadline und Hausaufgaben-Stapel ist dadurch unverändert.
- **Leben pro Woche:** Der WaveManager setzt zu Beginn jeder Woche
  `EnemySpawner.HealthMultiplier = 1 + (Woche − 1) × HealthGrowthPerWeek` (Standard 0,06).
  Jeder normale Gegner multipliziert beim Entstehen (`_Ready`) seine `MaxHealth` damit.
  Das gilt auch für Helfer, die ein Boss ruft. Bosse selbst wachsen nicht (`ScalesWithWeek = false`).
- Die Deadline hat eine eigene Hitbox mit Radius 18, passend zum Sprite (Scale 0,35).

| Woche | 1 | 5 | 10 | 14 |
|---|---|---|---|---|
| Faktor | ×1,00 | ×1,24 | ×1,54 | ×1,78 |
| Standard-Gegner (10 HP) | 10 | 12 | 15 | 18 |
| Hausaufgaben-Stapel (40 HP) | 40 | 50 | 62 | 71 |

### Verhalten
- **Standard-Gegner** (rot): läuft mit 120 direkt auf den Spieler zu, 5 Kontaktschaden pro Sekunde.
- **Deadline** (orange, klein): schnell (220), wenig Leben (5), 3 Schaden. Kommt in Massen.
- **Hausaufgaben-Stapel** (lila, groß): langsam (60), viel Leben (40), 10 Schaden. Blockiert Wege.

### Designentscheidungen
- **Faktor über den Spawner statt in jeder Szene:** Die Grundwerte bleiben pro Typ im Inspektor,
  die Steigerung über das Semester steht an einer Stelle (WaveManager). Vorschlag aus
  Philipps Balancing (`design/balance-waffen.md`, Abschnitt 8).
- **Gruppe `"enemy_spawner"`:** Gegner finden den Faktor ohne feste Verbindung zum Spawner.
  Fehlt der Spawner (z. B. in einer Testszene), bleibt der Faktor 1.

### Test
- Konsole zeigt pro Woche „Gegner-Leben ×…“, Werte wie in der Tabelle.
- Build ohne Fehler, Spiel startet headless ohne Fehlermeldungen.

## 14. Trittbrettfahrer

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). `StealXp` und `AddXp` wirken: Der Trittbrettfahrer klaut wirklich XP und gibt sie beim Besiegen zurück. Die Warnung „Schnittstelle fehlt“ und der offene Punkt unten sind erledigt.

**Datum:** 19.11.2026
**Dateien:** `scripts/enemies/FreeRider.cs`, `scenes/enemies/free_rider.tscn`, `WaveManager.cs`, `main.tscn`

### Umsetzung
- Geerbte Szene von `enemy.tscn` mit eigenem Skript `FreeRider : Enemy`.
- Werte: Tempo 170, 15 HP, **kein** Kontaktschaden, grün, Scale 0,4, Hitbox-Radius 20.
  Erscheint ab Woche 6 (`FreeRiderWeek`).

### Verhalten
1. Läuft wie ein normaler Gegner direkt auf den Spieler zu.
2. Beim ersten Kontakt klaut er `StealAmount` XP (Standard 25), färbt sich hellgrün
   (`LootColor`, „trägt Beute“) und flieht mit `FleeSpeed` (260) direkt vom Spieler weg.
   Er klaut nur einmal.
3. **Entkommt** er (nach `FleeDuration` = 8 s Flucht oder bei `EscapeDistance` = 1000 px Abstand),
   verschwindet er **ohne** `Died`-Signal: Die geklaute XP ist weg, es gibt keine Kill-XP und keinen Kill-Sound.
4. **Wird er besiegt**, bekommt der Spieler die geklaute XP zurück, zusätzlich zur normalen Kill-XP.

### Designentscheidungen
- **Klauen beim Kontakt statt XP-Drops wegschnappen:** Es gibt (noch) keine XP-Drops,
  Philipps `ExperienceSystem` bucht die XP direkt beim `Died`-Signal.
- **Fluchttempo 260 < Spielertempo 300:** Wer sofort hinterherläuft, kann ihn einholen.
  Das erzeugt eine bewusste Entscheidung: Beute zurückholen oder Position halten.
- **15 HP:** Mit weniger würde der Stift (10 Schaden) ihn schon vor dem Kontakt mit einem Schuss erledigen.
- **Schnittstelle abgesichert:** Der Trittbrettfahrer ruft `StealXp`/`AddXp` am Node
  `ExperienceSystem` des Spielers nur auf, wenn es die Methoden gibt (`HasMethod`, dann `Call`,
  wie bei `TakeDamage`). Sonst kommt einmal pro Spielstart eine Warnung und er flieht mit 0 XP.

### Benötigte Schnittstelle (mit Philipp abzusprechen)
```csharp
// in ExperienceSystem
public int StealXp(int amount); // zieht bis zu amount vom Fortschritt im aktuellen Level ab
                                // (nie unter 0, kein Level-Verlust), löst XpChanged aus,
                                // gibt die wirklich abgezogene Menge zurück
public void AddXp(int amount);  // fügt XP hinzu, inklusive Level-Ups und XpChanged
```

### Test
- Headless: Trittbrettfahrer neben den Spieler gesetzt (Waffen aus). Er berührt den Spieler,
  „Trittbrettfahrer klaut 0 XP und flieht!“, nach 8 s „…entkommen“. Ein zweiter, der auf der Flucht
  besiegt wird, gibt normale Kill-XP. Die Warnung zur fehlenden Schnittstelle kommt nur einmal.

### Offene Punkte
- Die XP wird erst wirklich abgezogen bzw. zurückgegeben, wenn Philipp `StealXp`/`AddXp` eingebaut hat.

## 15. Müdigkeit

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). `ApplySlow` wirkt: Die Müdigkeit bremst den Spieler 2 s auf halbes Tempo. Die Warnung „Schnittstelle fehlt“ ist erledigt.

**Datum:** 19.11.2026
**Dateien:** `scripts/enemies/Tiredness.cs`, `scenes/enemies/tiredness.tscn`, `WaveManager.cs`, `main.tscn`

### Umsetzung
- Geerbte Szene von `enemy.tscn` mit Skript `Tiredness : Enemy`.
- Werte: Tempo 90, 15 HP, 2 Kontaktschaden, graublau, Scale 0,55, Hitbox-Radius 28.
  Erscheint ab Woche 4 (`TirednessWeek`).
- Verlangsamung: `SlowFactor` 0,5 (halbes Tempo), `SlowDuration` 2 s.

### Verhalten
- Verfolgt den Spieler direkt wie ein normaler Gegner.
- Bei jeder Berührung (höchstens 1× pro Sekunde): 2 Schaden **und** der Spieler wird
  2 Sekunden lang auf halbes Tempo verlangsamt. Bleibt die Müdigkeit dran, wird die Verlangsamung
  immer wieder erneuert.

### Designentscheidungen
- **Wenig Schaden, starker Effekt:** Die Müdigkeit ist selbst kaum gefährlich, macht aber die
  anderen Gegner gefährlich, weil man ihnen langsamer ausweicht (laut Präsentation
  „verlangsamt bei Berührung“).
- **Schnittstelle abgesichert** wie beim Trittbrettfahrer: `ApplySlow` wird am Spieler
  (Group `"player"`) nur aufgerufen, wenn es die Methode gibt. Sonst einmalige Warnung,
  der Kontaktschaden wirkt trotzdem.

### Benötigte Schnittstelle (mit Philipp abzusprechen)
```csharp
// in PlayerController
public void ApplySlow(float factor, double duration);
// factor: Anteil des normalen Tempos (0,5 = halb so schnell), duration: Sekunden.
// Mehrere Aufrufe stapeln sich nicht: stärkster Faktor gilt, Dauer wird erneuert.
```

### Test
- Headless: Müdigkeit neben den Spieler gesetzt, „Spieler getroffen! Schaden: 2“ einmal pro Sekunde,
  Warnung zu `ApplySlow` einmal.

## 16. Boss-Bausteine: Geschosse und Bodenangriffe

**Datum:** 19.11.2026
**Dateien:** `scripts/enemies/EnemyProjectile.cs`, `scenes/enemies/enemy_projectile.tscn`,
`scripts/enemies/GroundAttack.cs`, `scenes/enemies/ground_attack.tscn`, `WaveManager.cs`

### Umsetzung
- **Geschoss (`EnemyProjectile`, `Area2D`):** fliegt geradeaus (`Direction`, `Speed`), trifft den
  Spieler über `TakeDamage(Damage)` und verschwindet dabei, an Wänden und Hindernissen
  (`StaticBody2D`) oder nach `Lifetime` (5 s). Andere Gegner werden durchflogen.
  Platzhalter-Grafik: farbiger Kreis mit schwarzem Rand (`_Draw`).
- **Bodenangriff (`GroundAttack`):** zeichnet `WarningTime` Sekunden lang eine **Warnmarkierung**:
  ein durchsichtiger Kreis mit kräftigem Rand, dessen innere Füllung bis zum Einschlag wächst.
  Dann wird geprüft, ob der Spieler den Kreis berührt (`Radius` + 20 px), und einmal `Damage`
  ausgeteilt. Der Einschlag ist 0,2 s als voller Kreis zu sehen, dann verschwindet er.
- Beide sind in der Group `"enemy_attacks"` und werden beim Ortswechsel mit entfernt.

### Designentscheidungen
- **Nicht in der Group `"enemies"`:** Sonst würden Philipps Waffen auf Geschosse zielen,
  und jedes Geschoss würde beim Verschwinden XP geben.
- **Füllender Kreis als Countdown:** Man sieht nicht nur *wo*, sondern auch *wann* es einschlägt.
  Wer rechtzeitig aus dem Kreis läuft, bekommt keinen Schaden.
- **Werte kommen vom Boss:** Radius, Vorwarnzeit, Schaden und Farbe setzt der jeweilige Boss.
  Dieselben Bausteine dienen für Bomben (orange, 2 s) und Bodenausbrüche (rot, 1 s).
- **Über dem Boden, unter den Figuren** (`ZIndex = -5`): Die Markierung verdeckt weder
  Spieler noch Gegner.

### Test
- Über die Bosse in Abschnitt 18 und 19 getestet: Geschosse und Bodenangriffe verursachen
  Schaden („Spieler getroffen! Schaden: 8/10/18/20“).

## 17. Zwischenprüfungen und gemeinsames Boss-Skript `ExamBoss`

> **Hinweis (02.12.2026, Abschnitt 44):** Beide Zwischenprüfungen nutzen jetzt `ExamBoss` und schießen gezielte Salven (Mathe 2 alle 3,5 s, Programmieren 3 alle 3,0 s, kein Ring). Der Sturmangriff steckt in `DashAttack`.

> **Hinweis (01.12.2026):** Das Phase-2-System (`Phase2HealthFraction`, `Phase2IntervalFactor`, `Phase2ExtraScatter`, `SummonOnlyInPhase2`) ist ersetzt durch Phasen mit eigenen Werten (`Phases`, `PhaseThresholds`), siehe Abschnitt 40. Die Zwischenprüfungen sind unverändert.

**Datum:** 19.11.2026
**Dateien:** `scripts/enemies/ExamBoss.cs`, `scripts/enemies/Boss.cs`,
`scenes/enemies/midterm_exam.tscn`, `scenes/enemies/midterm_programming.tscn`

### Umsetzung
- `ExamBoss : Boss` ergänzt schaltbare Angriffsmuster. Jeder Angriff ist aus, solange sein
  Intervall 0 ist. Alle Werte stehen per `[Export]` (in Gruppen) in der Boss-Szene:
  - **Bewegung:** `PreferredDistance` (0 = direkt verfolgen, sonst Abstand halten und
    seitlich um den Spieler kreisen, Kreisrichtung wechselt alle 4 s), `AttackRange`
    (greift nur an, wenn der Spieler näher ist, also im Bild).
  - **Gezielte Salve:** `AimedShots` Geschosse im Fächer (`AimedSpreadDegrees`) auf den Spieler.
  - **Ring:** `RingCount` Geschosse in alle Richtungen, jeder Ring um eine halbe Lücke gedreht.
  - **Bodenangriff:** Marker unter dem Spieler (`GroundAtPlayer`), zufällig um ihn
    (`GroundScatterCount`, `GroundScatterRadius`) und in einer Linie vom Boss zum Spieler
    (`GroundLineCount`), die nacheinander einschlägt (`GroundLineStagger`).
  - **Sturmangriff:** `DashWindup` Sekunden stehen bleiben und weiß blinken, dann `DashDuration`
    Sekunden mit `DashSpeed` geradeaus.
  - **Phase 2:** ab `Phase2HealthFraction` der Leben werden alle Intervalle mit
    `Phase2IntervalFactor` multipliziert, `Phase2ExtraScatter` Bodenmarker mehr, der Boss wird
    rötlich, optional ruft er erst jetzt Helfer (`SummonOnlyInPhase2`). Signal `PhaseChanged(int phase)`.
- `Boss` ruft nur Helfer, wenn `MinionScene` gesetzt ist, und setzt sie in die Arena (nicht hinter die Wand).

### Verhalten
- **Zwischenprüfung Mathe** (`midterm_exam.tscn`, gelb, Woche 5): 500 HP, Tempo 70,
  15 Kontaktschaden. Verfolgt den Spieler direkt und ruft alle 4 s drei Deadlines im Kreis um sich.
- **Zwischenprüfung Programmieren** (`midterm_programming.tscn`, türkis, Woche 10): 500 HP,
  Tempo 75, 15 Kontaktschaden. Verfolgt den Spieler. Alle 5 s **Sturmangriff**: 0,8 s stehen
  und blinken, dann 0,6 s mit Tempo 520 geradeaus in die Richtung, in der der Spieler am Ende
  des Blinkens steht. Alle 7 s ruft sie zwei Hausaufgaben-Stapel.

### Designentscheidungen
- **Ein Skript für alle neuen Bosse:** Neue Bosse oder Balancing brauchen keinen Code, nur Werte
  in der Szene. Die Grundlogik (Leben, Beschwörung, `HealthChanged`, Group `"bosses"`) bleibt in `Boss`.
  Dadurch funktionieren Boss-XP, Credits (Philipp) und Boss-Sounds (Tim) automatisch.
- **Richtung des Sturmangriffs erst am Ende des Blinkens:** Das Blinken ist die Warnung.
  Wer dann zur Seite geht, weicht aus.
- **500 HP:** Richtwert aus `design/balance-waffen.md` (Stift L4 brauchte für 150 HP nur 12,6 s).

### Test
- Headless (Spieler ohne Waffen): beide erscheinen, rufen Helfer, „Zwischenprüfung …: 0/500 HP“,
  „… bestanden!“, Boss-Zuschlag 100 XP wird gutgeschrieben.

### Probleme & Lösungen
- Im Test starb der still stehende Test-Spieler durch Sturmangriff und Stapel, danach hing das
  Testskript am gelöschten Boss. → Kein Spielfehler, im Testskript Spieler mit sehr vielen Leben.

## 18. Klausur-Bosse (Prüfungsphase)

> **Hinweis (01.12.2026):** Veraltet. Die Klausur-Bosse gibt es nicht mehr als eigene Bosse, `exam_math.tscn` und `exam_programming.tscn` sind gelöscht. Ihre Angriffe sind jetzt Phase 1 und 2 des Professors, siehe Abschnitt 40.

**Datum:** 19.11.2026
**Dateien:** `scenes/enemies/exam_math.tscn`, `scenes/enemies/exam_programming.tscn`

### Verhalten
- **Klausur Mathe 1 – „Formel-Regen“** (hellblau, Scale 1,4): 1000 HP, Tempo 60, 20 Kontaktschaden.
  - Hält etwa 350 px Abstand und kreist seitlich um den Spieler.
  - Alle 2,2 s gezielter Fächer aus 3 Formel-Geschossen (24°, Tempo 230, je 8 Schaden).
  - Alle 3,5 s ein Ring aus 14 Geschossen, jeder Ring leicht gedreht, damit man nicht stehen bleiben kann.
  - Phase 2 ab 50 % HP: alle Angriffe 30 % häufiger.
- **Klausur Programmieren – „Pop-Quiz-Bombe“** (dunkelblau, Scale 1,4): 1200 HP, Tempo 70, 20 Kontaktschaden.
  - Hält etwa 300 px Abstand.
  - Alle 3 s drei Bomben: eine genau unter dem Spieler, zwei im Umkreis von 260 px.
    Jede zeigt 2 s einen orangen Warnkreis (Radius 110) und explodiert dann (20 Schaden).
  - Alle 6 s ruft sie vier Deadlines („Bugs“).
  - Phase 2 ab 50 % HP: Bomben 30 % häufiger, je zwei Bomben mehr.

### Designentscheidungen
- **Eigene Muster pro Klausur:** Mathe testet Ausweichen zwischen Geschossen (in Bewegung bleiben),
  Programmieren testet Positionierung (aus Flächen herauslaufen, während Helfer drängen).
  Das entspricht den Namen aus der Präsentation.
- **Stärker als Zwischenprüfungen:** doppelte bzw. mehr Leben, mehr Kontaktschaden, Fernangriffe
  und eine zweite Phase.
- **Werte:** HP nach Philipps Richtwert (Endklausur ca. 1500), auf zwei Klausuren und den Endboss verteilt.

### Test
- Headless: Mathe trifft mit Geschossen (8 Schaden), bis zu 35 Geschosse gleichzeitig.
  Programmieren legt Bomben (20 Schaden) und ruft Deadlines. Bei 50 % erscheint „Phase 2!“.

## 19. Endboss „Der Professor“

> **Hinweis (01.12.2026):** Veraltet. Der Professor ist jetzt der einzige Boss der Prüfungsphase, mit 3000 HP und drei Phasen. Seine bisherigen Angriffe sind Phase 3, siehe Abschnitt 40.

**Datum:** 19.11.2026
**Dateien:** `scenes/enemies/professor.tscn`

### Verhalten
- Dunkelgrau, groß (Scale 1,8, Hitbox 112), 1800 HP, Tempo 65, 25 Kontaktschaden.
  Erfundene Karikatur, keine echte Person.
- Hält etwa 400 px Abstand und kreist um den Spieler, greift bis 1000 px Entfernung an.
- **Geschosse:**
  - alle 1,6 s gezielter Fächer aus 5 Geschossen (32°, Tempo 320, je 10 Schaden),
  - alle 4,5 s ein Ring aus 16 Geschossen.
- **Bodenangriffe** alle 3,5 s, jeweils mit **1 s Warnmarkierung** (roter Kreis, Radius 80, 18 Schaden):
  - einer genau unter dem Spieler,
  - zwei zufällig daneben (bis 240 px),
  - eine Linie aus 5 Markern vom Professor zum Spieler, die nacheinander einschlägt
    (je 0,15 s später, wie eine Welle aus dem Boden).
- **Phase 2** ab 50 % HP: alle Angriffe 40 % häufiger, 3 zusätzliche Bodenmarker, rötliche Färbung,
  ruft ab jetzt alle 6 s drei Deadlines.
- Sieg über den Professor beendet das Semester (`SemesterFinished`).

### Designentscheidungen
- **Kombiniert alle Muster:** Geschosse wie Mathe, Bodenflächen wie Programmieren, dazu die Linie.
  Damit ist der Endboss eine Abschlussprüfung über alles, was man vorher gelernt hat.
- **Kurze Vorwarnung (1 s) statt 2 s wie bei den Bomben:** Der Endboss soll fordern, die Markierung
  reicht aber zum Herauslaufen (Spielertempo 300 px/s, Radius 80).
- **Helfer erst in Phase 2:** Am Anfang soll man die Muster lernen können.

### Test
- Headless: Geschosse (10) und Bodenausbrüche (18) treffen, bis zu 40 Angriffe gleichzeitig,
  in Phase 2 erscheinen Deadlines, nach dem Sieg „Der Professor bestanden!“.

## 20. Semesterablauf mit allen Gegnern und Bossen

> **Hinweis (30.11.2026):** Spawn-Intervall, Leben pro Woche und Gegnermix stehen nicht mehr im Code, sondern als Daten in `data/Enemies/semester_balance.tres`, siehe Abschnitt 31. Die Bosswochen und die Prüfungsphase sind unverändert.

**Datum:** 19.11.2026
**Dateien:** `scripts/enemies/WaveManager.cs`, `main.tscn`

### Umsetzung
- **Gegnerliste pro Woche** (mehrfach eingetragen = häufiger):

| Woche | Gegner in der Liste |
|---|---|
| 1–2 | 2× Standard |
| 3 | 2× Standard, 1× Deadline |
| 4 | + 1× Müdigkeit |
| 5 | + 1× Hausaufgaben-Stapel |
| 6–8 | + 1× Trittbrettfahrer |
| 9–14 | + 1× Deadline, + 1× Stapel (2× Standard, 2× Deadline, 1× Müdigkeit, 2× Stapel, 1× Trittbrettfahrer) |

- **Bosse:**

| Wann | Boss | Ort |
|---|---|---|
| Woche 5 | Zwischenprüfung Mathe | Outdoor-Campus |
| Woche 10 | Zwischenprüfung Programmieren | Mensa |
| nach Woche 14 | Klausur Mathe 1 → Klausur Programmieren → Der Professor | Hörsaal |

- Zwischenprüfungen erscheinen zu Beginn ihrer Woche. `BossWarningTime` (5 s) vorher kommt
  „Achtung: … in 5 s!“ und das Signal `BossWarning(string bossName, double secondsUntilSpawn)`.
- **Prüfungsphase:** Nach Ablauf von Woche 14 kommt „Prüfungsphase beginnt!“ und das Signal
  `ExamPhaseStarted`. Normale Gegner spawnen weiter, aber nur alle 0,8 s (`ExamPhaseSpawnInterval`),
  damit die Bosskämpfe spielbar bleiben. Die Klausur-Bosse aus `ExamBosses` kommen einzeln
  nacheinander, jeweils nach `ExamBossDelay` (5 s) mit Warnung. Erst wenn einer besiegt ist,
  beginnt die Pause vor dem nächsten. Nach dem letzten (Professor): `SemesterFinished`.
- `CurrentWeek` bleibt in der Prüfungsphase 14 (XP pro Kill und Credits wie in Woche 14).
  Neue Eigenschaft `InExamPhase`.
- Leere Einträge in den Listen werden übersprungen. Fehlt eine Boss-Szene, geht es mit der nächsten weiter.

### Designentscheidungen
- **Prüfungsphase nach Woche 14:** so in Präsentation und Game-Brief angekündigt.
- **Bosse nacheinander statt gleichzeitig:** Mit zwei Bossen gleichzeitig wurde es schon in
  Abschnitt 8 zu voll. Mit Fernangriffen wäre es unfair.
- **Zwischenprüfungen in Woche 5 und 10:** gleichmäßig über das Semester verteilt, jeweils
  in einem anderen Ort.
- **Warn-Signal für die UI:** In der Präsentation (Folie 7) ist eine „Warnung vor dem nächsten
  Prüfungs-Boss“ eingeplant. Fabian kann `BossWarning` dafür nutzen.

### Test
- Headless mit `WeekDuration = 2` und `ExamBossDelay = 1` (nur im Testskript, Szene unverändert),
  Bosse im Test sofort besiegt: Ortswechsel, Warnungen, Zwischenprüfungen in Woche 5 und 10,
  Prüfungsphase mit drei Bossen in der richtigen Reihenfolge, danach „Semester geschafft!“.
  Credits „Bosse 5“ wurden korrekt gezählt. Keine Fehlermeldungen.

### Probleme & Lösungen
- Im ersten Durchlauf blieb der Test in Woche 8 stehen: Die Level-Up-Auswahl pausiert das Spiel.
  → Im Testskript wird automatisch die erste Option gewählt.
- Die Testläufe haben über `MetaProgress` echte Credits im lokalen Spielstand gutgeschrieben.
  → Spielstand danach auf den Wert vor den Tests zurückgesetzt. Bei künftigen Tests beachten.

## 21. Werteübersicht aller Gegner

> **Hinweis (01.12.2026):** Die Zeilen „Klausur Mathe 1“ und „Klausur Programmieren“ sind veraltet, die Szenen sind gelöscht. „Der Professor“ hat jetzt 3000 HP und drei Phasen, Werte siehe Abschnitt 40.

**Datum:** 19.11.2026

Alle Werte sind `[Export]` und im Inspektor der jeweiligen Szene in `scenes/enemies/` einstellbar.
Die Steigerung über das Semester (Spawn-Tempo, Leben ×1,06 pro Woche, Bosswochen) steht im `WaveManager`.
Die XP pro Kill legt Philipps `ExperienceSystem` fest (nach Woche, Bosse +100), nicht der Gegner.

| Typ | Szene | Tempo | Leben | Kontakt­schaden | Besonderes | Farbe / Scale |
|---|---|---|---|---|---|---|
| Standard | `enemy.tscn` | 120 | 10* | 5 | – | rot / 0,5 |
| Deadline | `deadline.tscn` | 220 | 5* | 3 | – | orange / 0,35 |
| Hausaufgaben-Stapel | `homework_stack.tscn` | 60 | 40* | 10 | – | lila / 0,8 |
| Müdigkeit | `tiredness.tscn` | 90 | 15* | 2 | verlangsamt auf 50 % für 2 s | graublau / 0,55 |
| Trittbrettfahrer | `free_rider.tscn` | 170 (Flucht 260) | 15* | 0 | klaut 25 XP, flieht 8 s | grün / 0,4 |
| Zwischenprüfung Mathe | `midterm_exam.tscn` | 70 | 500 | 15 | 3 Deadlines alle 4 s | gelb / 1,2 |
| Zwischenprüfung Programmieren | `midterm_programming.tscn` | 75 | 500 | 15 | Sturm alle 5 s, 2 Stapel alle 7 s | türkis / 1,2 |
| Klausur Mathe 1 | `exam_math.tscn` | 60 | 1000 | 20 | Fächer 3×8, Ring 14×8 | hellblau / 1,4 |
| Klausur Programmieren | `exam_programming.tscn` | 70 | 1200 | 20 | 3 Bomben (20) alle 3 s, 4 Deadlines | dunkelblau / 1,4 |
| Der Professor | `professor.tscn` | 65 | 1800 | 25 | Fächer 5×10, Ring 16×10, Boden 18 | dunkelgrau / 1,8 |

\* wächst pro Woche um 6 % (Abschnitt 13). Alle Bosse: Phase 2 ab 50 % HP (außer Zwischenprüfungen).

### Offene Punkte (Absprachen mit anderen)
- **Philipp:** `ExperienceSystem.StealXp(int)` und `AddXp(int)` für den Trittbrettfahrer
  (Abschnitt 14), `PlayerController.ApplySlow(float, double)` für die Müdigkeit (Abschnitt 15).
- **Philipp (optional):** XP pro Gegnertyp. Bisher gibt jeder Kill gleich viel XP.
  Möglich wäre ein Wert am Gegner, den das `ExperienceSystem` ausliest.
- **Fabian:** neue Signale für die UI: `WaveManager.BossWarning`, `ExamPhaseStarted`,
  `ExamBoss.PhaseChanged`. Boss-Lebensleiste weiterhin über `BossSpawned` + `HealthChanged`.
- **Tim:** Geschosse und Bodenangriffe haben noch keine Sounds. Sie sind in der Group
  `"enemy_attacks"`, falls er dafür Sounds anhängen will.
- Nach „Semester geschafft!“ bleiben die noch lebenden Gegner stehen. Das betrifft den
  Sieg-Bildschirm (Fabian).
- Balancing der Bossangriffe mit echtem Spieler und Waffen steht noch aus.

## 22. Schnittstellen zum Spieler (`PlayerBridge`)

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). Alle fünf Methoden der Tabelle unten existieren mit genau diesen Signaturen, „Schnittstelle fehlt“ kommt nicht mehr. `PlayerBridge` bleibt als Absicherung bestehen. Für die Sounds hat Tim beide Zeilen angeschlossen, für `LevelElement` und für `LootDispenser` (der Spinde und alle Spender abdeckt).

**Datum:** 20.11.2026
**Dateien:** `scripts/level/PlayerBridge.cs`, `scripts/level/LevelElement.cs`,
`scripts/enemies/FreeRider.cs`, `scripts/enemies/Tiredness.cs`

### Umsetzung
- `PlayerBridge` bündelt alle Aufrufe an Philipps Code an einer Stelle: `AddXp`, `StealXp`,
  `Heal`, `RestoreShield`, `ApplySlow`. Jede Methode wird nur aufgerufen, wenn es sie gibt
  (`HasMethod`, dann `Call`). Fehlt sie, kommt pro Spielstart **eine** Warnung
  „Schnittstelle fehlt: …“, und der Effekt wird übersprungen (Rückgabe `false` bzw. 0).
- Trittbrettfahrer und Müdigkeit nutzen jetzt ebenfalls `PlayerBridge` (Verhalten unverändert).
- `LevelElement` ist die Basis aller interaktiven Elemente. Sie hat das Signal
  `Triggered(string eventName)` für Sounds und einen schwebenden Text (z. B. „+50 XP“).
  Gemeinsame Zeichenebenen: Raumboden −9, Elemente −4 (unter Spieler und Gegnern), Text 20.

### Benötigte Methoden (mit Philipp abzusprechen)

| Klasse | Signatur | Wofür |
|---|---|---|
| `ExperienceSystem` | `int StealXp(int amount)` | Trittbrettfahrer |
| `ExperienceSystem` | `void AddXp(int amount)` | Trittbrettfahrer (zurückgeben), Kiste, XP-Loot |
| `PlayerStats` | `void Heal(int amount)` | Kiste, später Essensausgabe (Mensa) |
| `PlayerStats` | `void RestoreShield(int amount)` | Energy-Drink-Automat, Schild-Loot |
| `PlayerController` | `void ApplySlow(float factor, double duration)` | Müdigkeit |

### Ereignisse für Sounds (Tim)
Alle Elemente senden `Triggered` mit diesen Namen: `tuer_auf`, `tuer_zu`, `kiste_auf`,
`energydrink`, `automat_bereit`, `spind_auf`, `pickup`. Im `SoundManager` reicht eine Zeile
in `OnNodeAdded`: `else if (node is LevelElement element) element.Triggered += PlayWennDa;`.
`LockerRow` ist ein Hindernis (`StaticBody2D`) und hat deshalb ein eigenes, gleichnamiges Signal,
dafür eine zweite Zeile: `else if (node is LockerRow lockers) lockers.Triggered += PlayWennDa;`.

## 23. Leveldesign Gänge: Seminarraum, Energy-Drink-Automat, Spinde

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). Kiste, Energy-Drink-Automat und Loot aus den Spinden wirken jetzt (XP, Leben, Schild). Der offene Punkt unten ist erledigt.

**Datum:** 20.11.2026
**Dateien:** `scripts/level/SideRoom.cs`, `AutoDoor.cs`, `LootChest.cs`, `Pickup.cs`,
`EnergyDrinkMachine.cs`, `LockerRow.cs`, `NoSpawnZone.cs`, `scenes/level/locker_row.tscn`,
`scenes/level/arena_gaenge.tscn`, `scripts/enemies/Enemy.cs`, `scripts/enemies/EnemySpawner.cs`

### Umsetzung und Verhalten
- **Seminarraum** (`SideRoom`, am linken Ende der Gänge, Innenmaß 300 × 760, Tür rechts):
  Wände und Boden werden per Code erzeugt. Mit `[Tool]` ist der Raum schon im Editor sichtbar.
  Im Raum und direkt an seinen Wänden spawnen keine Gegner (`NoSpawnZone`).
- **Automatische Tür** (`AutoDoor`, 192 px breit): Zwei Flügel gleiten per Tween in 0,3 s
  auseinander, sobald der Spieler näher als 200 px ist. Sie schließt frühestens 1 s nach dem
  Weggehen und nur, wenn niemand in der Tür steht und der Raum leer ist. Läuft beim Schließen
  jemand hinein, geht sie wieder auf.
- **Wegpunkte durch die Tür:** Sind Spieler und Gegner in verschiedenen Räumen, setzt der Raum
  alle 0,25 s einen Wegpunkt (`Enemy.Waypoint`). Ist der Spieler drinnen, laufen die Gegner
  draußen erst vor die Tür und dann hinein. Ist der Spieler draußen, laufen die Gegner drinnen
  erst zur Tür und dann hinaus. Bosse und der fliehende Trittbrettfahrer folgen keinen Wegpunkten.
- **Kiste** (`LootChest`, im Seminarraum): pulsiert leicht, solange sie zu ist. Bei Berührung
  klappt der Deckel hoch, sie ploppt kurz auf und gibt **50 XP und 15 Leben**. Sie öffnet nur
  einmal pro Ortsbesuch (`RespawnCooldown = 0`).
- **Energy-Drink-Automat** (`EnergyDrinkMachine`, an der oberen Wand bei x = 100): fester
  Körper. Bei Berührung gibt es **+25 Schild**, danach **45 s Cooldown**. In der Zeit ist er grau,
  und ein grüner Ring füllt sich. Ist der Schild schon voll, erscheint „Schild voll“ und es wird
  nichts verbraucht.
- **Spinde** (`LockerRow`, alle acht Spindreihen): in Spinde unterteilt (1 Kachel = 1 Spind).
  Jede Reihe springt alle 60–120 s auf (die erste Öffnung zufällig früher), insgesamt etwa
  alle 10 s irgendwo. Die Tür klappt in den Gang, die Reihe blitzt auf, und ein Loot springt
  heraus. 60 % sind **10 XP** (blauer Kristall), sonst **10 Schild** (türkiser Kreis).
  Nach 2 s geht der Spind wieder zu.
- **Loot** (`Pickup`): schwebt leicht und wird bei Berührung eingesammelt („+10 XP“). Er blinkt
  ab 17 s und verschwindet nach 20 s.

### Designentscheidungen
- **Wegpunkte statt Pathfinding:** Eine Tür ist die einzige Engstelle. Ein Wegpunkt pro Gegner
  kostet fast nichts und verhindert, dass Gegner an der Raumwand festhängen.
- **Tür schließt nie auf jemandem:** Sie schließt erst, wenn die Tür frei und der Raum leer ist.
  Kein Gegner wird eingesperrt, niemand eingeklemmt, und Spieler oder Gegner werden nicht von der Kollision weggeschoben.
- **Raum am Rand, Tür zum Gang:** Der Gang bleibt frei. Ober- und unterhalb des Raums bleiben
  mindestens 160 px Durchgang. Keine Bosse in den Gängen, also kein Problem mit großen Hitboxen.
- **Benutzen durch Berühren statt Taste:** Die Eingaben in `project.godot` sind mit allen geteilt.
- **Energy-Drink statt Kaffee:** laut Präsentation Energy-Drink = Schild, Kaffee = Tempo-Schub.
- **Performance:** Tür und Raum prüfen nur alle 0,1 bzw. 0,25 s. Der Automat läuft nur während
  des Cooldowns und zeichnet dann 5× pro Sekunde neu. Tweens laufen nur beim Animieren,
  das Pulsieren nur, solange Kiste bzw. Loot da sind. Keine Partikel, keine Shader.

### Test
Automatisch headless mit `tests/headless/level_test.gd` (Modus `gaenge`, Spawner und Waffen aus),
alle 14 Prüfungen bestanden:
- Automat bleibt bei vollem Schild bereit. Nach Schaden löst er aus und geht in Cooldown.
- Tür geht auf, wenn der Spieler davor steht, und bleibt offen, solange er im Raum ist.
- 4 Gegner im Gang, Spieler im Raum: Gegner kommen durch die Tür herein. Spieler wieder im Gang:
  nach 12 s ist kein Gegner mehr im Raum. Danach schließt die Tür.
- Kiste öffnet bei Berührung, ein zweites Mal nicht.
- Spinde springen auf (im Test mit 1–2 s Abstand), Loot liegt da, wird eingesammelt und
  verschwindet nach 20 s.
- Spieler im Raum, 40 Gegner über den Spawner erzeugt: keiner im Raum.

### Probleme & Lösungen
- Der erste Test „Automat bei vollem Schild“ schlug fehl. Die Test-Gegner hatten den Spieler vorher
  getroffen, der Automat hat also richtig aufgefüllt. → Test vor das Erzeugen der Gegner verschoben.

### Offene Punkte
- XP, Leben und Schild aus Kiste, Automat und Loot wirken erst, wenn Philipp `AddXp`, `Heal` und
  `RestoreShield` eingebaut hat. Bis dahin öffnen und animieren die Elemente, und es kommt je eine
  Warnung. Der „+…“-Text erscheint nur, wenn der Effekt wirklich angewendet wurde.

## 24. Test-Option `TestStartWeek` und Headless-Tests

> **Hinweis (30.11.2026):** `WeekDuration` gibt es nicht mehr. Für schnelle Testläufe gibt es `TestEnemyCountFactor`, siehe Abschnitt 32. Die Tests sind darauf umgestellt.

**Datum:** 20.11.2026
**Dateien:** `scripts/enemies/WaveManager.cs`, `tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Umsetzung
- `WaveManager.TestStartWeek` (Inspektor, Standard 1 = normales Spiel): Das Spiel startet direkt
  in dieser Woche, also auch am passenden Ort und mit ihrer Zwischenprüfung. Ein Wert größer
  als `TotalWeeks` (z. B. 15) startet direkt die Prüfungsphase.

| Ort testen | TestStartWeek |
|---|---|
| Gänge | 1 |
| Outdoor-Campus (+ Zwischenprüfung Mathe) | 3 (5) |
| Bibliothek | 6 |
| Mensa (+ Zwischenprüfung Programmieren) | 9 (10) |
| Hörsaal | 12 |
| Prüfungsphase | 15 |

- `bash tests/headless/run_tests.sh [Ordner]` baut das Projekt und startet:
  - den Gänge-Test,
  - einen 60-s-Dauerlauf für die Wochen 1, 3, 5, 6, 9, 10, 12 und 15 (Spieler mit sehr vielen
    Leben, Waffen an, Level-Ups werden automatisch gewählt). Dabei werden alle 5 s Gegner,
    Bosse, Geschosse, Bodenangriffe, Pickups und alle Nodes gezählt.
- Das Skript sichert vorher den lokalen Spielstand (`meta_progress.json`) und stellt ihn danach
  wieder her, weil Testläufe über `MetaProgress` Credits schreiben können.
- Die Tests liegen in einem eigenen Ordner und sind in keiner Spielszene eingebunden.

### Test (20.11.2026)
- Build ohne Fehler, in keinem Lauf eine `ERROR`-Meldung. Warnungen nur „Schnittstelle fehlt“,
  jede einmal pro Lauf.
- Node-Anzahl bleibt begrenzt (zusätzlich 180-s-Läufe für Woche 5, 10 und 15):
  - Normale Gegner: höchstens 50 (`MaxEnemies`).
  - Mit Boss: bis 64, weil Boss-Helfer nicht unter die Grenze fallen.
  - Geschosse der Klausur Mathe pendeln zwischen 18 und 33 (Lebensdauer 5 s).
  - Insgesamt höchstens etwa 260 Nodes. Beim Ortswechsel fällt die Zahl wieder.
- Spielstand nach den Tests unverändert.

### Offene Punkte
- ~~Boss-Helfer zählen nicht zur Obergrenze `MaxEnemies`.~~ Erledigt am 20.11.2026: neue Obergrenze
  `Boss.MaxMinionsAlive` (Standard 12). Ein Boss ruft nur so viele Helfer, bis 12 eigene Helfer
  leben. Besiegte oder beim Ortswechsel entfernte Helfer werden vor jeder Beschwörung ausgetragen.
  Test (180 s): Woche 5 höchstens 57 Gegner mit zwei Bossen (vorher 64), Woche 10 höchstens 53.
- Nach einem fertigen 180-s-Lauf brach Godot einmal beim Beenden ab
  („mutex lock failed“, nach der Ergebnisausgabe). Der Test war da schon vollständig. Das ist ein
  Problem beim Herunterfahren im Headless-Skriptmodus, kein Spielfehler. Im vollständigen Testlauf
  danach (8 Dauerläufe und der Gänge-Test, 20.11.2026) trat es nicht mehr auf. Am 30.11.2026 trat es
  erneut einmal auf (Dauerlauf Woche 6, wieder erst nach der Ergebnisausgabe), siehe Abschnitt 30.

## 25. Übersicht: Orte und ihre Elemente

> **Hinweis (30.11.2026):** Seit Abschnitt 33 haben alle Orte Kisten (füllen sich jede Woche neu) und Item-Punkte. Die aktuelle Übersicht steht in Abschnitt 33.

| Ort (Wochen) | Hindernisse | Interaktive Elemente | Stand |
|---|---|---|---|
| Gänge (1–2) | Spindreihen, Schwarzes Brett, Mülleimer | Seminarraum mit automatischer Tür und Kiste, Energy-Drink-Automat, aufspringende Spinde mit Loot | fertig (20.11.2026) |
| Outdoor-Campus (3–5) | Sprengerköpfe | 3 Rasensprenger (Gegner auf 60 %), 2 Radwege mit Fahrrad | fertig (20.11.2026) |
| Bibliothek (6–8) | 12 Bücherregale bündig an den Wänden | Ruhezone (Gegner auf 50 %) | fertig (20.11.2026) |
| Mensa (9–11) | 7 Tische (2 × 1) mit viel Abstand | Essensausgabe (1× pro Woche +20 Leben), Energy-Drink-Automat | fertig (20.11.2026) |
| Hörsaal (12–14, Prüfungsphase) | 5 Sitzreihen (6 × 1) bündig an oberer/unterer Wand | Tafel zeigt Boss-Warnung, Bossnamen und Prüfungsphase | fertig (20.11.2026) |

## 26. Leveldesign Outdoor-Campus: Rasensprenger und Radwege

**Datum:** 20.11.2026
**Dateien:** `scripts/level/SlowZone.cs`, `scripts/level/Sprinkler.cs`, `scripts/level/BikeLane.cs`,
`scenes/level/arena_campus.tscn`, `scripts/enemies/Enemy.cs`, `tests/headless/level_test.gd`

### Umsetzung und Verhalten
- **Tempo-Faktor für Gegner:** `Enemy` hat jetzt `SetSpeedModifier`/`ClearSpeedModifier` je Quelle
  und `SpeedFactor` (der kleinste Faktor gilt). Die Bewegung wird damit multipliziert.
- **`SlowZone`** (gemeinsamer Baustein, Kreis oder Rechteck): Gegner, die den Bereich betreten,
  bekommen `EnemySpeedFactor`, beim Verlassen wird er wieder entfernt. Bosse sind ausgenommen
  (`AffectBosses = false`), der Spieler wird nicht gebremst.
- **Rasensprenger** (`Sprinkler : SlowZone`, 3 Stück bei (−1200, −900), (1300, 700), (−600, 1500)):
  ein kleiner fester Sprengerkopf, um ihn ein blauer Kreis aus nassem Gras (Radius 220).
  Gegner darin laufen mit **60 %** ihres Tempos. Ein Wasserstrahl dreht sich langsam.
- **Radwege** (`BikeLane`, einer waagerecht bei y = −1700, einer senkrecht bei x = 1900,
  je 96 px breit, über die ganze Arena): graue Spur mit gestrichelter Mittellinie.
  - Alle 8–14 s (senkrecht 10–16 s) blinkt die Spur 1,2 s gelb, das ist die Warnung („Klingeln“).
  - Dann fährt ein rotes Fahrrad mit 900 px/s durch, abwechselnd in beide Richtungen.
  - Wer getroffen wird, nimmt einmal pro Durchfahrt Schaden: **Gegner 20**, **Spieler 5**.
    Bosse werden nicht getroffen (`HitsBosses = false`).

### Designentscheidungen
- **Sprenger als taktischer Ort:** Wer mitten im Sprenger steht, hat mehr Zeit gegen Verfolger.
  Das belohnt Bewegung über die weite Karte, ohne den Spieler selbst zu bremsen.
- **Fahrrad als Durchfahrt statt festes bewegliches Hindernis:** Ein fester Körper würde Spieler
  und Gegner wegschieben oder an Wänden einklemmen. Die Durchfahrt hat eine klare Warnung wie die
  Bodenangriffe der Bosse, und man kann Gegner absichtlich auf die Spur locken.
- **Spuren am Rand, Mitte frei:** Der Spieler startet in der Mitte. Auf beiden Spuren bleibt
  genug Platz zum Ausweichen (die Arena ist 5000 × 5000).
- **Performance:** Zonen arbeiten nur mit Area2D-Signalen. Der Wasserstrahl dreht nur einen
  Kind-Knoten, ohne neu zu zeichnen. Die Spur zeichnet nur während der Warnung neu, das Fahrrad
  gibt es nur während der Durchfahrt.

### Test
Headless (`level_test.gd -- campus`, Woche 3, Spawner und Waffen aus), 8 von 8 bestanden:
- 3 Sprenger und 2 Radwege vorhanden.
- Gegner im Sprenger 72 statt 120 px/s (60 %), außerhalb 120, Boss im Sprenger unverändert 70.
- Durchfahrt: Warnung ausgelöst, Hausaufgaben-Stapel auf der Spur von 45 auf 25 HP,
  Spieler auf der Spur genau einmal getroffen, Spur danach wieder frei.
- Dauerläufe Woche 3 und 5 (je 60 s, mit Zwischenprüfung Mathe): keine Fehler,
  6 bzw. 3 Durchfahrten, höchstens 37 Gegner und 163 Nodes.
- Die Gänge-Tests laufen mit dem neuen Tempo-Faktor weiterhin alle durch.

### Offene Punkte
- Sound für Klingel und Treffer: `Triggered("fahrrad_klingel")` und `Triggered("fahrrad_treffer")` (Tim).

## 27. Leveldesign Bibliothek: Ruhezone und Bücherregale

**Datum:** 20.11.2026
**Dateien:** `scenes/level/arena_bibliothek.tscn`, `tests/headless/level_test.gd`

### Umsetzung und Verhalten
- **Ruhezone** (`SlowZone`, Rechteck 800 × 600 bei (−650, −600), oben links von der Mitte):
  hellblaue Fläche mit der Aufschrift „Ruhezone“. Der Rand pulsiert langsam (alle 3 s).
  Gegner darin laufen mit **50 %** ihres Tempos, beim Verlassen wieder normal.
  Bosse und der Spieler werden nicht gebremst.
- **Bücherregale** (12 × `Obstacle`, braun):
  - links und rechts je 4 senkrechte Regale (1 × 4 Kacheln), bündig an der Wand,
  - oben und unten je 2 waagerechte Regale (4 × 1 Kacheln), bündig an der Wand.
  - Die Mitte bleibt frei.
- Es war kein neuer Code nötig: Ruhezone und Regale nutzen `SlowZone` (Abschnitt 26) und `Obstacle` (Abschnitt 12).

### Designentscheidungen
- **Zone nicht in der Mitte:** Der Spieler startet beim Ortswechsel in der Mitte. Läge die Ruhezone
  dort, wäre sie ein sicherer Startplatz. So muss man sie erst erreichen.
- **Regale bündig an der Wand:** Ein Spalt zwischen Regal und Wand wäre schmaler als manche Gegner
  und eine Falle für Gegner, die direkt verfolgen. Bündig gibt es keinen solchen Spalt.
- **Nur 50 % statt stehen bleiben:** Die Zone gibt Luft, macht den Spieler aber nicht unangreifbar.

### Test
Headless (`level_test.gd -- bibliothek`, Woche 6), 9 von 9 bestanden:
- Ruhezone und 12 Regale vorhanden.
- In der Zone: Standard-Gegner 60 statt 120 px/s, Deadline 110 statt 220. Außerhalb 120.
  Boss (Zwischenprüfung Programmieren) in der Zone unverändert 75.
- Ein Gegner, der aus der Zone gesetzt wird, läuft wieder mit 120.
- Spieler am linken und unteren Rand, je 40 Spawns: keiner in einem Regal.
- Dauerlauf Woche 6 (60 s): keine Fehler, höchstens 36 Gegner und 159 Nodes.

### Probleme & Lösungen
- Die Prüfung „nach Verlassen wieder normales Tempo“ war zuerst zu schwach: Der Gegner war nach
  5 s noch in der Zone, die Prüfung ging dadurch trivial durch. → Der Gegner wird jetzt aus der Zone
  gesetzt und dann gemessen.

## 28. Leveldesign Mensa: Essensausgabe, Energy-Drink-Automat und Tische

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). Die Essensausgabe heilt jetzt wirklich (`Heal`). Der Mensa-Test verletzt den Spieler deshalb vor der neuen Woche erneut, sonst wäre er voll („Satt“).

**Datum:** 20.11.2026
**Dateien:** `scripts/level/FoodCounter.cs`, `scenes/level/arena_mensa.tscn`, `tests/headless/level_test.gd`

### Umsetzung und Verhalten
- **Essensausgabe** (`FoodCounter`, Theke 320 × 64, bündig an der oberen Wand in der Mitte):
  - Ist sie bereit, steht ein Tablett mit Teller auf der Theke, und die Theke pulsiert leicht.
  - Berührt der Spieler die Theke (bis 60 px davor), bekommt er **+20 Leben** (`PlayerBridge.Heal`).
    Danach ist die Theke leer und pulsiert nicht mehr.
  - Bei vollem Leben erscheint „Satt“ und es wird nichts verbraucht.
  - **Einmal pro Woche:** Beim nächsten `WaveManager.WeekChanged` ist sie wieder bereit
    (`Triggered("essen_bereit")`). Steht der Spieler gerade davor, wird sofort ausgegeben.
  - Beim Ortswechsel in die Mensa (Woche 9) ist sie sofort bereit.
- **Energy-Drink-Automat** (wie in den Gängen, Abschnitt 23) bündig an der oberen Wand bei x = 900.
- **Tische** (7 × `Obstacle`, 2 × 1 Kacheln) bei (±900, ±700), (0, 1000) und (±1300, 0).
  Um die Mitte bleiben mindestens 600 px frei.

### Designentscheidungen
- **Heilung an die Woche gekoppelt:** passt zum Thema (einmal Mittagessen pro Woche) und lässt
  sich nicht ausnutzen. Die Woche kommt über das vorhandene Signal `WeekChanged`.
- **Tische freistehend, aber klein und weit auseinander:** In Woche 10 kommt die Zwischenprüfung
  Programmieren mit Sturmangriff. Kleine Tische geben Deckung, ohne den Sturmangriff zu blockieren.
  Gegner rutschen an 2 × 1 Kacheln ohne Wegfindung vorbei.
- **Theke und Automat bündig an der Wand:** kein Spalt, in dem Gegner hängen bleiben.

### Test
Headless (`level_test.gd -- mensa`, Woche 9), 8 von 8 bestanden:
- 7 Tische vorhanden.
- Essensausgabe bei vollem Leben nicht verbraucht. Nach Schaden gibt sie aus und ist leer,
  in derselben Woche kein zweites Mal.
- Simulierte neue Woche (`WeekChanged`) mit Spieler vor der Theke: wieder bereit und sofort ausgegeben.
- Energy-Drink-Automat löst bei leerem Schild aus.
- Je 40 Spawns neben einem Tisch und vor der Theke: keiner in einem Hindernis.
- Dauerläufe Woche 9 und 10 (je 60 s, mit Zwischenprüfung Programmieren): keine Fehler,
  höchstens 52 Gegner (50 plus 2 Boss-Helfer) und 204 Nodes.

### Offene Punkte
- Die Heilung wirkt erst mit `PlayerStats.Heal` von Philipp.
- Sounds: `Triggered("essen")` und `Triggered("essen_bereit")` (Tim).

## 29. Leveldesign Hörsaal: Sitzreihen und Tafel

**Datum:** 20.11.2026
**Dateien:** `scripts/level/Blackboard.cs`, `scenes/level/arena_hoersaal.tscn`, `tests/headless/level_test.gd`

### Umsetzung und Verhalten
- **Sitzreihen** (5 × `Obstacle`, 6 × 1 Kacheln, violett-grau), bündig an der Wand:
  oben bei x = ±1200, unten bei x = −1200, 0 und 1200. Die gesamte Mitte bleibt frei.
  Boss-Geschosse verschwinden an Hindernissen, die Reihen sind also Deckung am Rand.
- **Tafel** (`Blackboard`, 640 × 44, oben in der Mitte an der Wand, **ohne Kollision**):
  dunkelgrüne Tafel mit Holzrahmen und Kreideschrift. Sie hört auf die Signale des WaveManagers:

| Signal | Tafel zeigt |
|---|---|
| (Start) | „Vorlesung“ |
| `BossWarning` | „<Boss> in 5 s!“, blinkt 3× rot (`Triggered("tafel_warnung")`) |
| `BossSpawned` | Name des Bosses |
| `ExamPhaseStarted` | „Prüfungsphase“, blinkt 2× |
| `SemesterFinished` | „Bestanden!“ |

### Designentscheidungen
- **Bossarena bleibt frei:** Hier finden ab Woche 12 die Prüfungsphase und der Endboss statt.
  Keine Zonen, keine Fahrräder, nichts, was Bodenangriffe oder Bossbewegung verändert.
- **Sitzreihen bündig an der Wand statt mit Gang dahinter:** Ein Gang hinter den Reihen wäre
  schmaler als der Professor (Durchmesser 224). Der Spieler könnte sich dort vor dem Kontaktschaden
  verstecken. Bündig gibt es dieses Versteck nicht.
- **Tafel ohne Kollision:** reine Anzeige. Sie macht die Warnung aus Folie 7 der Präsentation
  („Warnung vor dem nächsten Prüfungs-Boss“) schon im Level sichtbar, bis Fabians UI sie übernimmt.

### Test
Headless (`level_test.gd -- hoersaal`, Woche 12), 10 von 10 bestanden:
- 5 Sitzreihen vorhanden. Die Tafel zeigt „Vorlesung“, nach `BossWarning` „Testklausur in 5 s!“,
  nach `ExamPhaseStarted` „Prüfungsphase“.
- Endboss „Der Professor“ 20 s lang im Hörsaal, Spieler läuft im Kreis: Er bewegt sich
  (1300 px Weg), bleibt in der Arena, bis zu 8 Bodenangriffe und 52 Geschosse gleichzeitig.
- Je 40 Spawns vor einer Sitzreihe und vor der Tafel: keiner in einem Hindernis.
- Dauerläufe Woche 12 und Prüfungsphase (15), je 60 s: keine Fehler, höchstens 50 Gegner
  und 250 Nodes. In der Prüfungsphase zeigte die Tafel die Warnung vor der Klausur Mathe 1.

## 30. Spawns prüfen den ganzen Körper (Fix)

**Datum:** 30.11.2026
**Dateien:** `scripts/enemies/SpawnPlacement.cs` (neu), `scripts/enemies/EnemySpawner.cs`,
`scripts/enemies/Boss.cs`, `scripts/enemies/WaveManager.cs`, `tests/headless/level_test.gd`,
`tests/headless/run_tests.sh`

### Problem (aus der Prüfung vom 30.11.2026)
- Der Spawner prüfte nur den **Mittelpunkt** eines Gegners. Der Körper konnte deshalb in einem
  Hindernis stecken: an Spinden in den Gängen, am Tisch bei (0, 1000) in der Mensa, und der Professor
  (Radius 112) an den Sitzreihen im Hörsaal.
- Die **Notlösung** nach 20 erfolglosen Versuchen (Spieler in einer Ecke oder im Seminarraum) schob den
  Punkt nur in die Arena und prüfte sonst nichts. Dabei landete einmal ein Gegner mit dem Mittelpunkt
  in einem Hindernis und einmal einer im Seminarraum.
- **Boss-Helfer** (`Boss.SummonMinions`) wurden nur an die Arenawand geklemmt. Neben einer Sitzreihe
  im Hörsaal lagen im Test alle 60 Helfer im Hindernis.
- **Bosse beim Ortswechsel** wurden nur in die neue Arena geschoben. Ein Boss bei (900, 700) in der
  Bibliothek stand danach mitten in einem Mensa-Tisch.

### Umsetzung
- Neuer Baustein **`SpawnPlacement`** (statisch):
  - `BodyRadius(node)`: Radius aus der Kollisionsform (Kreis: Radius, Rechteck: halbe Diagonale).
  - `IsFree(tree, pos, radius, wallMargin)`: Der Kreis liegt ganz in der Arena (plus Abstand zur Wand),
    berührt keine `NoSpawnZone` und überlappt kein Hindernis (Group `"obstacles"`).
  - `FindFreeNear(tree, pos, radius)`: sucht ab `pos` in Ringen nach außen die nächste freie Stelle.
- Die Prüfung ist **rein geometrisch** über die Kollisionsformen der Hindernisse, nicht über die Physik.
  Grund: Beim Ortswechsel entstehen die neue Arena und z. B. ein Boss im selben Frame. Die Physik kennt
  die neuen Hindernisse zu diesem Zeitpunkt noch nicht (das hat der Test gezeigt).
- **`EnemySpawner.SpawnScene`** bestimmt zuerst den Radius des Gegners. `FindSpawnPosition` prüft bei
  allen 20 Versuchen den ganzen Körper (Mittelpunkt weiterhin mindestens 100 px von der Wand).
  Die Notlösung schiebt den Punkt in die Arena und sucht von dort mit `FindFreeNear` die nächste freie
  Stelle. Sie landet also nie in Hindernissen oder Sperrzonen. Die alte Punktabfrage `IsBlocked` ist entfernt.
- **`Boss.SummonMinions`**: Jeder Helfer kommt an die nächste freie Stelle zu seinem Platz im Kreis.
- **`WaveManager.ChangeLocation`**:
  - Die alte Arena wird sofort aus dem Baum genommen (nicht nur zum Löschen vorgemerkt), damit ihre
    Hindernisse die Platzierung in der neuen Arena nicht verfälschen.
  - Bosse werden in die Arena geschoben und dann an die nächste freie Stelle gesetzt.
  - Der Spieler kommt in die Mitte bzw. an die nächste freie Stelle.
- Die Seminarraum-Wand, die 32 px in die Arenawand ragt, bleibt wie besprochen. Sie stört nicht:
  Die Prüfung arbeitet mit der Arena-Begrenzung, und dort ist die Wand ohnehin.

### Designentscheidungen
- **Ein gemeinsamer Baustein** für Spawner, Helfer und Ortswechsel. Die Regeln für „frei“ stehen nur an einer Stelle.
- **Nächste freie Stelle statt Abbruch:** Ein Spawn fällt nie aus. Bei Bossen wäre ein ausgefallener
  Spawn ein übersprungener Boss.
- **Kosten:** Die Prüfung läuft nur beim Spawnen, nicht jeden Frame. Pro Ort gibt es höchstens etwa
  20 Hindernisse.

### Test
- Neue dauerhafte Tests in `level_test.gd`:
  - `spawn <woche>` (Wochen 1, 5, 6, 9, 12): Spieler in der Mitte, in allen Ecken, an allen Kanten und
    im Seminarraum. Je Ort 360–400 Standard-Gegner, 135–150 Stapel und 90 Spawns des größten Bosses dort.
    Dazu ein Boss direkt neben einem Hindernis, der in 3,5 s 60 Helfer ruft (geprüft im Moment des Erscheinens).
  - `ortswechsel`: Boss in der Bibliothek auf die spätere Tisch-Position (900, 700), Wechsel in die Mensa.
  - Geprüft wird doppelt: geometrisch und über die Physik, ob der Körper ein Hindernis, eine Wand oder eine Sperrzone berührt.
- **Gegenprobe mit dem alten Code:** Die Tests schlagen an.
  - Gänge: 9 von 400 bzw. 7 von 150 Spawns überlappen, darunter Spawns im Seminarraum, dazu 13 von 60 Helfern.
  - Mensa: 4, 3 und 3 Spawns, dazu 15 von 60 Helfern.
  - Hörsaal: Professor 5 von 90, Helfer 60 von 60.
  - Ortswechsel: Boss im Tisch.
- **Mit dem Fix: 0 Überlappungen** in allen Fällen. Der Ortswechsel setzt den Boss frei.
- Komplette Suite grün:
  - Orte: Gänge 14/14, Campus 8/8, Bibliothek 9/9, Mensa 8/8, Hörsaal 10/10.
  - 8 Dauerläufe ohne `ERROR`, höchstens 52 Gegner und 250 Nodes.

### Probleme & Lösungen
- Der erste Ortswechsel-Test fand den alten Fehler nicht. Er prüfte nur über die Physik, und die kannte
  die gerade geladene Mensa noch nicht. → Geometrische Prüfung ergänzt, danach schlug die Gegenprobe an.
- Der bekannte Abbruch beim Beenden („mutex lock failed“, Abschnitt 24) trat einmal wieder auf
  (Dauerlauf Woche 6), erst nach der Ergebnisausgabe. Der Test war vollständig. Das ist kein Spielfehler,
  sondern ein Problem beim Herunterfahren im Headless-Skriptmodus.

### Offene Punkte
- Liegt der Spieler direkt an einer Wand, kann die Notlösung einen Gegner näher als `SpawnDistance`
  (700 px) setzen, weil sie die nächste freie Stelle nimmt. Das ist selten und war vorher genauso.

## 31. Schwierigkeitskurve als Daten

**Datum:** 30.11.2026
**Dateien:** `scripts/enemies/WeekBalance.cs`, `scripts/enemies/EnemySpawnEntry.cs`,
`scripts/enemies/SemesterBalance.cs` (neu), `data/Enemies/semester_balance.tres` (neu),
`scripts/enemies/WaveManager.cs`, `scripts/enemies/EnemySpawner.cs`, `main.tscn`, `tests/headless/*`

### Umsetzung
- Die Kurve des Semesters liegt jetzt als **Ressource** in `data/Enemies/semester_balance.tres`.
  Sie ist im Inspektor bearbeitbar, Balancing geht ohne Code.
  - **`WeekBalance`** (je Woche und einmal für die Prüfungsphase): `SpawnInterval`, `EnemiesPerSpawn`
    (Gruppengröße), `MaxEnemies` (Obergrenze gleichzeitig lebender Gegner) und `HealthMultiplier`.
  - **`EnemySpawnEntry`** (je Gegnertyp): `Scene`, `FromWeek`, `UntilWeek` (0 = bis zum Ende) und `Weight`.
    Mehrere Einträge für denselben Typ addieren sich.
  - **`SemesterBalance`**: `Weeks` (Eintrag 0 = Woche 1), `ExamPhase` und `Enemies`.
    Fehlen Wochen, gilt die letzte weiter. `Validate()` meldet Lücken als Warnung beim Start.
- Der **WaveManager** hat statt der alten Einzelwerte (`StartInterval`, `IntervalStep`, `MinInterval`,
  `HealthGrowthPerWeek`, `ExamPhaseSpawnInterval`, `BasicEnemy`, `Deadline`, …) nur noch `Balance`.
  Zu Beginn jeder Woche überträgt er deren Werte auf den Spawner, in der Prüfungsphase die Werte von `ExamPhase`.
  Ist `Balance` leer, lädt er die Standarddatei und warnt.
- Der **Spawner** kann jetzt Gruppen: Pro Spawn kommen `EnemiesPerSpawn` Gegner, jeder mit eigenem Typ
  und eigener freier Position (Abschnitt 30). Die Obergrenze wird nie überschritten, eine Gruppe wird notfalls gekürzt.

### Startwerte

| Woche | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | Prüfung |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Intervall (s) | 1,5 | 1,4 | 1,3 | 1,2 | 1,1 | 1,0 | 1,8 | 1,6 | 1,4 | 1,2 | 1,0 | 1,2 | 0,9 | 0,9 | 1,6 |
| Gegner pro Spawn | 1 | 1 | 1 | 1 | 1 | 1 | 2 | 2 | 2 | 2 | 2 | 3 | 3 | 3 | 2 |
| Gegner pro Sekunde | 0,67 | 0,71 | 0,77 | 0,83 | 0,91 | 1,0 | 1,11 | 1,25 | 1,43 | 1,67 | 2,0 | 2,5 | 3,33 | 3,33 | 1,25 |
| Obergrenze | 30 | 32 | 34 | 36 | 38 | 42 | 44 | 46 | 48 | 50 | 52 | 55 | 58 | 60 | 50 |
| Leben | ×1,00 | ×1,06 | ×1,12 | ×1,18 | ×1,24 | ×1,30 | ×1,36 | ×1,42 | ×1,48 | ×1,54 | ×1,60 | ×1,66 | ×1,72 | ×1,78 | ×1,78 |

Gegnermix (unverändert): Standard ab Woche 1 (Gewicht 2), Deadline ab 3 und nochmal ab 9, Müdigkeit ab 4,
Hausaufgaben-Stapel ab 5 und nochmal ab 9, Trittbrettfahrer ab 6.

### Designentscheidungen
- **Gleiche Gegner pro Sekunde wie vorher:** Die Rate (Gegner pro Spawn ÷ Intervall) entspricht in
  jeder Woche genau der alten Formel. Philipps Waffen-Balancing (`design/balance-waffen.md`) bleibt damit gültig.
- **Mehr Gegner zugleich und Gruppen:** Neu steigt die Obergrenze von 30 auf 60, statt durchgehend 50 zu sein.
  Ab Woche 7 kommen Gegner zu zweit, ab Woche 12 zu dritt. So steigt die gefühlte Gegneranzahl, ohne
  den Gegnerstrom zu verändern. Früh im Semester ist die Grenze niedriger als vorher, spät höher.
- **Ressource statt JSON:** Godot-Ressourcen lassen sich im Inspektor bearbeiten, Szenen direkt
  zuweisen (keine Pfade als Text) und werden vom Editor geprüft. `data/` nutzt Philipp schon für
  `PassiveUpgrades.tres`, meine Daten liegen getrennt in `data/Enemies/`.
- **Gegnertypen als Einträge „ab Woche“ statt als Liste je Woche:** Ein neuer Gegner ist ein einziger
  Eintrag (wichtig für Mail-Spammer und Dasher in Punkt 3).
- Die Datei wurde von Godot selbst gespeichert (über ein temporäres Skript), nicht von Hand geschrieben.

### Test
- Neuer Test `kurve`: alle 14 Wochen und die Prüfungsphase im Schnelldurchlauf.
  - Intervall, Gruppe, Obergrenze, Leben und Gegnermix des Spawners stimmen in jeder Woche mit der Datei überein.
  - Keine Woche wird leichter als die vorige: Obergrenze, Leben und Rate sinken nie.
  - Die Prüfungsphase nutzt ihre eigenen Werte.
- Neuer Test `gruppe` (Woche 12): Ein Spawn bringt 3 Gegner. Bei Obergrenze 4 wird die nächste Gruppe auf 1 gekürzt.
- Komplette Suite grün: alle 13 Prüf-Läufe ohne Fehler, 8 Dauerläufe ohne `ERROR`.
  Höchstens 58 Gegner (Woche 12, Grenze 55 plus Boss-Helfer aus Woche 10) und 248 Nodes.

### Offene Punkte
- Die Startwerte sind ein Vorschlag. Zusammen mit Philipp im Spiel abstimmen (`design/balance-waffen.md`, Abschnitt 8).

## 32. Wochen enden durch Besiegen statt nach Zeit

**Datum:** 30.11.2026
**Dateien:** `scripts/enemies/WaveManager.cs`, `scripts/enemies/EnemySpawner.cs`, `scripts/enemies/WeekBalance.cs`,
`data/Enemies/semester_balance.tres`, `tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Umsetzung und Verhalten
- **Gegner pro Woche** stehen in den Balance-Daten (`WeekBalance.EnemyCount`):

| Woche | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Gegner | 20 | 22 | 24 | 26 | 28 | 30 | 34 | 38 | 44 | 50 | 60 | 75 | 90 | 100 |

  Das entspricht etwa 30 s im bisherigen Spawn-Tempo (Abschnitt 31).
- **Spawner:** spawnt pro Woche genau diese Zahl (`StartQuota`), weiterhin mit Intervall, Gruppen und
  Obergrenze. Er meldet jeden dieser Gegner mit `EnemySpawned(enemy)`. Kann ein Gegner gerade nicht
  entstehen (Obergrenze erreicht), wird er später nachgeholt. Boss-Helfer gehören nicht zur Woche.
- **Zählen:** Ein Gegner der Woche gilt als erledigt, sobald er die Szene verlässt (`TreeExiting`).
  Das gilt für besiegt (`Died`, danach `QueueFree`) und für entkommen (Trittbrettfahrer).
- **Woche geschafft**, wenn alle Gegner gespawnt und erledigt sind und, in Bosswochen (5 und 10),
  die Zwischenprüfung besiegt ist. Dann:
  1. Signal `WeekCleared(week)`, Konsole „Woche X geschafft!“,
  2. Pause `WeekBreak` (3 s). Folgt eine Bosswoche, dauert sie mindestens `BossWarningTime` (5 s), und in
     dieser Pause kommt die `BossWarning`. Vorher hing die Warnung am Wochen-Timer.
  3. Nächste Woche (`WeekChanged`) bzw. nach Woche 14 die Prüfungsphase.
- **Prüfungsphase unverändert:** Gegner spawnen ohne Kontingent weiter, das Ende bestimmen die Klausur-Bosse.
- **Fortschritt für die UI:** `EnemiesRemainingChanged(remaining, total)` kommt beim Wochenstart und bei
  jedem erledigten Gegner. Der Boss zählt dabei nicht mit, er hat eigene Signale (`BossSpawned`, `HealthChanged`).
  Dazu kommen die Eigenschaften `WeekTotal`, `WeekResolved`, `WeekRemaining` und `InWeekBreak`.

### Absicherung, damit eine Woche nie hängen bleibt
1. **Nachzügler holen:** Sind nur noch ≤ `StragglerCount` (5) Gegner übrig, den Boss mitgezählt, und
   wurde seit `StragglerTime` (15 s) keiner erledigt, kommen alle übrigen Gegner der Woche, die weiter als
   `StragglerMinDistance` (600 px) entfernt sind, an freie Stellen im Spawn-Abstand um den Spieler
   (`SpawnPlacement`). Das gilt auch für den Boss. Wiederholt sich alle 15 s. Signal `StragglersRelocated(count)`.
   So kommen festgefahrene, eingeklemmte und weit entfernte Gegner wieder ins Spiel.
2. **Spawn-Garantie:** Fehlende Spawns werden nachgeholt, nicht vergessen.
3. **Notbremse:** Nach `MaxWeekDuration` (240 s, 0 = aus) gilt die Woche als geschafft. Es kommt eine
   Warnung im Log, es wird nichts mehr nachgespawnt, übrige Gegner bleiben als normale Gegner.
   Ein Boss wird davon nicht beendet: Eine Bosswoche endet immer mit seinem Sieg (dafür greifen die Nachzügler).

### Designentscheidungen
- **„Verlässt die Szene“ statt „Died“ zählen:** deckt besiegt und entkommen mit einer Regel ab und
  funktioniert auch mit dem geplanten Object Pooling (dann verlässt ein Gegner die Szene beim Zurücklegen).
- **Gegnerzahlen als Daten:** Balancing ohne Code. `TestEnemyCountFactor` (Standard 1) skaliert sie für Tests.
- **Boss nicht im Zähler:** „noch 3 von 28 Gegnern“ bleibt verständlich, auch wenn ein Boss dabei ist.
- **Nachzügler ab 600 px:** Gegner im Spawn-Abstand (700 px) können dabei ebenfalls versetzt werden, aber nur
  nach 15 s ohne einen einzigen Kill und nur an eine andere Stelle im gleichen Abstand. Das ist harmlos.

### Was andere betrifft (nicht geändert)
- **Philipp:** `ExperienceSystem` (`WeekChanged`, `CurrentWeek`) und `RunManager` (`CurrentWeek`,
  `SemesterFinished`) funktionieren unverändert. Das Balancing in `design/balance-waffen.md` und Story 009
  rechnet aber mit 30-s-Wochen (XP pro Woche, Spieldauer) und muss auf „feste Gegnerzahl pro Woche“ umgerechnet werden.
- **Tim:** `SoundManager` (`WeekChanged`, `SemesterFinished`) funktioniert unverändert. Optional ein Sound für `WeekCleared`.
- **Fabian:** Es gibt noch keinen UI-Code. Die Präsentation plant „Semesterwoche mit Timer“ im HUD.
  Statt eines Timers: „noch X von Y“ über `EnemiesRemainingChanged`, eventuell „Woche geschafft“ über `WeekCleared`.
- **Alle:** „1 Woche = 1 min“ aus der Präsentation gilt nicht mehr, Wochen haben keine feste Länge.

### Testwerte (Standard)
`TestStartWeek` 1, `TestEnemyCountFactor` 1, `MaxWeekDuration` 240, `WeekBreak` 3. `WeekDuration` gibt es nicht mehr.

### Test
- Neuer Test `wochenende` mit fünf Fällen, alle bestanden:
  - `kills`: 5 Gegner. Nach 4 Kills „noch 1 von 5“, Woche läuft. Letzter Gegner verschwindet ohne `Died`:
    Woche geschafft, 3 s Pause, dann Woche 2 mit 6 Gegnern.
  - `trittbrett`: Woche nur aus Trittbrettfahrern. Woche geschafft, nachdem sie entkommen sind.
  - `boss`: Woche 5, alle Gegner besiegt, Boss lebt: Woche läuft weiter. Boss besiegt: Woche geschafft.
  - `nachzuegler`: 4 Gegner in Ecken festgesetzt (Tempo 0). Nach 2 s (Testwert) alle zum Spieler geholt, alle stehen frei.
  - `notbremse`: Notbremse 6 s (Testwert): Woche 3 endet mit Warnung, obwohl Gegner leben, nichts wird nachgespawnt.
- `kurve` und `ortswechsel` laufen jetzt mit `TestEnemyCountFactor = 0` (Wochen sofort geschafft).
  `kurve` prüft zusätzlich, dass die Gegnerzahl pro Woche steigt.
- Komplette Suite grün: 86 Prüfungen, 8 Dauerläufe ohne `ERROR`.

### Probleme & Lösungen
- Der Notbremse-Test fand einen echten Fehler: `StartQuota(SpawnedCount)` setzte den Zähler zurück, bevor er
  gelesen wurde. Die Woche hätte danach weiter gespawnt, statt zu enden. → Eigene Methode `StopQuota()`, die
  Gesamtzahl bleibt für die Anzeige stehen.
- Der erste Nachzügler-Test erzeugte 6 Gegner, die Regel greift aber erst ab ≤ 5. → Test auf 4 Gegner umgestellt.

## 33. Kisten und Item-Punkte auf allen Orten

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). Kisten und Loot aus Item-Punkten wirken jetzt. Die Hinweise „keine Wirkung“ unten sind erledigt.

**Datum:** 30.11.2026
**Dateien:** `scripts/level/ItemSpawnPoint.cs` (neu), `scripts/level/LootChest.cs`,
`scenes/level/arena_campus.tscn`, `arena_bibliothek.tscn`, `arena_mensa.tscn`, `arena_hoersaal.tscn`,
`tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Ursache: warum es Kisten und Items nur in den Gängen gab
- Kisten (`LootChest`), Loot (`Pickup`) und Spinde (`LockerRow`) sind **eigene Leveldesign-Elemente**
  in `scripts/level/`. Es gibt kein System von Philipp dafür.
- Sie waren nur in `arena_gaenge.tscn` **platziert** (Kiste im Seminarraum, Loot aus den Spinden).
  Es ging also nur um die Platzierung.
- Dass Items im Moment **keine Wirkung** haben, ist ein anderes Thema: Es fehlen weiterhin
  `AddXp`, `Heal` und `RestoreShield` bei Philipp (Abschnitt 22). Bis dahin öffnen und animieren
  Kisten und Loot, und es kommt je eine Warnung „Schnittstelle fehlt“.

### Umsetzung und Verhalten
- **Kisten füllen sich jede Woche neu** (`LootChest.RefillEachWeek`, Standard an): Bei
  `WaveManager.WeekChanged` schließt sich eine geöffnete Kiste wieder, pulsiert und kann erneut
  geöffnet werden (`Triggered("kiste_voll")`). Das gilt auch für die Kiste im Seminarraum.
  Grund: Wochen enden jetzt durch Besiegen, ein Ort dauert 2–3 Wochen.
- **Neu: `ItemSpawnPoint`** (Item-Punkt):
  - Ein dezenter weißer Kreis am Boden zeigt die Stelle.
  - Das erste Loot kommt nach zufällig 0–20 s, danach alle 40–70 s, aber nur, wenn das letzte
    eingesammelt oder verschwunden ist. Es liegen also nie mehrere Loots am selben Punkt.
  - Das Loot springt an die nächste freie Stelle (`SpawnPlacement`), nie in Hindernisse.
  - Art nach Gewichten: XP 5, Schild 3, Leben 2. Menge je 10. Alles per `[Export]` einstellbar.
  - `Triggered("item_erscheint")` für Sound.

| Ort | Kisten | Item-Punkte | Besonderheit |
|---|---|---|---|
| Gänge | 1 (Seminarraum) | – | dazu Loot aus den Spinden (Abschnitt 23) |
| Outdoor-Campus | 2, in entfernten Ecken (2250, −2250) und (−2250, 2250) | 4 | ein Punkt im nassen Gras des Sprengers, alle abseits der Radwege |
| Bibliothek | 1, Ecke oben rechts zwischen den Regalen | 3 | ein Punkt mitten in der Ruhezone |
| Mensa | 1, unten links | 3 | abseits der Tische |
| Hörsaal | 1, seitlich links (−1550, 0) | 2 | vor den Sitzreihen, die Mitte bleibt frei für Bosse |

### Designentscheidungen
- **Kisten in entfernten Ecken, Items verteilt:** Erkunden lohnt sich, besonders auf dem großen Campus.
- **Item-Punkte an taktischen Orten** (Sprenger, Ruhezone): Dort ist man ohnehin sicherer, so entsteht
  ein Grund, diese Orte aufzusuchen.
- **Hörsaal dezent:** nur eine Kiste und zwei Punkte am Rand, damit die Bosskämpfe unverändert bleiben.
- **Ein Loot pro Punkt:** Loot kann sich nicht stapeln. Die Zahl der Pickups bleibt begrenzt
  (Performance), im Dauerlauf waren es höchstens 4 gleichzeitig.

### Test
- Neuer Test `items <ort>` für alle 5 Orte, alle bestanden (32 Prüfungen):
  - richtige Anzahl Kisten und Item-Punkte,
  - alle stehen frei von Hindernissen und Wänden (Radius 40). Sperrzonen gelten nur für Gegner, die
    Seminarraum-Kiste steht absichtlich im Raum,
  - jeder Punkt erzeugt Loot an einer freien Stelle, kein zweites, solange das erste liegt,
  - Loot wird eingesammelt, Kiste öffnet, nach `WeekChanged` ist die Kiste wieder voll.
- Komplette Suite grün: 118 Prüfungen, 8 Dauerläufe ohne `ERROR`.

### Probleme & Lösungen
- Der erste Items-Test meldete die Seminarraum-Kiste als „in Sperrzone“. Das ist kein Fehler: Die
  Sperrzone verhindert nur Gegner-Spawns im Raum. → Test prüft für Kisten und Items nur Hindernisse und Wände.

### Offene Punkte
- **Philipp:** Ohne `AddXp`, `Heal` und `RestoreShield` haben Kisten und Loot keine Wirkung.
- **Tim:** neue Ereignisse `kiste_voll` und `item_erscheint`.
- **Fabian:** Grafik für Item-Punkte (heute ein weißer Kreis), Kisten und Loot.

## 34. Hindernisse im mittleren Bereich und Flächen-Test

**Datum:** 30.11.2026
**Dateien:** `scripts/level/Obstacle.cs`, alle fünf `scenes/level/arena_*.tscn`,
`tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Umsetzung
- **Prinzip:** Jede Map hat eine **freie Mitte** (Startpunkt, Bosse, Sturmangriff), einen **Mittelring**,
  in dem man sich tatsächlich bewegt, und den **Rand**. Die neuen Hindernisse stehen im Mittelring.
- `Obstacle` hat die neue Option **`Round`**: Kreis mit Kreis-Kollision, Durchmesser = kleinere Seite.
  Kleine Hindernisse entstehen über `TileSize` (Laternen 32 px, Mülleimer 40 px, Infosäulen 48 px).
- Alle Positionen wurden vorab mit einem Planungsskript gegen feste Regeln geprüft:
  - mindestens **170 px** Lücke zwischen Hindernissen (größte normale Gegner plus Rand),
    im Hörsaal **240 px** (Professor, Durchmesser 224),
  - zur Wand **bündig oder mindestens 170 px** (keine Schlitze),
  - freie Mitte, Radwege (+60 px), Sprengerkreise (+40 px), Kisten und Item-Punkte (80 px), vor Theke und Automat.

| Ort | Neu (Mittelring) | Verschoben | freie Mitte |
|---|---|---|---|
| Gänge | 2 Bänke, 2 Pflanzen, 2 Infosäulen | Mülleimer 3 von (300, −300) nach (300, −450) | 400 |
| Outdoor-Campus | Brunnen (Ø 256) mit 3 Bänken bei (0, −750), 2 Pavillons (4 × 3), 4 Hecken (5 × 1), 12 Bäume (Ø 128, in 2er-Gruppen), 3 Fahrradständer neben den Radwegen, 5 Laternen, 4 Mülleimer (34) | – | 450 |
| Bibliothek | 4 freistehende Regalreihen (1 × 3), 2 Lesetische in der Ruhezone, 2 Lerninseln (2 × 2), Kopierer, Globus (10) | 4 Wandregale (links 3, rechts 2 und 3, oben 2) entfernt, dafür die freistehenden Reihen | 450 |
| Mensa | 4 Tische, Salatbar (3 × 1), 4 Pflanzen (9) | Tisch 6 und 7 von (±1300, 0) nach (±650, 0) | 500 |
| Hörsaal | 4 Säulen (Ø 128) bei (±1200, ±550), Rednerpult vor der Tafel (5) | – | 750 |

### Designentscheidungen
- **Einzelne Hindernisse und lockere Gruppen statt Wänden:** Die Gegner haben keine Wegfindung. An einzelnen,
  konvexen Hindernissen rutschen sie entlang. U-Formen oder enge Spalten würden sie festhalten.
- **Campus:** Brunnen-Platz nördlich des Starts als Treffpunkt, Pavillons als große Deckungsinseln,
  versetzte Hecken und Baumgruppen brechen das Im-Kreis-Laufen auf. Fahrradständer stehen neben den Radwegen.
- **Bibliothek:** Regalreihen gehören in die Mitte des Raums, nicht nur an die Wand. Die Lesetische geben der Ruhezone einen Sinn.
- **Mensa und Hörsaal:** Die Mitte bleibt für den Sturmangriff (Woche 10) und die Bosse frei.
  Die Säulen im Hörsaal sind Deckung gegen Geschosse, weit weg von der Mitte.
- **Farben als Platzhalter** je Art (Baum dunkelgrün, Hecke grün, Brunnen hellblau, Pavillon beige, Bank und Tisch braun …).
  Fabian kann sie später durch Grafik ersetzen.

### Test
- Neuer Test **`flaeche <ort>`** für alle 5 Orte, alle bestanden:
  - alle Hindernisse in der Arena,
  - Mitte frei,
  - Radwege, Sprengerkreise, Kisten und Item-Punkte frei,
  - **Flood-Fill** mit Spielerradius (28) im 40-px-Raster ab der Mitte: 0 unerreichbare Felder, 0 Sackgassen-Felder,
  - mindestens 75 % begehbar. Ergebnis: Gänge 83 %, Campus 93 %, Bibliothek 91 %, Mensa 95 %, Hörsaal 94 %.
- Spawn-Stresstest, Items-Test und komplette Suite grün (28 Prüf-Läufe, 148 Prüfungen, 8 Dauerläufe ohne `ERROR`).
- **Test-Infrastruktur:**
  - `run_tests.sh` nutzt während der Tests einen neutralen Spielstand (keine Upgrades), damit die Ergebnisse nicht
    vom eigenen Fortschritt abhängen. Der echte Spielstand wird danach wiederhergestellt.
  - Das Testskript räumt die Szene vor dem Beenden ab. Seitdem treten die Leck- und Abbruch-Meldungen beim
    Beenden (Abschnitt 24 und 30) nicht mehr auf.

### Probleme & Lösungen
- Das Planungsskript fand 4 zu kleine Abstände auf dem Campus (Hecke 4 zu Fahrradständer und Laterne,
  Mülleimer zu Bank und Baum). → Positionen vor dem Einbauen verschoben.
- Der Flächen-Test fand, dass der alte Mülleimer 3 in den Gängen (Abschnitt 12) 8 px in die freie Mitte ragte. → Nach außen verschoben.
- Die alten Tests erwarteten 7 Tische in der Mensa. → Auf 11 angepasst.

### Offene Punkte
- Ob Gegner hinter den neuen Hindernissen hängen bleiben, prüft Abschnitt 35.
- **Fabian:** Grafiken für alle neuen Hindernisse (Platzhalterfarben siehe oben).

## 35. Gegner bleiben nicht hängen: Umweg über die Ecke

> **Hinweis (02.12.2026, Abschnitt 44):** Gegner kollidieren nicht mehr miteinander (eigene Kollisionsebene) und schieben sich nur weich auseinander. „Folge dem Vordermann“ (Punkt 5) tritt dadurch nicht mehr auf und ist entfernt. Feststecken zählt nur noch an Hindernissen und Wänden.

**Datum:** 30.11.2026
**Dateien:** `scripts/enemies/Enemy.cs`, `scripts/enemies/SpawnPlacement.cs`, `scripts/enemies/FreeRider.cs`,
`scripts/enemies/ExamBoss.cs`, `tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Problem
Ohne Wegfindung laufen Gegner in gerader Linie auf den Spieler zu. Treffen sie frontal auf eine flache
Seite, rutschen sie nicht entlang und bleiben stehen. Gemessen (Spieler hinter dem Hindernis, 6 Gegner von
der anderen Seite, 12 s): Pavillon 1 von 6, Hecke 0, Regalreihe 0, Salatbar 0, Baumgruppe 3, Säule 3.
Weil eine Woche erst endet, wenn alle Gegner erledigt sind, war das wichtig.

### Umsetzung (alle Gegner und Bosse)
1. **Feststecken erkennen:** Fortschritt wird über ein Zeitfenster von 0,3 s gemessen. Hat der Gegner in
   dem Fenster ein Hindernis berührt und ist er weniger als 30 % des möglichen Wegs vorangekommen, steckt er fest.
   Pro Bild zu messen reichte nicht: An Ecken rutscht die Physik ein Stück hin und her, das sah nach Fortschritt aus.
2. **Umweg planen** (`PlanDetour`), Abstand jeweils eigener Radius + 16 px:
   - Rechteck: die zwei Ecken der getroffenen Seite. Ist der Weg ab der ersten Ecke zum Spieler noch verdeckt,
     kommt die zweite Ecke derselben Seite dazu.
   - Kreis: ein Punkt seitlich und ein Punkt schräg Richtung Spieler.
   - Gewählt wird die Seite mit dem kürzeren Weg. Punkte, an denen der Gegner nicht frei stehen kann, werden stark bestraft.
3. **Umweg laufen**, bis der nächste Punkt erreicht ist oder der Weg zum Spieler **in voller Körperbreite** frei ist
   (`SpawnPlacement.IsPathClear`, alle 0,1 s, frühestens nach 0,25 s). Spätestens nach (Weglänge ÷ Tempo) × 1,5 + 0,5 s,
   mindestens 1,5 s: Langsame Gegner wie der Hausaufgaben-Stapel brauchen für denselben Umweg länger.
4. **Gegen Zappeln:** Am selben Hindernis bleibt die gewählte Seite gemerkt (Umweg-Dauer + 1 s). Ein Umweg gilt mindestens 0,25 s.
5. **Folge dem Vordermann:** Wer an einem Gegner hängen bleibt, der gerade einen Umweg läuft, übernimmt dessen Umweg.
   Das löst die Fälle an der Wand, wo die hinteren Gegner nur den vorderen berühren.
- **Vorrang:** Seminarraum-Wegpunkt > Umweg > eigene Bewegung des Gegnertyps.
- **Ausnahmen:** fliehender Trittbrettfahrer (`FreeRider.UsesDetours`) und Sturmangriff (`ExamBoss.UsesDetours`).
- **Kosten:** Gerechnet wird nur, wenn ein Gegner feststeckt. Die Wegprüfung läuft nur während eines Umwegs, alle 0,1 s.
- Neu in `SpawnPlacement`: `OverlapsObstacle` und `IsPathClear`. Neu in `Enemy`: `HasDetour`, `DetourPoints`,
  `GetDetourPoints()` (für Tests und eine spätere Debug-Anzeige).

### Designentscheidungen
- **Keine echte Wegfindung (Navmesh):** Alle Hindernisse sind konvex und stehen mindestens 170 px auseinander
  (Abschnitt 34). Dafür reicht eine Ecke bzw. zwei. Navigation wäre mehr Aufwand, kostet bei 60 Gegnern mehr
  Rechenzeit (Intel-Iris) und hätte alle Arena-Szenen betroffen.
- **Weg mit Körperbreite statt dünnem Strahl:** Ein Strahl ist am Rand eines Hindernisses schon frei, obwohl der
  Körper noch anstößt. Das führte zu Zappeln (bis zu 23 Richtungswechsel).

### Test
- Neuer Test **`haengen <szenario> [isoliert|gedraenge]`**, 11 Szenarien. Neue Hindernisse: Pavillon, Baumgruppe,
  Hecke, Regalreihe, Säule, Salatbar. Alte Hindernisse: Mensa-Tisch, Mülleimer, Spinde, Sitzreihe und Wandregal
  (Gegner an der Wand entlang).
  - **isoliert** (Test-Gegner stoßen nicht aneinander): alle erreichen den Spieler (bis 130 px) innerhalb von 20 s,
    keiner steht länger als 1 s fest am Hindernis.
  - **gedraenge** (wie im Spiel): am Ende klebt kein Gegner am Hindernis, ohne vorbei zu sein.
  - beide: höchstens 2 abrupte Richtungsumkehrungen pro Gegner, solange er weiter als 250 px weg ist (kein Zappeln).
  - **Ergebnis: alle 11 Szenarien in beiden Varianten bestanden**, im Gedränge 6 von 6 bzw. 4 von 4.
- Die Tests messen ihre Zeit jetzt in **Simulationszeit** (gezählte Physikschritte). Unter Last (viele Godot-Läufe
  gleichzeitig) rechnet Godot nicht alle Physikschritte nach, mit Echtzeit kamen Gegner deshalb in derselben Testzeit
  unterschiedlich weit.
- Komplette Suite grün: 50 Prüf-Läufe, 203 Prüfungen, 8 Dauerläufe ohne `ERROR`, keine Abbrüche.

### Probleme & Lösungen
| Beobachtung | Ursache | Lösung |
|---|---|---|
| Zappeln an Hecke und Regalreihe | Sichtprüfung mit dünnem Strahl | Wegprüfung mit Körperbreite, zweite Ecke, Seitengedächtnis |
| Gegner an der Wand bewegen sich nicht | Hintere Gegner berühren nur den vorderen | „Folge dem Vordermann“ |
| Gegner an Hecken-Ecke ohne Umweg | Pro Bild gemessen sah Ecken-Rutschen nach Fortschritt aus | Messung über 0,3-s-Fenster |
| Stapel kehrt kurz vor der Ecke um | Feste Höchstdauer 2,5 s zu kurz für 60 px/s | Höchstdauer aus Weglänge und Tempo |
| „Alle 6 bis 130 px“ unerreichbar | Am Hindernis passen nur 3–4 Gegner um den Spieler | Test isoliert (streng) und im Gedränge (Endzustand) |
| Ergebnisse schwankten | Echtzeit statt Simulationszeit unter Last | Testzeit = Physikschritte |

### Offene Punkte
- Bei sehr dichten Gruppen von Hindernissen (Abstand < 170 px) kann der Umweg an seine Grenzen kommen.
  Die Regeln aus Abschnitt 34 verhindern solche Gruppen. Neue Hindernisse bitte mit `flaeche` und `haengen` testen.

## 36. Ruhezone im Takt

**Datum:** 30.11.2026
**Dateien:** `scripts/level/QuietZone.cs` (neu), `scripts/level/SlowZone.cs`, `scenes/level/arena_bibliothek.tscn`,
`tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Umsetzung und Verhalten
- Die Ruhezone der Bibliothek ist jetzt eine **`QuietZone`** (erbt von `SlowZone`) und wirkt nicht mehr dauerhaft:

| Phase | Dauer (Standard) | Anzeige | Wirkung |
|---|---|---|---|
| aus | zufällig 25–35 s | nur schwacher Umriss | Gegner normal schnell |
| Ankündigung „an“ | 2 s (die letzten 2 s von „aus“) | Zone blinkt | noch keine |
| an | zufällig 10–15 s | Fläche und Rand sichtbar | Gegner mit 50 % |
| Ankündigung „aus“ | 2 s (die letzten 2 s von „an“) | Zone blinkt | wirkt noch |

- Sie **startet im Aus**, damit sie zu Beginn einer Woche kein sicherer Platz ist.
- **Gegen Verstecken:** Steht der Spieler 6 s am Stück in der aktiven Zone, endet sie vorzeitig, mit der normalen
  2-s-Ankündigung. Verlässt er die Zone, beginnt die Zählung neu. Ein Abklingen der Wirkung gibt es bewusst nicht.
- Beim Ausschalten wird die Bremse von allen Gegnern in der Zone genommen, beim Einschalten bekommen alle die Bremse,
  die schon drin stehen. `SlowZone` hat dafür `EffectActive`, `SetEffectActive` und `PlayerInside`.
  Der Rasensprenger ist davon nicht betroffen, er wirkt weiterhin immer.
- Alle Werte per `[Export]`: `ActiveMin/Max`, `InactiveMin/Max`, `WarningTime`, `MaxPlayerStay`, dazu
  `SetActiveNow(bool)` zum direkten Schalten (Tests, Debug).

### Signale (Tim, Fabian)
- `QuietZoneChanged(bool active)`: Zone an bzw. aus.
- `QuietZoneWarning(bool turningOn)`: Ankündigung beginnt (true = gleich an, false = gleich aus).
- Für Sounds zusätzlich `Triggered("ruhezone_warnung")`, `Triggered("ruhezone_an")`, `Triggered("ruhezone_aus")`.

### Designentscheidungen
- **Kurz an, länger aus:** Die Zone ist eine Chance, kein Rückzugsort. Bei 10–15 s an und 25–35 s aus wirkt sie
  im Schnitt etwa ein Viertel der Zeit.
- **Vorzeitig aus statt Abklingen:** Für den Spieler klar erkennbar (Blinken, dann aus). Ein schleichendes Nachlassen
  der Wirkung wäre schwer zu sehen.
- **2 s Ankündigung:** genug Zeit, um hinein- oder hinauszulaufen (Spielertempo 300 px/s, Zone 800 × 600).

### Test
- Neuer Test **`ruhezone`** (Zeiten verkürzt: 2 s aus, 6 s an, 0,5 s Ankündigung, vorzeitig aus nach 1,5 s), alle bestanden:
  - Zone startet aus, Gegner darin 120 px/s.
  - Ankündigung bei 1,7 s, an bei 2,1 s, Gegner darin 60 px/s.
  - Nach 6 s angekündigt aus (7,7 s / 8,2 s), Gegner wieder 120 px/s.
  - Spieler versteckt sich ab 11,3 s: Ankündigung bei 12,9 s, aus bei 13,4 s statt nach 6 s.
- Die bisherigen Bibliothek-Tests schalten die Zone mit `SetActiveNow(true)` an und prüfen die Bremse wie vorher.
- Komplette Suite grün: 51 Prüf-Läufe, 211 Prüfungen, 0 Fehlschläge.

### Probleme & Lösungen
- In 2 von 59 Läufen meldete Godot beim Beenden, nach dem Ergebnis, „RID allocations … leaked at exit“ bzw.
  „resources still in use at exit“. Das sind C#-Objekte (Kollisionsformen), deren Speicherbereinigung beim Prozessende
  noch nicht gelaufen ist. Für das Spiel ist das harmlos, es kommt nur sporadisch im Headless-Testmodus vor.

### Offene Punkte
- **Fabian:** Grafik für die Zone im An- und Aus-Zustand und für das Blinken.
- **Tim:** Sounds für Ankündigung, an und aus.

## 37. Loot-Übersicht (Stand 30.11.2026)

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). Alle Quellen in der Tabelle wirken jetzt, siehe „Wirkung“ unten.

Alles, was der Spieler im Level bekommen kann, mit den Standardwerten aus dem Code. Alle Werte sind per `[Export]` einstellbar.

| Quelle | Wo | Was | Menge | Wie oft / Wahrscheinlichkeit | Besonderheit |
|---|---|---|---|---|---|
| **Kiste** (`LootChest`) | Gänge 1 (Seminarraum), Campus 2, Bibliothek 1, Mensa 1, Hörsaal 1 | XP **und** Leben | 50 XP + 15 Leben | einmal pro Woche (füllt sich bei `WeekChanged` neu) | öffnet bei Berührung |
| **Spinde** (`LockerRow`) | Gänge, 8 Reihen | XP **oder** Schild | 10 | jede Reihe alle 60–120 s (erste Öffnung früher), insgesamt etwa alle 10 s irgendwo; 60 % XP, 40 % Schild | Loot springt vor den Spind |
| **Item-Punkt** (`ItemSpawnPoint`) | Campus 4, Bibliothek 3, Mensa 3, Hörsaal 2 | XP / Schild / Leben | 10 | erstes nach 0–20 s, dann alle 40–70 s, nur wenn das letzte weg ist; 50 % XP, 30 % Schild, 20 % Leben | höchstens ein Loot pro Punkt |
| **Energy-Drink-Automat** | Gänge, Mensa | Schild | +25 | danach 45 s Cooldown (Ring) | wird bei vollem Schild nicht verbraucht („Schild voll“) |
| **Essensausgabe** (`FoodCounter`) | Mensa | Leben | +20 | einmal pro Woche | wird bei vollem Leben nicht verbraucht („Satt“) |
| **Trittbrettfahrer** (besiegt) | ab Woche 6 | XP zurück | was er geklaut hat (bis 25) | wenn er vor der Flucht besiegt wird | entkommt er, ist die XP weg |

- **Loot am Boden** (`Pickup`): schwebt leicht, wird bei Berührung eingesammelt, blinkt ab 17 s und verschwindet nach 20 s.
  XP = blauer Kristall, Schild = türkiser Kreis, Leben = rotes Kreuz.
- **Wirkung:** Alles läuft über `PlayerBridge` (Abschnitt 22). Seit 02.12.2026 sind Philipps `AddXp`, `Heal`,
  `RestoreShield` und `StealXp` drin, **alle Quellen wirken**: XP zählt zum Level, Leben und Schild werden aufgefüllt
  (höchstens bis zum Maximum). Der „+…“-Text erscheint, wenn der Effekt angewendet wurde.
- Abschnitt 38 ergänzt Loot-Spender auf allen Orten (Paketstation, Bücherwagen, Tablettwagen, Fundkisten).

## 38. Loot-Spender auf allen Orten

> **Aktualisierung (02.12.2026):** Philipps Schnittstellen sind drin (Abschnitt 41). Das Loot der Spender wirkt jetzt. Der offene Punkt an Philipp unten ist erledigt. Sounds: Tim hat `LootDispenser` angeschlossen, Sound-Dateien gibt es bisher für die Gänge.

**Datum:** 30.11.2026
**Dateien:** `scripts/level/LootDispenser.cs` (neu), `scripts/level/LockerRow.cs`, `scenes/level/loot_dispenser.tscn` (neu),
alle fünf `scenes/level/arena_*.tscn`, `tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Umsetzung
- Die Aufspring-Logik der Spinde steckt jetzt im gemeinsamen Baustein **`LootDispenser`** (erbt von `Obstacle`):
  ein Hindernis, das in zufälligen Abständen (`MinInterval`–`MaxInterval`) aufspringt.
  - Animation: Eine Klappe öffnet sich zur Vorderseite (`FrontDirection`), das Hindernis blitzt kurz auf.
  - Das Loot springt heraus und landet an der nächsten freien Stelle davor (`SpawnPlacement`).
  - Nach `OpenDuration` (2 s) schließt die Klappe.
  - Hat der Spender mehrere Kacheln quer zur Vorderseite (Spindreihe, Paketstation), öffnet sich ein zufälliges Fach.
  - Art nach Gewichten (`XpWeight`, `ShieldWeight`, `HealWeight`), Menge je 10, nur die vorhandenen Arten
    (XP, Schild, Leben). Die Wirkung läuft über `PlayerBridge`.
  - Sound-Ereignis über `Triggered(TriggerName)`.
- **`LockerRow`** ist jetzt ein `LootDispenser` mit den bisherigen Spind-Werten (60–120 s, 60 % XP / 40 % Schild,
  `spind_auf`). Das Verhalten der Spinde ist unverändert.
- Neue Spender, alle im Mittelring, Vorderseite zur Mitte, Positionen vorab gegen die Regeln aus Abschnitt 34 geprüft:

| Ort | Spender | Größe | Anzahl, Position | Gewichte XP / Schild / Leben | Abstand | Trigger |
|---|---|---|---|---|---|---|
| Gänge | Fundbüro-Kiste | 1 × 1 | 1 bei (1400, −250) | 40 / 40 / 20 | 60–100 s | `fundkiste_auf` |
| Outdoor-Campus | Paketstation (ein Fach springt auf) | 3 × 1 | 2 bei (−1000, 1100), (1000, −450) | 50 / 30 / 20 | 45–90 s | `paket_auf` |
| Bibliothek | Bücherwagen (ein Buch fällt heraus) | 2 × 1 | 2 bei (−300, −1000), (300, 900) | 70 / 30 / 0 | 45–90 s | `buch_faellt` |
| Mensa | Tablettwagen (ein Tablett rutscht heraus) | 2 × 1 | 2 bei (−1250, 450), (1250, −150) | 20 / 20 / 60 | 45–90 s | `tablett` |
| Hörsaal | Fundkiste | 1 × 1 | 2 bei (−1300, 0), (1300, 0), Mitte frei | 30 / 70 / 0 | 60–100 s | `fundkiste_auf` |

### Designentscheidungen
- **Ein Baustein für alle Spender:** Spinde und neue Spender teilen Animation, Loot-Logik und Tests.
  Neue Spender sind nur Werte in der Szene.
- **Loot passend zum Ort:** Wissen (Bücher) gibt vor allem XP, Essen (Tabletts) vor allem Leben,
  im Hörsaal vor den Bosskämpfen vor allem Schild.
- **Im Mittelring:** Spender stehen dort, wo man sich bewegt, nicht am Rand. Gleichzeitig sind sie Hindernisse
  wie alle anderen, also mit Abstand, Flood-Fill- und Umweg-tauglich (Abschnitte 34 und 35).

### Test
- Neuer Test **`spender <ort>`** für alle 5 Orte (Spender im Schnelltakt 1–1,5 s, Item-Punkte aus), alle bestanden:
  - richtige Anzahl,
  - jeder Spender springt mehrfach auf,
  - Trigger für Sound kommt,
  - Loot liegt frei (nie in Hindernis oder Wand),
  - Gewichte: Bücherwagen und Fundkisten geben nie Leben, Tablettwagen geben Leben.
- Gänge-Test: Spinde springen weiterhin auf und lassen Loot fallen.
- Flächen-Test mit den Spendern weiterhin grün (begehbar 83–94 %, keine abgeschlossenen Flächen).
- Komplette Suite grün: 56 Prüf-Läufe, 234 Prüfungen.

### Offene Punkte
- **Fabian:** Grafiken für Fundbüro-Kiste, Paketstation, Bücherwagen, Tablettwagen und Fundkiste (heute farbige
  Rechtecke mit Klappe).
- **Tim:** Sounds für `fundkiste_auf`, `paket_auf`, `buch_faellt`, `tablett`.
- **Philipp:** Ohne `AddXp`, `Heal` und `RestoreShield` hat das Loot weiterhin keine Wirkung (Abschnitt 37).

## 39. Nächster Boss am Ort des vorherigen, Boss-Marker

> **Hinweis (01.12.2026):** „Nächster Boss am Ort des vorherigen“ ist entfallen, weil es nur noch einen Boss in der Prüfungsphase gibt (Abschnitt 40). Der Marker vor dem Professor und vor den Zwischenprüfungen, die Prüfung auf eine freie Stelle und der Mindestabstand von 350 px zum Spieler bleiben.

**Datum:** 01.12.2026
**Dateien:** `scripts/enemies/SpawnMarker.cs` (neu), `scripts/enemies/WaveManager.cs`, `scripts/enemies/EnemySpawner.cs`,
`tests/headless/level_test.gd`, `tests/headless/run_tests.sh`

### Problem
In der Prüfungsphase (Klausur Mathe 1 → Klausur Programmieren → Der Professor) erschien der nächste Boss
an einem zufälligen Punkt 700 px um den Spieler, wie normale Gegner, nicht in der Mitte, wie vermutet.
Das wirkte zufällig und nicht wie ein Phasenwechsel.

### Umsetzung und Verhalten
- **Prüfungsphase:** Wird ein Klausur-Boss besiegt, merkt sich der WaveManager die Stelle. Der nächste Boss
  erscheint **genau dort**.
  - Ist die Stelle blockiert (Hindernis, Wand), kommt er an die nächste freie Stelle für seinen ganzen Körper.
  - Liegt sie näher als `BossMinPlayerDistance` (350 px) am Spieler, kommt er auf dem 350-px-Kreis um den
    Spieler an die freie Stelle, die dem Todesort am nächsten liegt (`EnemySpawner.FindBossPosition`).
  - Der erste Klausur-Boss hat keinen Vorgänger. Er bekommt eine normale Spawn-Stelle.
- **Marker** (`SpawnMarker`): Ab Beginn der Warnung (`ExamBossDelay`, 5 s) steht an genau dieser Stelle ein roter
  Kreis in Bossgröße mit Kreuz. Er pulsiert, eine Füllung wächst wie ein Countdown, und er verschwindet, wenn der
  Boss erscheint. Er macht keinen Schaden.
- **Zwischenprüfungen** bekommen ihren Marker in der Pause vor der Bosswoche (5 s, mit der `BossWarning`),
  an einer normalen Spawn-Stelle.
- Zum Spawn wird die markierte Stelle noch einmal geprüft. Steht der Spieler inzwischen zu nah oder ist sie blockiert,
  wird sie angepasst (Konsole: „Boss-Stelle angepasst“). Beim Ortswechsel werden Marker entfernt.
- **Neues Signal** `BossSpawnMarked(string bossName, Vector2 position, double seconds)`, für Fabian
  (z. B. Richtungspfeil am Bildschirmrand) und Tim.

### Designentscheidungen
- **Todesort statt Mitte:** Der Kampf geht dort weiter, wo der vorherige endete. Das fühlt sich wie eine
  neue Phase desselben Kampfes an, und der Spieler weiß durch den Marker, wohin er schauen muss.
- **350 px Mindestabstand:** Ein Boss soll nie direkt auf dem Spieler erscheinen. Der Spieler hat 5 s Zeit,
  sich vom Marker zu entfernen.
- **Ein Marker für alle Spawns:** `SpawnMarker` ist allgemein gehalten und wird für die geplante Spawn-Vorwarnung
  normaler Gegner wiederverwendet.

### Test
- Neuer Test **`bossort <fall>`**, alle bestanden (Prüfungsphase mit `ExamBossDelay` 1 s):
  - `mitte`: Boss bei (0, 0) besiegt: Marker und nächster Boss genau bei (0, 0).
  - `rand`: Boss bei (1500, 850) besiegt: Marker und nächster Boss genau dort.
  - `hindernis`: Boss an einer Säule besiegt (Stelle für einen Boss mit Radius 88 blockiert): Marker und nächster Boss
    an der nächsten freien Stelle, 88 px daneben.
  - `spieler`: Boss direkt neben dem Spieler besiegt: Marker und nächster Boss genau 350 px vom Spieler entfernt.
  - `zwischenpruefung`: Marker in der Pause vor Woche 5, solange wie die Warnung, Zwischenprüfung erscheint am Marker.
  - In allen Fällen: Marker-Stelle frei für den ganzen Körper, Signal `BossSpawnMarked` nennt die Stelle,
    der Boss erscheint auf den Pixel genau am Marker.
- Komplette Suite grün: 61 Prüf-Läufe, 261 Prüfungen.

### Offene Punkte
- **Fabian:** Grafik für den Marker, eventuell Richtungspfeil, wenn der Marker außerhalb des Bildes liegt (`BossSpawnMarked`).
- **Tim:** Sound beim Erscheinen des Markers (`BossSpawnMarked`).

## 40. Endboss mit drei Phasen

**Datum:** 01.12.2026
**Dateien:** `scripts/enemies/BossPhase.cs` (neu), `scripts/enemies/ExamBoss.cs`, `scripts/enemies/Boss.cs`,
`scripts/enemies/Enemy.cs`, `scripts/enemies/WaveManager.cs`, `scenes/enemies/professor.tscn`, `main.tscn`,
gelöscht: `scenes/enemies/exam_math.tscn`, `scenes/enemies/exam_programming.tscn`; `tests/headless/*`

### Umsetzung
- Die Prüfungsphase hat nur noch **einen Boss: „Der Professor“** mit **3000 HP** (`MaxHealth`) und **einer Lebensleiste**.
  Er stirbt zwischen den Phasen nicht. `SemesterFinished` kommt, wenn er in Phase 3 besiegt ist.
- **Phasen als Daten:** Neue Ressource **`BossPhase`** mit denselben Angriffswerten wie `ExamBoss` (Tempo, Abstand,
  Geschosse, Fächer, Ring, Boden, Sturmangriff, Helfer) plus Platzhalterfarbe. `ExamBoss` hat dafür `Phases`,
  `PhaseThresholds` (0,66 und 0,33), `PhaseTransitionTime` (1,75 s), `TransitionMinionScene` und `TransitionMinionCount` (3).
  Beim Phasenwechsel übernimmt er die Werte der Phase, die Angriffslogik ist dieselbe wie bisher.
- **Schaden endet an der Schwelle:** Ein Treffer, der über 66 % bzw. 33 % hinausginge, endet genau dort (1980 bzw. 990 HP).
  Keine Phase wird übersprungen. In Phase 3 gibt es keine Begrenzung mehr.
- Das alte Phase-2-System von `ExamBoss` ist durch dieses System ersetzt. Die Zwischenprüfungen in Woche 5 und 10
  sind unverändert. Neu in `Boss`: `SummonNow` und `ResetSummonTimer`. `Enemy.Health` ist für Unterklassen setzbar.

### Was in welcher Phase passiert
| | Phase 1 „Mathe-Klausur“ (3000–1980 HP) | Phase 2 „Programmier-Klausur“ (1980–990 HP) | Phase 3 „Der Professor“ (unter 990 HP) |
|---|---|---|---|
| Bewegung | hält 350 px Abstand, kreist, Tempo 60 | hält 300 px Abstand, Tempo 70 | hält 400 px Abstand, Tempo 75 |
| Geschosse | Fächer 3 alle 2,2 s, Ring 14 alle 3,5 s (je 8 Schaden, Tempo 230) | keine | Fächer 5 alle 1,0 s, Ring 16 alle 2,7 s (je 10 Schaden, Tempo 320) |
| Boden | – | Pop-Quiz-Bomben alle 3 s: 1 unter dem Spieler + 2 daneben, 2 s Warnung, Radius 110, 20 Schaden | Ausbrüche alle 2,1 s: 1 unter dem Spieler + 5 daneben + Linie aus 5, 1 s Warnung, Radius 80, 18 Schaden |
| Sturmangriff | – | alle 6 s (0,8 s Blinken, dann 0,6 s mit 520 px/s) | – |
| Helfer | – | 4 Deadlines alle 6 s | 3 Deadlines alle 6 s |
| Farbe (Platzhalter) | hellblau | dunkelblau | dunkelrot |

> **Hinweis (02.12.2026, Abschnitt 42):** Helfer, Nachschub und Wechsel sind geändert. Die Prüfungsphase spawnt
> keine normalen Gegner mehr. Phase 1 bekommt wenig Nachschub, Phase 2 hat 2 Deadlines alle 8 s (höchstens 4 kleine
> Gegner), Phase 3 hat keine kleinen Gegner: Sie lösen sich beim Wechsel auf. `TransitionMinionCount` ist durch
> `BossPhase.EntryMinionCount` ersetzt.

### Phasenwechsel
- **Pause 1,75 s:** Der Boss steht still, greift nicht an, macht keinen Kontaktschaden und **nimmt keinen Schaden**
  (in der Zeit auch kein `HealthChanged`).
- **Sichtbar:** Er wird kurz 1,2-mal größer, blinkt viermal weiß und wechselt zur Farbe der neuen Phase.
- **Fair:** Zu Beginn der Pause verschwinden alle laufenden Geschosse und Bodenangriffe (Group `"enemy_attacks"`).
- **Am Ende der Pause:** 3 Deadlines, danach beginnen die Angriffe der neuen Phase nach einem vollen Intervall.

### Signale
- `PhaseChanged(int phase)`: 1 beim Erscheinen, 2 und 3 zu Beginn des jeweiligen Wechsels (Tim: Sound, Fabian: Anzeige).
- `PhaseTransition(bool active)`: Wechselpause beginnt bzw. endet.
- `HealthChanged(health, maxHealth)` wie bisher (Lebensleiste, Phasenmarken bei 66 % und 33 %).

### Aufräumen
- `exam_math.tscn` und `exam_programming.tscn` wurden nur noch in `main.tscn` (`ExamBosses`) und in der Doku erwähnt.
  `ExamBosses` enthält jetzt nur den Professor, beide Szenen sind gelöscht.
- „Nächster Boss am Ort des vorherigen“ (Abschnitt 39) ist entfallen. **Geblieben sind** der Marker vor dem
  Professor und vor den Zwischenprüfungen, die Prüfung auf eine freie Stelle und 350 px Mindestabstand zum Spieler.
- Der Radius für den Marker wird jetzt direkt aus der Szenen-Beschreibung gelesen. Vorher wurde der Boss dafür
  kurz zur Probe erzeugt, das hinterließ beim Beenden der Tests Speicher-Meldungen („Leaked unsafe reference“).

### Designentscheidungen
- **3000 HP:** etwa 1000 pro Phase. Jede Phase dauert damit ungefähr so lange wie früher eine Klausur.
  4000 (die drei Bosse zusammen) wäre ohne die Pausen zwischen den Bossen zu lang. 1500 (Philipps Richtwert für
  einen Endboss mit einer Phase) wäre pro Phase zu kurz.
- **Sturmangriff in Phase 2:** Die frühere Klausur Programmieren hatte keinen. Er kommt aus der Zwischenprüfung
  Programmieren und macht Phase 2 deutlich anders als Phase 1.
- **Phasen als Ressourcen:** Balancing jeder Phase im Inspektor, ohne Code. Neue Phasen oder Bosse mit Phasen sind
  nur Daten (z. B. später für die Zwischenprüfungen).

### Test
- Neuer Test **`endboss`**, alle bestanden:
  - nur ein Boss mit 3000 HP, startet in Phase 1,
  - 1500 Schaden endet bei 1980 HP (66 %), Wechsel zu Phase 2,
  - Geschosse und Bodenangriffe sind weg (vorher 22),
  - in der Pause kein Schaden und kein `HealthChanged`, die Pause dauert 1,75 s, danach 3 Deadlines,
  - 2000 Schaden endet bei 990 HP (33 %), Phase 3,
  - gemessen je Phase: Phase 1 nur Geschosse (bis 22 gleichzeitig), Phase 2 Bomben und Sturmangriff ohne Geschosse,
    Phase 3 Geschosse (bis 58) und Bodenausbrüche (bis 11),
  - `SemesterFinished` erst nach dem Sieg in Phase 3, Signale in der Reihenfolge Phase 2, Pause, Phase 3, Pause, geschafft.
- **`bossort`** neu: Der Professor erscheint genau am Marker (frei, 700 px vom Spieler). Stellt sich der Spieler auf den Marker,
  erscheint der Professor daneben mit 350 px Abstand. Zwischenprüfung am Marker wie bisher.
- **`hoersaal`** prüft Bodenangriffe in Phase 2, Phase 1 hat nur Geschosse.
- Komplette Suite grün: 60 Prüf-Läufe, 261 Prüfungen, 0 `ERROR`.

### Braucht Abstimmung mit dem Team
- **Philipp:** Statt drei Klausur-Bossen gibt es nur noch einen. `ExperienceSystem` gibt den Boss-Bonus (100 XP) einmal
  statt dreimal, `RunManager` zählt pro komplettem Run 3 statt 5 besiegte Bosse (−50 Credits bei 25 pro Boss).
  Sein Code bleibt unverändert, das Balancing sollte er anpassen.
- **Fabian:** Lebensleiste mit Phasenmarken bei 66 % und 33 % (`PhaseChanged`, `HealthChanged`), eventuell ein Hinweis
  in der Wechselpause (`PhaseTransition`). Grafiken für die drei Phasen (heute nur Farbwechsel).
- **Tim:** Sound für `PhaseChanged` bzw. `PhaseTransition`.

## 41. Philipps Schnittstellen sind drin: Loot, Trittbrettfahrer und Müdigkeit wirken

**Datum:** 02.12.2026
**Dateien:** `tests/headless/level_test.gd` (Mensa-Test), `tests/headless/run_tests.sh`, diese Doku.
Von Philipp: `scripts/Player/ExperienceSystem.cs`, `PlayerStats.cs`, `PlayerController.cs` (Story 010).

### Was sich geändert hat
- Philipp hat die fünf Methoden eingebaut, um die in den Abschnitten 14, 15 und 22 gebeten wurde. Namen,
  Parameter und Knoten passen genau zu `PlayerBridge`:

| Klasse | Methode | Wirkt jetzt bei |
|---|---|---|
| `ExperienceSystem` | `int StealXp(int amount)` | Trittbrettfahrer klaut XP (nur vom Fortschritt im aktuellen Level) |
| `ExperienceSystem` | `void AddXp(int amount)` | Trittbrettfahrer gibt XP zurück, Kisten, XP-Loot (mit Level-Ups) |
| `PlayerStats` | `void Heal(int amount)` | Kisten, Lebens-Loot, Essensausgabe |
| `PlayerStats` | `void RestoreShield(int amount)` | Energy-Drink-Automat, Schild-Loot |
| `PlayerController` | `void ApplySlow(float factor, double duration)` | Müdigkeit (stärkster Faktor gilt, Dauer wird erneuert) |

- In allen Testläufen kommt die Warnung „Schnittstelle fehlt“ **nicht mehr** (vorher 15–20 pro Suite).
- Die betroffenen Abschnitte 14, 15, 22, 23, 28, 33, 37 und 38 haben einen Hinweis. Die Loot-Übersicht (37) ist aktualisiert.
- Philipp hat seine Notiz `docs/mensa-test-fuer-mert.md` dazu abgelegt (seine Datei, bleibt bestehen).

### Anpassungen in meinem Bereich
- **Mensa-Test:** Der Test verletzte den Spieler einmal (15 Leben), die Essensausgabe heilt 20. Seit `Heal` wirkt, ist der
  Spieler danach wieder voll und bekommt in der neuen Woche richtigerweise „Satt“. Nach Philipps Vorschlag wird der Spieler
  vor der simulierten neuen Woche erneut verletzt (`TakeDamage(40)`). Das Spiel selbst war korrekt.
- **`run_tests.sh` läuft jetzt unter macOS, Linux und Windows (Git Bash):**
  - Spielstand-Pfad je nach System: macOS `~/Library/Application Support/Godot/app_userdata/…`,
    Linux `~/.local/share/godot/app_userdata/…` (bzw. `$XDG_DATA_HOME`), Windows `%APPDATA%/Godot/app_userdata/…`.
  - Godot-Pfad: macOS wie bisher, sonst `godot` aus dem `PATH`. Beides per Variable einstellbar:
    `GODOT=/pfad/zu/godot SAVE=/pfad/zu/meta_progress.json bash tests/headless/run_tests.sh`.
  - Das Skript zeigt zu Beginn an, welchen Godot und welchen Spielstand es nutzt, und bricht mit einem Hinweis ab,
    wenn Godot nicht gefunden wird.

### Folgen und offene Punkte
- **Balancing:** Weil Loot jetzt wirkt, wird das Spiel leichter. Philipp stimmt das in Story 011 ab und meldet sich
  wegen der Schwierigkeitskurve (`data/Enemies/semester_balance.tres`). Optional möchte er XP je Gegnertyp, dafür
  bräuchte jeder Gegner einen XP-Wert, den das `ExperienceSystem` ausliest.
- **Story 013 (Rutschen am Spielanfang):** Philipp untersucht, ob Gegner oder Hindernisse den Spieler beim Start anschieben.
- **Tim:** Der `SoundManager` lädt `res://assets/sounds/waffen/…`, der Ordner heißt `Waffen`. Im exportierten Spiel
  (Groß-/Kleinschreibung zählt) fehlen dann die Waffen-Sounds. Seit seinem Update meldet Godot außerdem beim Beenden jedes
  Testlaufs einmal „resources still in use at exit“, für das Spiel harmlos.

### Test
- Komplette Suite grün, siehe Commit-Nachricht.

## 42. Prüfungsphase ohne Gegnerflut

**Datum:** 02.12.2026
**Dateien:** `scripts/enemies/BossPhase.cs`, `scripts/enemies/ExamBoss.cs`, `scripts/enemies/Boss.cs`,
`scripts/enemies/Enemy.cs`, `scripts/enemies/FreeRider.cs`, `scripts/enemies/WaveManager.cs`,
`scenes/enemies/professor.tscn`, `tests/headless/level_test.gd`

> **Hinweis (02.12.2026, Abschnitt 43):** Nach dem Testen war der Endboss so zu leicht. Nachschub gibt es jetzt als
> **Kontingent pro Phase** aus dem vollen Gegnermix (25 / 20 / 10 Gegner, höchstens 6 / 5 / 3 gleichzeitig). Die Felder
> `ReinforcementScene` und das „wenig Nachschub“-Verhalten unten sind ersetzt. Gleich geblieben sind: kein Dauer-Spawn
> in der Prüfungsphase, Auflösen beim Wechsel in Phase 3, `MinionMaxAlive` für alle kleinen Gegner, `EntryMinionCount`.

### Problem
Beim Testen spawnten in der Prüfungsphase endlos normale Gegner, zusätzlich zu den Helfern des Professors.
Ursache: `StartExamPhase` startete den Spawner ohne Ende (`StartQuota(-1)`) mit den Werten der Prüfungsphase
(alle 1,6 s 2 Gegner aus dem Mix von Woche 14, bis zu 50 gleichzeitig). Dazu kamen die Helfer des Bosses
(Phase 2: 4 alle 6 s, Phase 3: 3 alle 6 s, bei jedem Wechsel noch einmal 3).

### Umsetzung
- **Kein Dauer-Spawn mehr:** In der Prüfungsphase hat der Spawner das Kontingent 0. Der Leben-Faktor der
  Prüfungsphase (×1,78) gilt weiter für alles, was noch kommt.
- **Nachschub kommt vom Boss, Werte pro Phase in `BossPhase`** (neu, Gruppe „Nachschub“):
  - `ReinforcementScene`: welcher Gegner (leer = Standard-Gegner `enemy.tscn`, der schwächste),
  - `ReinforcementInterval` (0 = keiner), `ReinforcementCount`, `ReinforcementMaxAlive`: Nachschub nur, solange weniger
    als `ReinforcementMaxAlive` kleine Gegner leben, und nur bis zu dieser Grenze. Er erscheint über den Spawner
    (`SpawnScene`), also außerhalb des Bildes an einer freien Stelle.
  - `MinionMaxAlive`: Mit Phasen gilt diese Grenze für **alle kleinen Gegner zusammen** (Helfer und übrige Gegner).
    So kommen in Phase 2 nicht 4 Deadlines zu 3 übrig gebliebenen Gegnern aus Phase 1 dazu.
  - `EntryMinionCount`: Helfer am Ende der Wechselpause in diese Phase (ersetzt das feste `TransitionMinionCount`).
  - `DissolveSmallEnemiesOnEnter`: Beim Wechsel in diese Phase lösen sich alle kleinen Gegner auf.
  - „Kleine Gegner“ = alles in der Group `"enemies"` außer `"bosses"`.
- **Auflösen:** Neu in `Enemy`: `Dissolve()` (und `IsDissolving`). Der Gegner verlässt sofort die Group `"enemies"`,
  hat keine Kollision und keinen Kontaktschaden mehr, nimmt keinen Schaden, verblasst und schrumpft 0,4 s lang und
  verschwindet dann. **Kein `Died`**: keine Kill-XP, kein Tod-Sound, nicht als besiegt gezählt (wie der entkommene
  Trittbrettfahrer). Ein Trittbrettfahrer mit Beute gibt beim Auflösen die geklaute XP zurück.
- **Neues Signal** `ExamBoss.SmallEnemiesDissolved(int count)` beim Wechsel in Phase 3 (optional für einen Sound).

### Werte des Professors
| | Phase 1 „Mathe“ | Phase 2 „Programmieren“ | Phase 3 „Professor“ |
|---|---|---|---|
| Nachschub (Standard-Gegner) | alle 8 s bis zu 2, nur solange höchstens 3 kleine Gegner leben | keiner | keiner |
| Helfer des Bosses | – | 2 Deadlines alle 8 s (vorher 4 alle 6 s) | keine (vorher 3 alle 6 s) |
| Helfer am Ende der Wechselpause | – | 2 Deadlines (vorher 3) | keine (vorher 3) |
| Beim Eintritt | – | – | alle kleinen Gegner lösen sich auf |
| höchstens kleine Gegner gleichzeitig | 3 | 4 | 0 |

- **Phase 2:** Pop-Quiz-Bomben und Sturmangriff fordern schon genug, deshalb dort kein Nachschub und nur halb so viele Helfer.
- **Phase 3:** Spieler und Professor allein. Die Wechselpause (1,75 s, keine Angriffe) ist die Atempause.
- **Unverändert:** Zwischenprüfungen (Woche 5 und 10), normale Wochen, Schwellen, Wechselpause, Marker und alle
  Angriffe des Professors. Bosse ohne Phasen (Zwischenprüfungen) nutzen weiter `MaxMinionsAlive` wie bisher.

### Test
- **`endboss`** erweitert, alle bestanden:
  - Spawner in der Prüfungsphase mit Kontingent 0,
  - Phase 1: Nachschub kommt (nur Standard-Gegner), höchstens 3 kleine Gegner gleichzeitig,
  - am Ende der Pause zu Phase 2 genau 2 Deadlines, in Phase 2 höchstens 4 kleine Gegner, Deadlines kommen,
    kein Nachschub an Standard-Gegnern,
  - Wechsel in Phase 3: alle kleinen Gegner (auch ein Trittbrettfahrer) aufgelöst, noch in der Pause, ohne `Died`,
  - Phase 3: keine kleinen Gegner, kein Nachschub, keine Helfer,
  - alle bisherigen Prüfungen (Schwellen, Pause, Angriffe je Phase, `SemesterFinished`).
- **Dauerlauf Prüfungsphase (`soak 15 60`)** prüft jetzt: höchstens 5 Gegner gleichzeitig, Boss mitgezählt.
  Gemessen: **höchstens 3** (vorher bis zu 50).
- Komplette Suite grün, siehe Commit-Nachricht.

### Braucht Abstimmung mit dem Team
- **Philipp:** In der Prüfungsphase gibt es deutlich weniger Kill-XP (vorher bis zu 50 Gegner gleichzeitig, jetzt
  wenige). Das betrifft seine Level-Kurve (Story 011).
- **Tim (optional):** Sound beim Auflösen über `ExamBoss.SmallEnemiesDissolved(count)`.

## 43. Endboss mit Kontingent pro Phase, Zwischenprüfungen begrenzt

> **Hinweis (03.12.2026, Abschnitt 45):** Phase 3 hat kein Kontingent mehr (vorher 10 Gegner, max. 3). Sie ist jetzt ein
> 1-gegen-1, das Leben wird beim Eintritt auf 1500 aufgefüllt (`BossPhase.EnterHealth`). Die Anzeige meldet in Phase 3 0/0.
> Außerdem: Die Müdigkeit im Nachschub schießt jetzt verlangsamende Geschosse.

**Datum:** 02.12.2026
**Dateien:** `scripts/enemies/BossPhase.cs`, `scripts/enemies/ExamBoss.cs`, `scripts/enemies/Boss.cs`,
`scripts/enemies/WaveManager.cs`, `scenes/enemies/professor.tscn`, `scenes/enemies/midterm_exam.tscn`,
`scenes/enemies/midterm_programming.tscn`, `data/Enemies/semester_balance.tres`, `tests/headless/*`

### Anlass
Nach Abschnitt 42 war der Endboss beim Testen zu leicht. In den Zwischenprüfungen kamen dagegen zu viele Gegner:
Die Helfer hatten keine Gesamtgrenze, nur eine Grenze für gleichzeitig lebende.

| Vorher | Woche 5 (Mathe) | Woche 10 (Programmieren) |
|---|---|---|
| Wochenkontingent | 28, max. 38 gleichzeitig | 50, max. 50 gleichzeitig |
| Helfer | 3 Deadlines alle 4 s, max. 12, ohne Gesamtgrenze | 2 Hausaufgabenstapel alle 7 s, max. 12, ohne Gesamtgrenze |
| gesamt bei 60–90 s Kampf | etwa 75–95 + Boss | etwa 67–76 + Boss |

### Endboss: Kontingent pro Phase
- **Neue Felder in `BossPhase`** (Gruppe „Nachschub“), ersetzen `ReinforcementScene`:
  - `ReinforcementQuota`: Gegner insgesamt in dieser Phase, danach kommt nichts mehr (0 = kein Nachschub),
  - `ReinforcementMaxAlive`: höchstens so viele kleine Gegner gleichzeitig (alle außer Bossen, Helfer mitgezählt),
  - `ReinforcementInterval`, `ReinforcementCount`, `ReinforcementFirstDelay` (-1 = ein Intervall),
  - `ReinforcementMix`: Liste von `EnemySpawnEntry`, Typ zufällig nach `Weight` (`FromWeek`/`UntilWeek` spielen hier
    keine Rolle). Leer = Standard-Gegner.
  - `MinionTotal`: Helfer des Bosses insgesamt in dieser Phase, inklusive der Helfer am Ende der Wechselpause (0 = unbegrenzt).
- Ein nicht verbrauchtes Kontingent verfällt beim Phasenwechsel. Der Leben-Faktor der Prüfungsphase (×1,78) gilt weiter.
- Ist die Obergrenze erreicht, versucht der Boss es alle 0,5 s erneut. Es geht nichts verloren, es kommt nur später.
- Das Auflösen beim Wechsel in Phase 3 bleibt (Abschnitt 42).

| | Phase 1 „Mathe“ | Phase 2 „Programmieren“ | Phase 3 „Professor“ |
|---|---|---|---|
| Kontingent | 25 | 20 | 10 |
| höchstens gleichzeitig | 6 | 5 (Deadlines des Bosses zählen mit) | 3 |
| Takt | 2 alle 2,5 s | 2 alle 3 s | 1 alle 3 s, erster nach 4 s |
| Mix (Gewicht) | Standard 2, Deadline 2, Hausaufgaben 2, Müdigkeit 1, Trittbrettfahrer 1 (wie Woche 14) | wie Phase 1 ohne Trittbrettfahrer | Deadline 2, Standard 1 |
| Helfer des Bosses | – | 2 Deadlines alle 8 s, insgesamt 8 (inkl. 2 am Ende der Pause), zählen nicht zum Kontingent | keine |

- **Begründung:** Phase 1 ist ohne Bodenangriffe und Sturm am ruhigsten und bekommt die meisten Gegner. In Phase 2 ist
  der Trittbrettfahrer zusammen mit Bomben und Sturmangriff zu unübersichtlich. In Phase 3 kommen nur schnelle, schwache Typen.

### Professor etwas stärker (Phase 2 und 3)
| | vorher | jetzt |
|---|---|---|
| Phase 2 Sturmangriff | alle 6 s | alle 5 s |
| Phase 3 Geschoss-Schaden | 10 | 12 |
| Phase 3 Ring | alle 2,7 s | alle 2,4 s |
| Phase 3 Bodenausbrüche | 18 Schaden | 22 Schaden |
| Phase 3 Tempo | 75 | 80 |

Leben (3000), Schwellen, Kontaktschaden und Phase 1 bleiben gleich. In Phase 1 sorgt der Gegnermix für Druck.

### Anzeige „noch X Gegner“ (für Fabian)
- Neues Signal `ExamBoss.PhaseEnemiesRemainingChanged(remaining, total)`. „Übrig“ heißt: noch nicht erschienen plus
  noch am Leben (besiegt, entkommen oder aufgelöst zählt als erledigt). Dazu die Eigenschaften `PhaseEnemiesRemaining`,
  `PhaseEnemiesTotal` und `PhaseEnemiesSpawned`.
- Der WaveManager gibt es in der Prüfungsphase als das vorhandene **`EnemiesRemainingChanged(remaining, total)`** weiter.
  Die Wochenanzeige funktioniert damit ohne Änderung auch beim Endboss: Sie zeigt beim Erscheinen 25/25, nach dem
  Wechsel in Phase 2 20/20, in Phase 3 10/10. Die Helfer des Bosses zählen dort nicht mit.

### Zwischenprüfungen begrenzt
| | Woche 5 (Mathe) | Woche 10 (Programmieren) |
|---|---|---|
| Wochenkontingent | 28 → 18 | 50 → 30 |
| höchstens gleichzeitig (Spawner) | 38 → 16 | 50 → 20 |
| Helfer-Takt | 3 alle 4 s → 3 alle 5 s | 2 alle 7 s → 2 alle 8 s |
| Helfer gleichzeitig (`MaxMinionsAlive`) | 12 → 6 | 12 → 4 |
| Helfer insgesamt (`MinionTotal`, neu in `Boss`) | 15 | 8 |
| Gegner insgesamt | höchstens 33 + Boss | höchstens 38 + Boss |

- Kontingent und Obergrenze stehen in `semester_balance.tres` (Wochen 5 und 10), die Helfer-Werte in den Boss-Szenen.
- Die Woche endet weiter erst, wenn alle Wochengegner erledigt sind und der Boss besiegt ist.
  Helfer zählen wie bisher nicht zur Woche.
- Die Kurve hat in den Bosswochen bewusst eine Delle, weil der Boss dort der Hauptgegner ist. Der Test `kurve`
  nimmt die Wochen 5 und 10 beim Anstieg aus und prüft, dass sie unter der Woche davor liegen.

### Test
- **`endboss`** umgebaut. Der Test besiegt die kleinen Gegner alle 6 s, bis das Kontingent verbraucht ist. Je Phase geprüft:
  - Kontingent genau eingehalten (25 / 20 / 10),
  - Obergrenze nie überschritten (gemessen 6 / 5 / 2),
  - Helfer insgesamt 0 / 8 / 0,
  - nach Verbrauch 5 s lang nichts Neues,
  - Mix: Phase 1 alle 5 Typen gesehen, Phase 2 ohne Trittbrettfahrer, Phase 3 nur Deadline und Standard,
  - `EnemiesRemainingChanged` startet bei 25/25 bzw. 20/20 und zählt bis 0,
  - dazu alle bisherigen Prüfungen (Schwellen, Pause, Auflösen ohne `Died`, Angriffe je Phase, `SemesterFinished`).
- **Neu `zwischenpruefung 5` und `zwischenpruefung 10`:** Der Boss lebt 120 s, kleine Gegner werden alle 3 s besiegt.
  Gemessen: 18 Wochengegner und 15 Helfer (Woche 5) bzw. 30 und 8 (Woche 10), also genau am Deckel. Die Woche endet
  nicht, solange der Boss lebt, und direkt nach seinem Sieg.
- **Dauerläufe (60 s, ohne Besiegen durch den Test):** höchstens gleichzeitig Woche 5: 10–18 (Grenze 22), Woche 10:
  20–21 (Grenze 24), Woche 15: 7 (Grenze 7: 6 kleine Gegner + Boss), über mehrere Läufe gemessen. Die Grenzen prüft der Test jetzt.
- **Angepasste alte Tests:** `spawn` (Stresstest für Boss-Helfer neben Hindernissen) schaltet den neuen Gesamtdeckel
  aus (`MinionTotal = 0`), sonst kämen statt 60 nur 8 Helfer. `wochenende boss` nutzt den Faktor 0,17 statt 0,1, damit
  es bei 18 Gegnern in Woche 5 weiter 3 Wochengegner sind.
- Komplette Suite grün, siehe Commit-Nachricht.

### Braucht Abstimmung mit dem Team
- **Philipp:** Die Kill-XP ändert sich. In Woche 5 und 10 gibt es deutlich weniger Gegner (33 bzw. 38 statt 70–95),
  beim Endboss dagegen 55 Gegner plus 8 Helfer statt weniger. Das betrifft Story 011.
- **Fabian:** Die Anzeige „noch X Gegner“ funktioniert in der Prüfungsphase über `EnemiesRemainingChanged` (pro Phase).
  Optional kann er `ExamBoss.PhaseEnemiesRemainingChanged` direkt nutzen.

## 44. Gegner laufen durcheinander, Sturmangriff des Hausaufgabenstapels, Geschosse der Zwischenprüfungen

**Datum:** 02.12.2026
**Dateien:** `scripts/enemies/Enemy.cs`, `scripts/enemies/EnemySeparation.cs` (neu), `scripts/enemies/DashAttack.cs` (neu),
`scripts/enemies/HomeworkStack.cs` (neu), `scripts/enemies/ExamBoss.cs`, `scripts/level/SlowZone.cs`,
`scripts/level/BikeLane.cs`, `scripts/level/AutoDoor.cs`, `scenes/enemies/homework_stack.tscn`,
`scenes/enemies/midterm_exam.tscn`, `scenes/enemies/midterm_programming.tscn`, `tests/headless/*`

### 1. Gegner blockieren sich nicht mehr
- **Vorher:** Keine Szene setzte Kollisionsebenen. Spieler, Gegner, Hindernisse, Wände und Türen lagen alle auf Ebene 1
  und kollidierten alle miteinander. Gegner blieben aneinander hängen, Bosse steckten im Pulk fest.
- **Kollisionsebenen** (Konstanten in `Enemy`): `WorldLayer` = Ebene 1 (Spieler, Hindernisse, Wände, Türen),
  `EnemyLayer` = Ebene 3 (Wert 4). Gegner und Bosse liegen auf Ebene 3 und sehen nur Ebene 1. Sie laufen also
  durcheinander hindurch, stoßen aber weiter gegen Spieler, Hindernisse und Wände. Kontaktschaden, Umwege und
  Nebenräume funktionieren wie bisher.
- **Spieler:** Seine Maske braucht die Gegner-Ebene, sonst liefe er durch Gegner hindurch. Seit 03.12.2026 steht
  `collision_mask = 5` fest in `PlayerController.tscn` (Philipp). Die frühere Laufzeit-Lösung
  `Enemy.EnsurePlayerSeesEnemies` ist entfernt.
- **Meine Flächen, die Gegner erkennen,** haben jetzt die Maske `WorldLayer | EnemyLayer`: Ruhezone/Rasensprenger
  (`SlowZone`), Fahrrad auf dem Radweg und Türbereich der automatischen Tür. Pickups, Kisten, Automaten und
  Essensausgabe reagieren nur auf den Spieler und bleiben unverändert.
- **Weiches Auseinanderschieben** (`EnemySeparation`):
  - Einmal pro Physikschritt sortiert ein Raster (Zellen 160 px) alle Gegner ein. Jeder prüft nur seine Zelle und die 8 Nachbarn.
  - Überlappen sich zwei Körper, bekommt jeder einen Schub weg vom anderen, je stärker, je mehr sie sich überlappen
    (`SeparationStrength` 200 px/s bei voller Überlappung), höchstens `SeparationMaxFactor` (50 %) des eigenen Tempos.
  - Der Schub wird nur zur Geschwindigkeit addiert, er blockiert also nie. Stehende Gegner (Tempo 0) werden nicht geschoben.
  - Bosse schieben kleine Gegner doppelt so stark weg, werden selbst aber nicht geschoben.
  - Kein Schub im Sturmangriff, beim Auflösen und auf dem Weg zu einer Tür.
  - **Werte ausprobiert:** Stärker (300 bzw. 400 px/s, bis 90 %) verteilt einen Pulk am Spieler kaum besser (mittlerer
    Abstand 27–29 statt 27 px), bei 300 px/s hielten stehende Gegner laufende aber 4,8 s lang wie eine weiche Wand fest.
- **Folgen:** „Folge dem Vordermann“ (Abschnitt 35) tritt nicht mehr auf und ist entfernt. Feststecken zählt nur noch an
  Hindernissen und Wänden. Die Spawn-Platzierung prüfte schon bisher nur Hindernisse, Wände und Sperrzonen. Bosse bleiben
  nicht mehr im Pulk stecken, der Sturmangriff geht durch die Menge. `Dissolve` setzt Ebene und Maske weiter auf 0.
- **Philipps Waffen sind nicht betroffen:** `Weapon.cs` sucht Ziele über die Group `"enemies"` und den Abstand und ruft
  `TakeDamage` direkt auf, ohne Kollisionen.

### 2. Sturmangriff des Hausaufgabenstapels (der lila Gegner)
- **Wiederverwendet:** Die Sturm-Logik ist aus `ExamBoss` in die Klasse **`DashAttack`** gewandert (Aufladen mit Stehen und
  Blinken, dann Sprint, Richtung erst am Ende des Aufladens). `ExamBoss` (Zwischenprüfung Programmieren, Professor
  Phase 2) und der neue **`HomeworkStack.cs`** nutzen sie beide.
- **Neu für alle:** Der Sprint endet sofort, wenn der Gegner gegen etwas stößt (Hindernis, Wand, Spieler). Vorher rutschten
  die Bosse daran entlang. Danach beginnt die Umweg-Erkennung neu.
- **Neues Signal** `Enemy.DashStarted(enemy)` zu Beginn des Aufladens (Bosse und Stapel), z. B. für einen Sound.

| Wert (Export) | Start |
|---|---|
| `DashInterval` | 4,0 s, erster Sturm zufällig nach `DashFirstDelayMin`–`Max` = 1–4 s |
| `DashWindup` (stehen und blinken) | 0,7 s |
| `DashSpeed` | 380 px/s |
| `DashDuration` | 0,5 s (≈ 190 px) |
| `DashMinDistance` / `DashMaxDistance` | 120 / 420 px |
| `DashRetryTime` | 1,0 s (Bedingungen nicht erfüllt: nächster Versuch) |
| Tempo beim Gehen | 60 → 65 |

- **Kein Sturm durch Hindernisse:** Vor dem Aufladen und beim Festlegen der Richtung wird der ganze Sprintweg in Körperbreite
  geprüft (`SpawnPlacement.IsPathClear`, Endpunkt in der Arena und frei). Ist er blockiert, gibt es keinen Sturm.
  Kein Sturm während eines Umwegs oder auf dem Weg zur Tür. Bekommt er im Aufladen einen Wegpunkt, bricht er ab.
- Aus 420 px Abstand erreicht der Sprint den Spieler nicht ganz, er schließt die Lücke aber schlagartig. Trifft er, gibt es
  den normalen Kontaktschaden (10).

### 3. Geschosse der Zwischenprüfungen
- Die Zwischenprüfung Mathe nutzte noch `Boss.cs` und ist auf `ExamBoss.cs` umgestellt (ohne Phasen, Werte in der Szene).
- Helfer-Deckel und Wochenkontingente aus Abschnitt 43 bleiben.

| | Professor Phase 1 | Zwischenprüfung Mathe | Zwischenprüfung Programmieren |
|---|---|---|---|
| Gezielte Salve | 3 alle 2,2 s, Fächer 24° | 2 alle 3,5 s, Fächer 14° | 3 alle 3,0 s, Fächer 20° |
| Ring | 14 alle 3,5 s | keiner | keiner |
| Schaden / Tempo | 8 / 230 | 6 / 200 | 7 / 220 |
| Geschosse pro 10 s (Daten) | 53,6 | 5,7 | 10 |
| gemessen (120 s) | – | 5,7 | 7,8 (Sturmangriffe unterbrechen die Salven) |
| Reichweite | 1000 | 800 | 800 |

### Test
- **Neu `durchlaufen`:**
  - 6 Gegner laufen durch eine Mauer aus 8 stehenden Gegnern zum Spieler: alle in 5,7 s, längster Stillstand 0,03 s,
    die Mauer bewegt sich nicht.
  - Klumpen: 12 Gegner starten fast an derselben Stelle. Nach 6 s am Spieler im Mittel 27 px Abstand zum Nachbarn,
    mindestens 24 px (Körper 50 px, ohne Abstoßung wären es 0). Grenze im Test: Mittel ≥ 20, kleinster ≥ 15.
  - Der Spieler sieht die Gegner-Ebene und stößt gegen Gegner, Kontaktschaden kommt an.
- **Neu `dash`:**
  - Aufladen 0,70 s, er steht still und blinkt, Sprint mit 380 px/s, trifft den stehenden Spieler.
  - Danach läuft er normal weiter (65 px/s).
  - Die Richtung wird erst am Ende des Aufladens festgelegt (zielt auf die neue Stelle des Spielers).
  - Ausweichen nach dem Start des Sprints: verfehlt.
  - Hindernis zwischen Stapel und Spieler: kein Aufladen, solange es auf der Linie liegt, nie im Hindernis, findet um
    das Hindernis herum zum Spieler.
- **`zwischenpruefung 5/10`** zählen jetzt die Geschosse: 5,7 bzw. 7,8 pro 10 s statt 53,6 beim Professor in Phase 1
  (Grenze 25 %), größte Salve 2 bzw. 3, kein Ring.
- **`haengen`** (isoliert und Gedränge) und **`endboss`** (Sturmangriff des Professors in Phase 2 über `DashAttack`)
  laufen unverändert grün.
- Komplette Suite grün, siehe Commit-Nachricht.

### Braucht Abstimmung mit dem Team
- **Philipp:**
  - Erledigt (03.12.2026): `collision_mask = 5` steht in `PlayerController.tscn`,
    `Enemy.EnsurePlayerSeesEnemies` ist entfernt.
  - Seine Waffen sind nicht betroffen.
  - Die Zwischenprüfungen werden durch die Geschosse etwas schwerer, der Hausaufgabenstapel durch den Sturm (Story 011).
- **Fabian:** Grafik für das Aufladen des Hausaufgabenstapels. Heute blinkt er nur weiß.
- **Tim (optional):** Sound für `Enemy.DashStarted`.

## 45. Müdigkeit schießt, Endboss Phase 3 als 1-gegen-1

**Datum:** 03.12.2026
**Dateien:** `scripts/enemies/Tiredness.cs`, `scripts/enemies/EnemyProjectile.cs`, `scripts/enemies/ExamBoss.cs`,
`scripts/enemies/BossPhase.cs`, `scripts/enemies/Enemy.cs`, `scenes/enemies/professor.tscn`, `tests/headless/*`

### 1. Müdigkeit schießt ein verlangsamendes Geschoss
- **`EnemyProjectile`** kann jetzt verlangsamen: `SlowFactor` (1 = keine Verlangsamung) und `SlowDuration`. Bei einem
  Treffer ruft es `PlayerBridge.ApplySlow` auf. Bei `Damage = 0` gibt es kein `TakeDamage`.
- **Nur eine Stelle zum Erzeugen:** `EnemyProjectile.Fire(owner, scene, from, direction, speed, damage, color, radius, slowFactor, slowDuration)`.
  `ExamBoss` nutzt sie ab jetzt ebenfalls. Ein anderer Radius bekommt eine eigene Kollisionsform, die Szene bleibt unverändert.
- **Neue Signale:**
  - `Enemy.Shot(enemy)`: einmal pro Schuss bzw. Salve (Müdigkeit, Fächer und Ring der Bosse), für einen Sound.
  - `EnemyProjectile.HitPlayer(player)`: Treffer am Spieler.
- **`Tiredness`** (Exports in der Gruppe „Geschoss“). Sie läuft beim Schießen weiter, die Berührung verlangsamt wie bisher
  (50 % für 2 s, 2 Schaden).

| Wert | Start | |
|---|---|---|
| `ShotInterval` ± `ShotIntervalJitter` | 3,5 ± 0,5 s | erster Schuss nach `ShotFirstDelayMin`–`Max` = 1,5–3,5 s |
| `ShotMinDistance` / `ShotMaxDistance` | 150 / 600 px | im Nahkampf verlangsamt schon die Berührung |
| Sicht | nur bei freiem Weg | kein Schuss in ein Hindernis |
| Geschosse pro Schuss | 1 | gezielt auf den Spieler |
| `ShotSpeed` | 170 px/s | Bosse 200–320, aus 400 px dauert es 2,4 s |
| `ShotDamage` | 0 | die Verlangsamung ist die Strafe |
| `ShotSlowFactor` / `ShotSlowDuration` | 65 % für 1,5 s | etwas schwächer als die Berührung. Mehrere Verlangsamungen stapeln sich nicht (Philipp: der stärkste Faktor gilt, die Dauer wird erneuert). |
| `ShotRadius` / `ShotColor` | 12 / hellblau-violett (0,55/0,55/1,0) | Platzhalter, anders als die Boss-Geschosse |

- **Menge:** In Woche 14 sind rechnerisch etwa 7 von 58 Gegnern Müdigkeit, also bis zu etwa 2 Geschosse pro Sekunde,
  wenn alle in Reichweite sind. Stellschraube ist `ShotInterval`.

### 2. Endboss Phase 3 als 1-gegen-1
- **Kein Nachschub, keine Helfer:** Phase 3 hat kein Kontingent mehr. Das Auflösen beim Eintritt bleibt.
- **Leben auffüllen:** Neues Feld `BossPhase.EnterHealth` (0 = nicht auffüllen), beim Professor in Phase 3 = **1500**.
  - Zu Beginn der Wechselpause wird `MaxHealth` = 1500, sofort kommt `HealthChanged(990, 1500)`.
  - In `HealthRefillTime` = 1,2 s läuft das Leben auf voll hoch, etwa alle 0,05 s kommt `HealthChanged(hp, 1500)`. Gemessen: 19 Meldungen.
  - Dazu leuchtet der Boss golden auf (`HealthRefillGlow`, über `self_modulate`, zusätzlich zum Blinken und Größerwerden).
  - Am Ende kommt `HealthChanged(1500, 1500)` und das neue Signal **`ExamBoss.HealthRefilled(maxHealth)`**.
  - In der Pause nimmt der Boss weiterhin keinen Schaden. Endet die Pause vor dem Auffüllen, wird sofort aufgefüllt.
  - Die Schwellen (66 % und 33 %) rechnen fest mit dem Start-Leben (3000), nicht mit dem neuen Maximum.
- **Warum 1500 statt 1200:** Laut Philipps Balance-Dokument macht eine voll ausgebaute Waffe 24–32 Einzelziel-DPS, mit
  drei Waffen am Ende grob 60–90 DPS. 1200 HP wären in 13–20 s erledigt, so kurz wie vorher (990 HP mit Gegnern).
  1500 HP geben etwa 17–25 s reinen Zweikampf. Die Angriffe von Phase 3 bleiben gleich. Ist das Finale zu schwer, ist der
  erste Schritt `RingInterval` 2,4 → 2,7 s.
- **Anzeige „noch X Gegner“ in Phase 3:** `EnemiesRemainingChanged(0, 0)` bzw. `PhaseEnemiesRemainingChanged(0, 0)`.
  Feste Regel: **total = 0 heißt Gegner-Anzeige ausblenden** (statt „0 von 0“ anzuzeigen).

### Test
- **Neu `muedigkeit`** (Hindernisse entfernt, Müdigkeit steht still), alle bestanden:
  - genau 1 Geschoss pro Schuss, `Shot` kommt dazu,
  - Treffer ohne Schaden und mit Verlangsamung: Der Spieler läuft mit 195 statt 300 px/s, nach 1,5 s wieder mit 300,
  - Ausweichen nach dem Schuss: verfehlt,
  - kein Schuss bei 100 px (zu nah), bei 800 px (zu weit) und durch ein Hindernis, je 8 s beobachtet.
- **`endboss`** angepasst:
  - Leben auf 1500/1500 aufgefüllt, die erste Meldung ist 990/1500, die Leiste steigt und ist am Ende voll,
  - `HealthRefilled(1500)` kommt in der Wechselpause,
  - Phase 3 (12 s beobachtet): keine kleinen Gegner, kein Nachschub, keine Helfer, Anzeige 0/0,
  - bei 1 HP ist das Semester noch nicht geschafft, `SemesterFinished` kommt erst nach dem Sieg.
  - Die Geschosse der Müdigkeit im Nachschub zählen nicht als Boss-Geschosse (Prüfung „Phase 2 ohne Geschosse“).
- **`zwischenpruefung`** und **`hoersaal`** sind nach dem Umbau auf `EnemyProjectile.Fire` unverändert grün.
- Komplette Suite grün, siehe Commit-Nachricht.

### Braucht Abstimmung mit dem Team
- **Fabian:**
  - Die Lebensleiste muss das Maximum aus `HealthChanged` übernehmen (in Phase 3 neu 1500).
  - total = 0 heißt Gegner-Anzeige ausblenden.
  - Grafik für das Müdigkeits-Geschoss und das Aufleuchten beim Auffüllen.
- **Tim:** Sounds für `Enemy.Shot`, `EnemyProjectile.HitPlayer` (optional) und `ExamBoss.HealthRefilled`.
- **Philipp:** Das Finale dauert länger (Balancing). `ApplySlow` wird jetzt auch aus der Ferne ausgelöst, an seinem Code
  ändert sich nichts.

## 46. Endlos-Modus, Etappe 1 (Modus, Kurve, Runden, Boss-Skalierung)

**Datum:** 04.12.2026
**Dateien:** `scripts/enemies/RunMode.cs`, `EndlessBalance.cs`, `EndlessPlan.cs`, `WaveManager.cs`, `EnemySpawner.cs`,
`Enemy.cs`, `WeekBalance.cs`, `data/Enemies/endless_balance.tres`, `tests/headless/*`
**Ausführlich fürs Team:** `docs/endlos-modus.md`

- **Modus:** `RunMode.Current` (Semester oder Endless, Standard Semester), im WaveManager `IsEndless`. Für Tests
  `WaveManager.TestMode` (Auto/Semester/Endless). Im Semester gibt es kein `EndlessPlan`, der Ablauf ist unverändert.
- **Ablauf:** Runde 1 = Semester (Woche 1–14 + Professor). Danach Semesterferien (8 s, Schild voll, +25 % Leben, kleine
  Gegner lösen sich auf), dann Runden mit 10 Wochen + Professor. Wochen zählen weiter (Runde 2 = 15–24).
  Orte im Kreis, je 2 Wochen. Zwischenprüfungen in Woche 4 (Mathe) und 8 (Programmieren) der Runde.
- **Kurve ab Woche 15:** `EndlessBalance` (Startwert, Zuwachs pro Woche, Grenze), n = Woche − 14. Leben +6 % pro Woche
  ohne Grenze. Neu in `WeekBalance`: `DamageMultiplier` für den Kontaktschaden normaler Gegner (im Semester 1).
- **Notbremse:** ab Woche 15 `EndlessBalance.MaxWeekDuration` = 300 s (Semesterwochen weiter 240 s, 0 = aus gilt für beide).
- **Bosse:** `EndlessPlan.ScaleBoss` vor dem Einfügen (`EnemySpawner.Place`/`PlaceAt`). Leben × (1 + 0,6k), Intervalle
  × 0,9ᵏ (min. 0,65), Schaden × (1 + 0,15k) (max. 2), Tempo + 5 % pro Runde (max. +20 %), Kontingent × (1 + 0,25k),
  Helfer gleichzeitig + 2k (max. 20); k = Runde − 1. **Die Phasen werden vorher kopiert** (`Duplicate`), sonst würden
  die gemeinsamen `BossPhase`-Ressourcen der Szene mitverändert. Ein Test prüft das (schlägt ohne Kopie an).
- **Neue Signale:** `WaveManager.EndlessRoundStarted(round)`, `EndlessRoundCleared(round)`. Eigenschaften
  `CurrentRound`, `WeekInRound`, `InSemesterBreak`, `WeekDurationLimit`, `Endless`.

### Test
- Neu: `modus` und `modus endlos` (Woche 1–14 wie im Semester), `endlos_kurve` (Woche 15–100 = Formel, Stichproben der
  Plan-Tabelle, Anschluss an Woche 14), `endlos_start 15/18/22/25/50`, `endlos_runde 13/23` (Semester → Runde 2 und
  Runde 2 → 3), `endlos_boss prof 1/2/4` und `zp 1/2/3`.
- `soak_endlos 30/50` (je 120 s) läuft nur mit `SOAK=1 bash tests/headless/run_tests.sh`.
- Komplette Suite grün, siehe Commit-Nachrichten.

### Noch nicht drin (Etappe 2)
Elite-Gegner, Themenwochen, Hektik, Meilensteine, Doppelprüfung, Obergrenzen für Geschosse und eigene Drops,
Rekorde (`EndlessRecords`, `user://endless_records.json`).

## 47. Hausaufgabenstapel teilt sich beim Tod in 2 Deadlines

**Datum:** 04.12.2026
**Dateien:** `scripts/enemies/HomeworkStack.cs`, `Enemy.cs`, `EnemySpawner.cs`, `WaveManager.cs`, `SpawnPlacement.cs`,
`scenes/enemies/homework_stack.tscn`, `tests/headless/*`

- **Nur beim echten Tod:** `HomeworkStack.Die()` teilt, dann wie bisher `Died` und `QueueFree`. Beim Auflösen
  (`Dissolve`: Phase 3 des Professors, Semesterferien) gibt es keine Teilung, weil `Dissolve` `Die()` nie aufruft.
- **Wo:** links und rechts vom Stapel, quer zur Richtung zum Spieler, 40 px von seiner Mitte. Ist die Stelle nicht frei,
  sucht `SpawnPlacement.FindFreeReachable` die nächste freie in der Nähe. Dabei steht der ganze Körper frei (Arena,
  Hindernisse), die Stelle ist vom Stapel aus auf gerader Linie erreichbar (nicht hinter einer Wand), und sie liegt im
  selben Bereich: Stirbt der Stapel in einem Seminarraum (NoSpawnZone), bleiben die Deadlines dort. Gibt es keine freie
  Stelle, erscheinen sie an der Stelle des Stapels (dort war Platz für den größeren Körper).
- **Einfügen erst am Ende des Frames** (`EnemySpawner.AddOffspring`, `CallDeferred`): Der Tod passiert oft mitten in der
  Treffer-Erkennung der Physik, dort darf kein neuer Körper dazukommen.
- **Werte der Woche:** automatisch über `Enemy._Ready` (`HealthMultiplier`, `DamageMultiplier` des Spawners), auch in
  der Prüfungsphase und im Endlos-Modus.
- **Schutz:** `Enemy.SetContactGrace(s)`. So lange kein Kontaktschaden, dazu halb durchsichtig und dann voll sichtbar.
- **Keine Kette:** Abgespaltene Stapel (falls jemand den Stapel als Gegnertyp einstellt) haben `IsSplitOffspring` und
  teilen sich nicht.
- **Woche:** Neues Signal `EnemySpawner.OffspringSpawned(child, parent)`, sofort beim Tod. Gehört der Stapel zur laufenden
  Woche, zählt der WaveManager die neuen Gegner mit: `WeekTotal` wächst um 2, `EnemiesRemainingChanged` meldet es
  (Beispiel: „noch 5 / 44" → „noch 6 / 46"). Die Woche endet erst, wenn auch die Deadlines weg sind. Das
  Spawn-Kontingent des Spawners bleibt gleich. Nach der Notbremse zählt nichts mehr mit.
- **Bosse:** Teilungen von Nachschub (Professor Phase 1/2) und Helfern (Zwischenprüfung Programmieren) zählen nicht zum
  Kontingent der Phase. `ReinforcementQuota`, `PhaseEnemiesSpawned`, `PhaseEnemiesTotal` und `MinionTotal` bleiben gleich,
  die Anzeige zeigt weiter „Nachschub der Phase". Die Deadlines zählen aber bei `SmallEnemyCount` mit, also beim Deckel
  für gleichzeitige kleine Gegner. Solange sie leben, schickt der Boss weniger Nachschub.
- **Exports am Stapel (Gruppe „Teilung"):**

  | Export | Standard | Bedeutung |
  |---|---|---|
  | `SplitCount` | 2 | neue Gegner beim Tod, 0 = aus |
  | `SplitScene` | `deadline.tscn` | Gegnertyp (leer = aus) |
  | `SplitGraceTime` | 0,4 s | kein Kontaktschaden nach dem Erscheinen |
  | `SplitDistance` | 40 px | Abstand von der Mitte des Stapels |
  | `SplitXpMultiplier` | 0,5 | `Enemy.XpMultiplier` der neuen Gegner |

- **Neu in `Enemy`:** `XpMultiplier` (Export, Standard 1). Für Elite-Gegner in Etappe 2 gedacht, jetzt schon für die
  Teilung genutzt.

### XP (für Philipp)
Die Deadlines lösen normal `Died` aus, Kill-XP kommen also automatisch, im Moment noch voll. Pro Teilung 2 zusätzliche
Kills. Ohne Halbierung etwa +44 % Kill-XP im Semester (≈ 3.160 zusätzlich zu ≈ 7.190), ≈ +50 % pro Endlos-Woche.
Mit `XpMultiplier` 0,5 ist es die Hälfte davon (≈ +22 %).

**Was Philipp tun müsste:** In `ExperienceSystem.OnEnemyDied` nach `int gained = XpPerKillByWeek[index];` eine Zeile:

```csharp
gained = Mathf.Max(1, Mathf.RoundToInt(gained * enemy.XpMultiplier));
```

### Test
- `teilen`:
  - Genau 2 Deadlines, gemeldet sofort, eingefügt am Ende des Frames.
  - Ganzer Körper frei, 40 px, quer zur Richtung zum Spieler.
  - Wochenwerte (Woche 9: Leben 7 statt 5), `XpMultiplier` 0,5.
  - In 0,3 s kein Kontaktschaden, danach schon.
  - Die neuen Gegner lösen `Died` aus.
- `teilen_wand`: Stapel unter einem Hindernis und an der Arenawand. Beide Deadlines stehen frei und auf der Seite des
  Stapels.
- `teilen_aufloesen`: `Dissolve` → keine Teilung, kein `Died`.
- `teilen_woche`: 2 Stapel in Woche 9. Die Anzeige läuft 2/2 → 4/4 → 3/4 → 4/6 → 1/6 → 0/6, das Spawn-Kontingent bleibt
  2, die Woche endet erst nach der letzten Deadline.
- `teilen_aus`: `SplitCount` 0 → nichts. Stapel als Gegnertyp → 2 Stapel, die sich nicht weiter teilen.
- `endboss`: neuer Check pro Phase: Teilungen ändern Kontingent, Anzeige und Helferzahl nicht. Der Deckel für
  gleichzeitige Gegner im Test zählt die abgespaltenen nicht mit.
- `wochenende boss` angepasst: Er besiegt auch abgespaltene Deadlines und erwartet am Ende „0 von 3 + 2 je Teilung".

### Schnell im Spiel ansehen
`main.tscn` → `WaveManager`: `Test Start Week` = 9 (Mensa, viele Stapel), mit F6 starten. Danach zurück auf 1, nicht
committen.

## 48. Neue Kurve (mehr Gegner, schwerer) und Boss-Hitbox

**Datum:** 04.12.2026
**Dateien:** `data/Enemies/semester_balance.tres`, `data/Enemies/endless_balance.tres`, `scripts/enemies/EndlessBalance.cs`,
`scenes/enemies/professor.tscn`, `midterm_exam.tscn`, `midterm_programming.tscn`, `tests/headless/*`,
`docs/endlos-modus.md`

### Neue Kurve (Semester)

Jede Woche +12–20 % Gegner statt bisher etwa +8 %. „Echt" = mit den Deadlines aus der Teilung der Stapel (Abschnitt 47).

| Woche | Gegner alt → neu | echt neu | Intervall | pro Spawn | Max | Leben × alt → neu | Schaden × |
|---|---|---|---|---|---|---|---|
| 1 | 20 → 25 | 25 | 1,2 | 1 | 32 | 1,00 → 1,00 | 1,00 |
| 2 | 22 → 30 | 30 | 1,1 | 1 | 34 | 1,06 → 1,07 | 1,00 |
| 3 | 24 → 35 | 35 | 1,0 | 1 | 38 | 1,12 → 1,14 | 1,00 |
| 4 | 26 → 40 | 40 | 0,9 | 1 | 42 | 1,18 → 1,21 | 1,00 |
| 5 (Zwischenprüfung) | 18 → 24 | ≈ 34 | 1,0 | 1 | 18 | 1,24 → 1,28 | 1,00 |
| 6 | 30 → 48 | ≈ 64 | 1,6 | 2 | 46 | 1,30 → 1,36 | 1,00 |
| 7 | 34 → 56 | ≈ 75 | 1,45 | 2 | 50 | 1,36 → 1,44 | 1,05 |
| 8 | 38 → 64 | ≈ 85 | 1,3 | 2 | 54 | 1,42 → 1,52 | 1,10 |
| 9 | 44 → 74 | ≈ 111 | 1,2 | 2 | 58 | 1,48 → 1,60 | 1,15 |
| 10 (Zwischenprüfung) | 30 → 40 | ≈ 60 | 1,1 | 2 | 24 | 1,54 → 1,68 | 1,20 |
| 11 | 60 → 92 | ≈ 138 | 1,0 | 2 | 62 | 1,60 → 1,78 | 1,25 |
| 12 | 75 → 108 | ≈ 162 | 1,0 | 3 | 66 | 1,66 → 1,88 | 1,30 |
| 13 | 90 → 122 | ≈ 183 | 0,9 | 3 | 70 | 1,72 → 1,98 | 1,35 |
| 14 | 100 → 135 | ≈ 203 | 0,85 | 3 | 74 | 1,78 → 2,08 | 1,40 |
| Prüfungsphase | – | – | 1,6 | 2 | – | 1,78 → 2,08 | 1,40 |

- **Bosswochen (Variante a):** weiter weniger Gegner als die Woche davor, damit man sich auf den Boss konzentrieren kann.
  Die Zwischenprüfungen bringen eigene Helfer mit (Programmieren: 8 Stapel, durch die Teilung bis zu 24 Gegner).
- **Gegnermix früher:** Deadline ab Woche 2 (statt 3), Müdigkeit ab Woche 3 (statt 4). Stapel weiter ab 5, Trittbrettfahrer ab 6.
- **Kontaktschaden:** `WeekBalance.DamageMultiplier` gilt jetzt auch im Semester: bis Woche 6 1,0, dann +0,05 pro Woche.
- **Tempo:** unverändert. Ein Tempo-Faktor kommt mit „Hektik" in Etappe 2.
- **Gesamt:** Gegner × Leben in Woche 14 etwa +58 %. Mehr Kills bringen auch mehr XP. Alles ist in der `.tres`
  einstellbar und soll nach dem Probespielen nachgestellt werden.
- **Endlos:** Die Startwerte sind die neue Woche 14 (135 Gegner, 0,85 s, Max 74, Leben 2,08, Schaden 1,40). Die
  Grenzen sind jetzt 250 Gegner pro Woche und 0,5 s Intervall, Max. gleichzeitig bleibt 100 (bis zu den SOAK-Läufen).
  Tabelle: `docs/endlos-modus.md`.

### Boss-Hitbox

Alle Bosse nutzen noch das Platzhalter-Bild `icon.svg` (abgerundetes Quadrat). Die Ecken ragten etwa 20 % aus der Hitbox.

| Boss | Bild | Hitbox alt → neu | Bild in der Hitbox (gemessen) | Hitbox außerhalb des Bildes |
|---|---|---|---|---|
| Zwischenprüfung Mathe | 128 px × 1,2 | 75 → **84** | 89,4 % | 5,5 % |
| Zwischenprüfung Programmieren | 128 px × 1,2 | 75 → **84** | 89,4 % | 5,5 % |
| Professor | 128 px × 1,8 | 112 → **125** | 88,8 % | 4,4 % |

- Kreis statt Rechteck, weil der Locher bis zum Rand über `BodyRadiusCached` misst. Das stimmt nur bei Kreisen genau.
- Professor Phase 3: `PreferredDistance` 400 → **350**. Er hält also 290–410 px Abstand statt 340–460, sein Rand ist
  dann 165–285 px weg.
- Kommt echte Boss-Grafik, misst `boss_treffer` die Abdeckung an den neuen Pixeln automatisch neu.

### Der Stift und die Bosse (Philipps Code, nur geprüft)

Der Stift ist **kein** Area2D und kein Körper und hat keine `collision_mask`. Er rechnet nur mit Abständen zur
**Mitte** des Gegners. Die Boss-Hitbox ist ihm deshalb egal. Einen normalen Schuss trifft er immer: Er fliegt auf die
Mitte zu (11,7 px pro Frame, Treffer ab 16 px Abstand), es gibt kein Durchrutschen. Die Hitbox ist auch nie aus, weder
im Sturmangriff noch in der Wechselpause. In der Wechselpause nimmt der Boss absichtlich keinen Schaden.

Warum der Stift die Bosse trotzdem „nicht immer trifft":
1. **Reichweite bis zur Mitte:** Der Stift sucht sein Ziel mit Reichweite 250 bis zur *Mitte*. Der Professor hält
   290–410 px Mitte-Abstand. Der Stift schießt deshalb oft gar nicht auf ihn, obwohl sein Rand sichtbar nah ist.
2. **Durchschlag (Ultimate) zählt nur die Mitte:** Ein Gegner zählt nur, wenn seine *Mitte* höchstens 20 px neben der
   Flugbahn liegt. Läuft der Boss seitlich, fliegt der Stift sichtbar durch ihn hindurch, ohne zu treffen.

**Was Philipp ändern müsste (Text zum Weitergeben):**

> **1. `Weapon.FindNearestEnemy` bis zum Rand messen** (wie `HolePunchWeapon.DistanceToEdge`). Statt
> `float distance = GlobalPosition.DistanceTo(enemy.GlobalPosition);`:
> ```csharp
> float radius = enemy is Enemy body ? body.BodyRadiusCached : 0.0f;
> float distance = Mathf.Max(0.0f, GlobalPosition.DistanceTo(enemy.GlobalPosition) - radius);
> ```
> Das gilt für alle Waffen, die `FindNearestEnemy` nutzen. Kleine Gegner haben 18–50 px Radius, die Reichweite wirkt
> dort also etwas größer.
>
> **2. `PenProjectile.HitAlongPath` mit Körper-Radius.** Pro Gegner `float r = enemy is Enemy body ? body.BodyRadiusCached : 0.0f;`
> und die Bedingungen erweitern:
> ```csharp
> if (along < -r || along < previous - PierceHalfWidth - r || along > _travelled + r
>     || offset.Length() > PierceRange + r
>     || (offset - Direction * along).Length() > PierceHalfWidth + r
>     || !_pierced.Add(enemy.GetInstanceId()))
> {
>     continue;
> }
> ```
>
> **3. Optional: keine Ziele in der Wechselpause.** In der Wechselpause nimmt der Boss keinen Schaden, der Schuss ist
> verschenkt. Filter beim Zielen: `FindNearestEnemy(e => e is not ExamBoss { IsTransitioning: true })`. Oder ein sichtbarer
> „geblockt"-Effekt.

### Test
- **`boss_treffer prof|zp|zpp`:**
  - **A:** Undurchsichtige Pixel des Bildes × scale gegen den Hitbox-Kreis. Mindestens 88 % des Bildes liegen in der
    Hitbox, höchstens 10 % der Hitbox liegt außerhalb des Bildes.
  - **B:** Physik-Abfrage aus 16 Winkeln: 3 px innerhalb trifft, 4 px außerhalb nicht. Das gilt beim Erscheinen, im
    Sturmangriff (Programmieren, Professor Phase 2) und in der Wechselpause (Professor). Hitbox und Ebene werden jeden
    Frame geprüft.
  - **C:** Der echte Stift (`Pen.tscn`) aus 16 Winkeln, 220 px von der Mitte: 16 von 16 Treffern.
  - **D (`[INFO]`, zählt nicht):** Rand 200 px weg, aber Mitte weiter als 250: heute 0 von 8 (Fix 1). Durchschlag bei
    seitlich laufendem Boss: heute 0 von 8 (Fix 2). Nach Philipps Fix werden daraus echte Checks.
- **Angepasst:**
  - `endlos_kurve`: neue Tabelle, Anschluss an Woche 14 auch beim Schaden, Semester-Schaden 1,0 bis Woche 6, dann bis 1,40.
  - `wochenende`: neue Faktoren für dieselbe Gegnerzahl.
  - `zwischenpruefung`: Grenzen 24/40 Wochengegner, 24/28 gleichzeitig. Außerdem zählt der Test nur noch Boss-Geschosse:
    Die verlangsamenden der Müdigkeit wurden bisher bei der „größten Salve" mitgezählt.
  - `teilen`: Kontaktschaden mit Wochenfaktor. `teilen_woche`: Faktor 0,03.
  - `spender mensa`: Prüfte das Leben aus dem Tablettwagen mit nur 4 Würfen bei 60 % und schlug deshalb in etwa 2,6 %
    der Läufe zufällig fehl. Jetzt mindestens 10 Teile, und der Test wartet, bis das letzte gelandet ist (ein Teil im
    Flug liegt noch an der Klappe und zählte sonst als „in Hindernis").

### Schnell anspielen
`main.tscn` → `WaveManager` → `Test Start Week`, mit F6 starten, danach zurück auf 1:
- **1:** neuer Anfang (25 Gegner, Deadline ab Woche 2)
- **4:** letzte normale Woche vor der ersten Zwischenprüfung (40 Gegner)
- **5:** Zwischenprüfung Mathe mit größerer Hitbox
- **9:** viele Stapel und Teilungen, Schaden steigt
- **10:** Zwischenprüfung Programmieren (Sturmangriff, Hitbox 84)
- **14:** Höhepunkt (135 Gegner, Leben ×2,08, Schaden ×1,40)
- **15:** Prüfungsphase mit dem Professor (Phase 3 jetzt näher)
- Endlos: `Test Mode` = Endless, `Test Start Week` = 15 oder 25

