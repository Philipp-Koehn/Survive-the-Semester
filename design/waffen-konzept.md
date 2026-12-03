# Waffenkonzept

Story 015 · Stand 2026-12-03 · mit dem Nutzer besprochen und bestätigt.
Grundlage für die Stories 016 bis 018. Alle Zahlen sind Startwerte und noch nicht erprobt.
Gebaut sind bisher nur Stift, Taschenrechner und Laptop in ihrer alten Form.

## 1. Überblick

Der Charakter trägt höchstens **3 von 6 Waffen**. Nur die aktive Waffe wirkt, jede hat ihren eigenen Nutzen.

| Waffe | Gegenstand im Studium | Rolle | Angriff |
|---|---|---|---|
| Stift | Mitschreiben | Boss-Töter | Einzeltreffer auf den nächsten Gegner |
| Taschenrechner | Rechnen in der Klausur | Schwarm um den Spieler | Puls rundum |
| Laptop | Programmieren, alles stürzt ab | Support: Gegner bremsen | trifft ein Ziel und legt dort eine Slow-Zone |
| Locher | Unterlagen abheften | Schrotflinte: hoher Schaden ganz nah | Konfetti-Kegel |
| Radiergummi | Fehler wegradieren | ferne und verstreute Ziele | springt zwischen Gegnern |
| Kaffeebecher | Lernnacht | Support: Selbst-Buff | wird getrunken, kein Schaden |

## 2. Situation → Waffe

| Situation | Beste Wahl | Warum keine andere |
|---|---|---|
| Einzelner Boss | Stift | höchster Schaden auf ein Ziel aus sicherer Entfernung; nur der Locher direkt am Boss macht mehr |
| Schwarm rund um den Spieler | Taschenrechner | trifft alle Seiten gleichzeitig |
| Verfolger, Sturmangriff, eingekreist | Laptop | einzige Waffe, die Gegner bremst |
| Dichter Pulk direkt vor dem Spieler | Locher | viel mehr Schaden je Gegner als der Taschenrechner, tötet Standardgegner ganz nah mit einem Schuss |
| Fliehender Trittbrettfahrer, schießende Müdigkeit, verstreute Gegner | Radiergummi | größte Reichweite, erreicht mehrere Ziele nacheinander |
| Kurz vor Boss oder Welle | Kaffeebecher | verstärkt die beiden anderen Waffen und füllt den Schild auf |

| Waffe | Schwäche |
|---|---|
| Stift | nur ein Gegner pro Schuss (bis zur Ultimate), langsame Schussfolge |
| Taschenrechner | kurze Reichweite |
| Laptop | sehr wenig Schaden |
| Locher | muss ganz nah ran, nur eine Richtung |
| Radiergummi | schwach gegen ein einzelnes Ziel |
| Kaffeebecher | kein Schaden, langer Cooldown, belegt einen der 3 Plätze |

## 3. Waffen im Einzelnen

Für alle Waffen mit Schaden gilt wie bisher: 4 Level, danach die Ultimate. Der Cooldown sinkt um
0,05 s je Level. Die Ultimate verdoppelt den Schaden und gibt 1,5-fache Reichweite, Ausnahmen stehen bei der Waffe.
Alle Werte sind im Inspektor einstellbar.

DPS = Schaden pro Sekunde je getroffenem Gegner, ohne Krit, Schadens-Multiplikator 1,0.

### 3.1 Stift

- Schießt ein Projektil auf den nächsten Gegner in Reichweite; es folgt ihm, der Schaden kommt beim Einschlag (Story 024, 700 px/s).
- **Ultimate „Durchschlag“** (schon gebaut, Story 014): trifft alle Gegner auf der Linie.
- Neu: `DamagePerLevel` 4 → **10**. Level 1 bleibt unverändert. So ist der Stift der Boss-Töter.

| Schaden | Cooldown | Reichweite | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|---|---|
| 10 (+10) | 2,0 s | 250 px | 5,0 | 10,3 | 15,8 | 21,6 | 43,2 |

### 3.2 Taschenrechner

- Trifft alle Gegner im Radius.
- **Ultimate „Nachleuchten“** (schon gebaut, Story 014): ein Feld bleibt kurz liegen und schadet weiter.
- Werte unverändert.

| Schaden | Cooldown | Reichweite | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|---|---|
| 5 (+2) | 1,2 s | 120 px | 4,2 | 6,1 | 8,2 | 10,5 | 21,0 bis 32,4 (mit Nachleuchten) |

### 3.3 Laptop (eigene Funktion: „Absturz“)

(Am 03.12.2026 geändert, Story 023: Die liegenden Slow-Zonen ersetzen das Einfrieren aus Story 017.)

- Schießt einen Schwarm grüner 0 und 1 auf einen Gegner in Reichweite (Story 024, 600 px/s); der Schaden kommt beim
  Einschlag. Der Treffer legt an der Trefferstelle eine **Slow-Zone**, die 2 s liegen
  bleibt. Sie bewegt sich nicht mit dem Ziel und entsteht auch, wenn das Ziel am Treffer stirbt.
- Bevorzugt Gegner, die in keiner Zone des Laptops stehen, den nächsten zuerst.
- Jeder Gegner in der Zone läuft mit **halbem Tempo**, auch wenn er erst später hineinläuft, auch im Sturmangriff.
  Wer sie verlässt, ist wieder normal schnell. Eingefroren wird nicht mehr. Schießen und Helfer rufen geht weiterhin.
- **Bosse** werden nur auf 75 % Tempo gebremst.
- „In der Zone“ heißt: Der Mittelpunkt des Gegners liegt darin.
- Der Zonenradius wächst mit dem Level: 80 / 100 / 120 / 140 px. Schaden nimmt nur das Ziel.
- Zonen verlangsamen nicht doppelt, es gilt der kleinste Faktor.
- **Ultimate „Netzwerk-Absturz“** (Kette, die Sprünge als Ketten aus 0 und 1): Steht ein Gegner außerhalb, aber höchstens 120 px vom Zonenrand entfernt,
  entsteht um ihn eine weitere Zone, und von dort wird genauso weitergesucht. Genommen wird immer der Gegner, der der
  zuletzt entstandenen Zone am nächsten ist. Höchstens 3 Sprünge, also 4 Zonen pro Schuss, alle 140 px groß und
  gleichzeitig. Ohne passenden Gegner endet die Kette.
- Bewusst wenig Schaden: Der Laptop ist eine Support-Waffe. Das gilt auch, wenn er als Startwaffe gewählt wird.

| Schaden | Cooldown | Reichweite | Zonendauer | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|---|---|---|
| 5 (+2) | 2,5 s | 350 px | 2,0 s | 2,0 | 2,9 | 3,8 | 4,7 | 9,4 |

### 3.4 Locher

- Konfetti-Kegel von 60° in Richtung des nächsten Gegners. Jeder Gegner im Kegel wird einmal getroffen.
- **Wirkt wie eine Schrotflinte** (am 03.12.2026 geändert): Voller Schaden bis 45 px zum Rand des Gegners
  (Berührung = 28 px), danach gleichmäßig weniger, an der Reichweitengrenze noch **30 %**.
- Reichweite und Entfernung zählen bis zum **Rand** des Gegners, nicht bis zur Mitte. Sonst wären große Bosse nie erreichbar.
- **Ultimate „Doppellochung“**: zwei Salven kurz nacheinander (0,25 s Abstand). Schadensfaktor **1,0** statt 2.
  Getroffene Gegner **brennen**: 5 Schaden alle 0,5 s, 3 s lang. Der Brand stapelt nicht, ein neuer Treffer erneuert die Dauer.

| Schaden | Cooldown | Reichweite | Entfernung | L1 | L2 | L3 | L4 | Ultimate (beide Salven) |
|---|---|---|---|---|---|---|---|---|
| 26 (+10) | 2,4 s | 110 px | ganz nah | 10,8 | 15,3 | 20,0 | 24,9 | 49,8 + 10 Brand = 59,8 |
| | | Ultimate 165 px | am Rand | 3,3 | 4,7 | 6,1 | 7,6 | 15,1 + 10 Brand = 25,1 |

Ganz nah liegt der Locher auf jeder Stufe über dem Stift (5,0 / 10,3 / 15,8 / 21,6 / 43,2), am Rand klar darunter.
Dafür muss man direkt an den Gegner heran und riskiert Kontaktschaden.

### 3.5 Radiergummi

- Fliegt zuerst auf den **am weitesten entfernten** Gegner in Reichweite und springt dann von Gegner zu Gegner.
- Höchstens 4 Treffer pro Wurf, jeder Gegner höchstens einmal pro Wurf.
- Findet er kein nächstes Ziel, fliegt er geradeaus weiter und prallt von Wänden ab.
- **Ultimate „Krümel-Teilung“**: Beim ersten Treffer teilt er sich in 3 Gummis, die je bis zu 3 weitere Gegner
  treffen (höchstens 10 Treffer pro Wurf). Schadensfaktor **1,0** statt 2.

| Schaden | Cooldown | Reichweite | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|---|---|
| 6 (+2) | 1,8 s | 400 px | 3,3 | 4,6 | 5,9 | 7,3 | 7,3 |
| bei vollen Treffern gesamt | | | 13,3 | 18,3 | 23,5 | 29,1 | 72,7 |

Startwerte für den Flug: Tempo 450 px/s, Suchradius für das nächste Ziel 200 px, Lebensdauer 2,5 s.

### 3.6 Kaffeebecher

- Wird **beim Anwählen** getrunken, sobald er bereit ist. Danach wechselt man zurück, der Buff bleibt.
- Macht selbst keinen Schaden. Ist er die aktive Waffe, schießt in dieser Zeit nichts.
- Buff: Schaden **×1,25**, Angriffs-Cooldown **×0,8** (für Cooldowns, die während des Buffs beginnen), Schild wird aufgefüllt.
- Der Cooldown beginnt beim Trinken und läuft auch, wenn eine andere Waffe aktiv ist.
- **Ultimate „Koffeinschock“**: längerer Buff, dazu 30 % mehr Lauftempo und keine Verlangsamung.

| | L1 | L2 | L3 | L4 | Ultimate |
|---|---|---|---|---|---|
| Buff-Dauer | 5 s | 5,5 s | 6 s | 6,5 s | 8 s |
| Cooldown | 20 s | 19 s | 18 s | 17 s | 17 s |
| Schild aufgefüllt (von 25) | 8 | 10 | 12 | 14 | 14 |
| Ø mehr Schaden, wenn immer sofort getrunken | 14 % | 16 % | 19 % | 21 % | 26 % |

## 4. Regeln für 3 Plätze und 6 Waffen

- Höchstens 3 Waffen. Die Startwaffe liegt auf Platz 1.
- Sind alle 3 Plätze belegt, bietet das Level-Up nur noch Waffen-Level und Ultimates an. Kein Tauschen, kein Ablegen.
- Solange ein Platz frei ist, kann jede Waffe erscheinen, die man noch nicht trägt, auch der Kaffeebecher. Nie doppelt.
- Auch der Kaffeebecher hat 4 Level und eine Ultimate.

## 5. Startwaffen-Shop

| Waffe | Credits | Startwaffe? |
|---|---|---|
| Stift | gratis | ja |
| Taschenrechner | 150 | ja (wie bisher) |
| Laptop | 300 | ja (wie bisher) |
| Radiergummi | **450** | ja, neu |
| Locher | **600** | ja, neu |
| Kaffeebecher | – | nein, nur beim Level-Up (macht keinen Schaden) |

Ein Run bis Woche 7 bringt etwa 110 Credits: Radiergummi nach etwa 4 Runs, Locher nach etwa 5 bis 6.
Bestehende Freischaltungen und Credits bleiben erhalten.

## 6. Bedarf bei den Kollegen

**Tim (Sounds):** Kaffee trinken, Locher-Salve, Radiergummi-Wurf, Radiergummi-Abprall, Slow-Zone (Laptop).

**Fabian (Grafik):** Icons für alle 6 Waffen, Radiergummi als Geschoss, Konfetti, Slow-Zone des Laptops mit
Verbindung zwischen den Zonen, Icon für den Kaffee-Buff.

**Anzeigen (Philipp, UI):** Buff-Anzeige mit Restdauer, Cooldown des Kaffeebechers, nur noch 3 Waffenplätze.

**Mert (zur Info):**

- Der Laptop nutzt das vorhandene `Enemy.SetSpeedModifier` / `ClearSpeedModifier`. An seinem Code ändert sich nichts.
- Der Stift wird gegen Bosse deutlich stärker (Ultimate 43 statt 24 DPS). Die Werte des Professors beruhen auf
  24 bis 32 DPS je Waffe (`docs/gegner-ki.md`, Abschnitt 45).
- Der Locher macht direkt am Gegner noch mehr: 25 DPS auf Level 4, rund 60 DPS mit Ultimate.

## 7. Hinweise für die Umsetzung

- **Story 017:** Stift `DamagePerLevel` auf 10, Laptop auf die Werte aus 3.3 und mit Absturz. Bosse sind an der
  Group `"bosses"` erkennbar.
- **Story 023:** Laptop auf Slow-Zonen und Sprungkette aus 3.3 umgestellt. Das Einfrieren ist damit entfallen.
- **Story 018:** Locher, Radiergummi, Kaffeebecher. Bestehende Szenen nicht umbenennen, `MetaProgress` speichert den Szenenpfad.
- **Nachleuchten mit Kaffee:** Der Cooldown des Taschenrechners (0,84 s auf Level 4) liegt dann unter der
  Felddauer (1,0 s), Felder überlappen sich. Beim Balancing prüfen.
- **Story 011:** Alle Werte erproben, besonders Stift gegen Bosse, Radiergummi-Ultimate im Gedränge und den Laptop als Startwaffe.
