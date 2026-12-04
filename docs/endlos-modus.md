# Endlos-Modus (Stand: 04.12.2026, Etappe 1, Kurve angepasst)

> Written for: das Team (Philipp, Tim, Fabian). Beschreibt, was der Endlos-Modus heute kann, wie man ihn startet, welche Signale es gibt und was von euch gebraucht wird. Gegner, Wellen und Bosse: Mert.

## Was ist der Endlos-Modus?

Ein zweiter Spielmodus neben dem Semester. Er endet nur durch den Tod des Spielers.

- **Runde 1 ist das normale Semester:** Woche 1–14, dann die Prüfungsphase mit dem Professor.
- **Danach die Semesterferien:** 8 Sekunden Pause. Der Schild wird voll, der Spieler bekommt 25 % seiner Max-Leben zurück, und alle kleinen Gegner lösen sich auf.
- **Ab Runde 2:** jeweils 10 Wochen, dann wieder der Professor. Die Wochen zählen weiter: Runde 2 = Woche 15–24, Runde 3 = Woche 25–34 usw.
- **Ein Semester-Ende gibt es nicht.** `SemesterFinished` kommt im Endlos-Modus nie.

### Ablauf einer Runde ab Runde 2

| Woche der Runde | Ort | Besonderes |
|---|---|---|
| 1–2 | Gänge | |
| 3–4 | Outdoor-Campus | Woche 4: Zwischenprüfung Mathe |
| 5–6 | Bibliothek | |
| 7–8 | Mensa | Woche 8: Zwischenprüfung Programmieren |
| 9–10 | Hörsaal | |
| Prüfung | Hörsaal | Professor (3 Phasen), ohne normalen Nachschub |
| Semesterferien | danach Gänge | 8 s, Schild voll, +25 % Leben |

## Wie starte ich ihn?

**Im Spiel (später):**
Das Menü setzt den Modus, bevor es die Spielszene lädt:

```csharp
RunMode.Current = GameMode.Endless;   // "Endlos"-Button
// RunMode.Current = GameMode.Semester; // "Start"-Button: unbedingt ausdrücklich setzen
GetTree().ChangeSceneToFile("res://main.tscn");
```

Der Wert ist statisch und überlebt den Szenenwechsel. Setzt "Start" ihn nicht, bleibt nach einem Endlos-Run der Endlos-Modus aktiv.

**Zum Testen (heute):**
1. In Godot `main.tscn` öffnen und den Knoten `WaveManager` auswählen.
2. `Test Mode` auf **Endless** stellen und `Test Start Week` auf die gewünschte Woche, zum Beispiel:
   - 15: Runde 2, Woche 1 (Gänge)
   - 18: Runde 2 mit Zwischenprüfung Mathe
   - 24: letzte Woche von Runde 2, danach kommt der Professor
   - 25: Runde 3
3. Die Szene direkt mit **F6** starten (F5 startet das Hauptmenü).
4. **Wichtig:** Die Werte danach zurückstellen (`Test Mode` = Auto, `Test Start Week` = 1) und nicht committen.

Tipp: `Test Enemy Count Factor` = 0 beendet jede Woche sofort. So kommt man schnell zum Professor und in die Semesterferien.

## Schwierigkeit ab Woche 15

Alle Werte stehen in `data/Enemies/endless_balance.tres` und sind im Inspektor einstellbar. In den Formeln ist n = Woche − 14.
Die Startwerte sind genau die Werte von Woche 14 des Semesters (neue Kurve, `docs/gegner-ki.md` Abschnitt 48), damit es
nahtlos weitergeht. Ein Test prüft das.

| Wert | Formel | W15 | W19 | W24 | W34 | W44 | W64 |
|---|---|---|---|---|---|---|---|
| Gegner pro Woche | 135 + 6n, max. 250 | 141 | 165 | 195 | 250 | 250 | 250 |
| Spawn-Intervall (s) | 0,85 − 0,015n, min. 0,5 | 0,835 | 0,775 | 0,70 | 0,55 | 0,50 | 0,50 |
| Gegner pro Spawn | 3 + n/10, max. 5 | 3 | 3 | 4 | 5 | 5 | 5 |
| Max. gleichzeitig | 74 + 2n, max. 100 | 76 | 84 | 94 | 100 | 100 | 100 |
| Leben-Faktor | 2,08 × 1,06ⁿ, ohne Grenze | 2,21 | 2,78 | 3,73 | 6,67 | 11,9 | 38,3 |
| Kontaktschaden-Faktor | 1,40 + 0,02n, max. 2 | 1,42 | 1,50 | 1,60 | 1,80 | 2,0 | 2,0 |

- **Warum ohne Grenze beim Leben:** Ab etwa Level 15 sind alle Waffen voll ausgebaut. Die Gegner werden aber weiter um 6 % pro Woche zäher, deshalb endet jeder Run irgendwann. Ziel: Gute Spieler schaffen Woche 30–40.
- **Gegnermix:** wie im Semester ab Woche 14, also alle Typen. Ein Viertel davon sind Hausaufgabenstapel, die sich beim
  Tod in 2 Deadlines teilen (Abschnitt 47). Echt sind es also etwa 1,5-mal so viele Gegner wie in der Tabelle.
- **Max. gleichzeitig bleibt bei 100,** bis die Dauerläufe (`SOAK=1`) die Leistung geprüft haben.
- **Notbremse:** Ab Woche 15 endet eine Woche spätestens nach 300 s statt nach 240 s.

## Bosse pro Runde

Mit k = Runde − 1 gilt:
- Leben × (1 + 0,6k), auch das Auffüllen in Phase 3
- Angriffs- und Beschwörungs-Intervalle × 0,9ᵏ, mindestens Faktor 0,65
- Schaden × (1 + 0,15k), höchstens Faktor 2
- Tempo + 5 % pro Runde, höchstens +20 %
- Nachschub-Kontingent × (1 + 0,25k)
- gleichzeitige Helfer + 2 pro Runde, höchstens 20

| Runde | Professor: Leben / Phase 3 | Zwischenprüfung: Leben | Intervalle | Schaden |
|---|---|---|---|---|
| 1 (Semester) | 3000 / 1500 | 500 | ×1,0 | ×1,0 |
| 2 | 4800 / 2400 | 800 | ×0,90 | ×1,15 |
| 3 | 6600 / 3300 | 1100 | ×0,81 | ×1,30 |
| 4 | 8400 / 4200 | 1400 | ×0,73 | ×1,45 |

## Signale und Eigenschaften (WaveManager)

| Signal oder Eigenschaft | Bedeutung |
|---|---|
| `IsEndless` | Läuft der Endlos-Modus? |
| `CurrentRound` | Runde 1 = Semester, 2, 3, … |
| `WeekInRound` | Woche innerhalb der Runde (1–10, in Runde 1 = Woche) |
| `CurrentWeek` | fortlaufende Woche (15, 16, …) |
| `InSemesterBreak` | die Semesterferien laufen |
| `EndlessRoundStarted(int round)` | beim Start und nach den Semesterferien |
| `EndlessRoundCleared(int round)` | Professor der Runde besiegt, Semesterferien beginnen |

Die vorhandenen Signale gelten weiter:
- `WeekChanged`, mit der fortlaufenden Woche
- `ExamPhaseStarted`, am Ende jeder Runde
- `BossWarning`, `BossSpawnMarked`, `BossSpawned`
- `EnemiesRemainingChanged`
- `LocationChanged`

## Wer was ändern müsste (geprüft am 04.12.2026)

Bei Woche 15+ gibt es **keinen Absturz und keinen Index außerhalb des Bereichs**. Diese Stellen passen aber noch nicht ganz:

| Stelle | Was passiert ab Woche 15 | Wer | Vorschlag |
|---|---|---|---|
| `ExperienceSystem.XpPerKillByWeek` | Der Index wird auf 13 begrenzt, es gibt also immer 16 XP pro Kill. Kein Fehler. Weil es mehr Gegner pro Woche gibt, kommen aber etwa 3–4 Level-Ups pro Woche, und jedes pausiert das Spiel. Ab etwa Level 15 sind alle Waffen voll, dann werden Level-Ups übersprungen. | Philipp | Im Endlos-Modus ab Level 25 steiler (+40 statt +20 XP pro Level). Wenn alles voll ist: "Fleißkarten" mit abnehmender Wirkung. |
| `RunManager` (Credits) | `Woche × 10` wächst mit der fortlaufenden Woche. Ein Tod in Woche 34 bringt etwa 840 Credits, ein Semestersieg etwa 340. Der ganze Shop kostet etwa 3900. | Philipp | Bis Woche 14 die normale Formel, danach halber Ertrag pro Level, Woche und Boss. |
| `RunManager.RunEnded` | Im Endlos-Modus nur beim Tod (`won = false`), weil `SemesterFinished` nie kommt. Das ist so richtig. | Philipp | Endbildschirm-Variante: "Exmatrikuliert in Woche X (Runde Y)". |
| `Hud.cs` | Zeigt "Woche 23", nach dem Professor "Prüfungsphase" und danach wieder "Woche 25". Funktioniert, aber ohne Runde. | Philipp | "Woche 23 · Runde 2" über `CurrentRound`. Banner bei `EndlessRoundStarted`. |
| `MainMenu.cs` | kennt nur das Semester | Philipp | Button "Endlos" setzt `RunMode.Current`, "Start" setzt ausdrücklich `Semester`. |
| `SoundManager.cs` | Gong nur einmal pro Spiel (passt). Nach dem Professor wird die Boss-Musik ausgeblendet. In den Semesterferien ist Stille, danach startet mit dem Ortswechsel die normale Musik. `semester_geschafft` kommt nicht (richtig). | Tim | Optional: Jingle für `EndlessRoundStarted` ("Neues Semester") und eine Ferien-Melodie für `EndlessRoundCleared`. |
| `ui_kern_test.gd` | liest nur `CurrentWeek`, nicht betroffen | – | – |

## Was noch kommt (Etappe 2, Mert)

- **Elite-Gegner ab Woche 18:** 3× Leben, golden; dazu `Enemy.IsElite` und `Enemy.XpMultiplier` für Philipp.
- **Weitere Elemente:** Themenwochen, Hektik (schnellere Gegner ab Woche 30), Meilensteine mit Banner-Signal und Doppelprüfung ab Runde 3.
- **Obergrenzen:** für Gegner-Geschosse und für meine eigenen Drops (Kisten, Spender, Item-Punkte, Elite-Drop; nicht für Philipps XP-Kugeln).
- **Rekorde:** eigene Klasse `EndlessRecords` in `user://endless_records.json`, Top 5, Rangfolge erst Woche, dann Kills. Philipp liest sie nur aus. `run_tests.sh` sichert die Datei wie `meta_progress.json`.
- **Dauerläufe:** `SOAK=1 bash tests/headless/run_tests.sh` (Woche 30 und 50, je 120 s); danach Entscheidung über Object Pooling.

## Wünsche an Fabian (optional)

- Aussehen der Elite-Gegner (statt goldenem Farbton)
- Runden-Banner
- Icon für den Endlos-Button
- Rekord-Abzeichen
