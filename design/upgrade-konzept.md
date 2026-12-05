# Upgrade-Konzept: Skilltree und Waffen-Level

Story 029, Teil 1 · Stand 2026-12-04 · **vom Nutzer am 04.12.2026 bestätigt.**
Gilt für Story 029 (Skilltree) und Story 028 (sichtbare Waffen-Level). Alle Zahlen sind Startwerte und nicht erprobt.

Passive Upgrades beim Level-Up gibt es nicht (Story 019 am 04.12.2026 gestrichen).

## 1. Drei Systeme, drei Aufgaben

| System | Wann | Was es ändert | Was es nicht tut |
|---|---|---|---|
| Waffen-Level (028) | im Run | Form einer Waffe: Durchschlag, Radius, Kegel, Sprünge | keine Spezialeffekte |
| Skilltree (029) | dauerhaft, Shop | Werte-Wahl und Spezialeffekte je Waffe, Freischaltung der Ultimate | ändert nicht die Form aus den Leveln |
| Shop-Upgrades (vorhanden) | dauerhaft, Shop | Leben, Schaden und Krit für alle Waffen | nichts Waffen-Eigenes |

**Schwach nach stark.** Ein neuer Spielstand hat keinen Knoten und keine Ultimate. Im Run wächst die Waffe von Level 1
(bewusst schwach) bis Level 4. Über viele Runs kommen Knoten dazu, am Ende die Ultimate.

## 2. Skilltree

### 2.1 Regeln

- Jede der 6 Waffen hat **4 Knoten**: Werte-Wahl, Spezial-Wahl 1, Spezial-Wahl 2, Ultimate.
- Die Knoten werden der Reihe nach gekauft. Bei jeder Wahl nimmt man beim Kauf A **oder** B, nie beide. Die andere
  Seite gibt es nur über das Zurücksetzen.
- Gekaufte Knoten wirken ab Run-Start, auch wenn die Waffe erst beim Level-Up dazukommt, und schon auf Level 1.
- Die Ultimate ist die vorhandene. Im Run erscheint sie wie bisher erst nach Waffen-Level 4.
- **Zurücksetzen:** pro Waffe, kostet **150 Credits**. Alle Knoten dieser Waffe werden entfernt, ihre Kaufpreise
  zurückgezahlt, die Gebühr wird dabei verrechnet. Danach kauft man neu.
- **Rückzahlung:** Ein Reset zahlt je Knoten den Preis zurück, der **beim Kauf gezahlt wurde** (er steht im Spielstand),
  auch wenn die Preise später geändert werden. Knoten aus alten Spielständen ohne gespeicherten Preis zählen mit dem
  aktuellen Preis.

### 2.2 Preise

| Knoten | 1: Werte | 2: Spezial 1 | 3: Spezial 2 | 4: Ultimate | Summe |
|---|---|---|---|---|---|
| Credits | 70 | 120 | 160 | 220 | 570 |

Ein Run bringt etwa 110 bis 150 Credits, die erste Ultimate also nach etwa 4 bis 5 Runs. Alle 6 Bäume: 3420 Credits,
zusätzlich zum bisherigen Shop. Story 011 prüft Preise und Ertrag.

### 2.3 Knoten je Waffe

Jede Zelle: **A** / **B**.

| Waffe | 1: Werte | 2: Spezial 1 | 3: Spezial 2 | 4: Ultimate |
|---|---|---|---|---|
| Stift | +20 % Schaden / −15 % Abklingzeit | **Zweitstift** / **Rotstift** | **Prüfungsfüller** / **Tintenklecks** | Durchschlag |
| Taschenrechner | +20 % Schaden / +15 % Radius | **Nachrechnen** / **Wurzelziehen** | **Zinseszins** / **Solarzelle** | Nachleuchten |
| Laptop | +30 % Schaden / Zone +1 s | **Virus** / **Zweiter Tab** | **Bluescreen** / **Backup** | Netzwerk-Absturz |
| Locher | +20 % Reichweite / −15 % Abklingzeit | **Tacker** / **Konfettiregen** | **Großauftrag** / **Aktenordner** | Doppellochung |
| Radiergummi | +20 % Reichweite / −15 % Abklingzeit | **Bumerang** / **Krümelspur** | **Radierschwung** / **Übereifer** | Krümel-Teilung |
| Kaffeebecher | −15 % Abklingzeit / Buff +1 s | **Espresso** / **Milchkaffee** | **Wachmacher** / **Thermobecher** | Koffeinschock |

### 2.4 Wirkungen

| Effekt | Wirkung (Startwert) |
|---|---|
| Zweitstift | Zweiter Stift auf einen anderen Gegner. Ohne zweiten Gegner nur einer, Bosse werden also nicht doppelt getroffen. |
| Rotstift | +50 % Schaden gegen Bosse. |
| Prüfungsfüller | Jeder 4. Schuss ist sicher ein Krit. |
| Tintenklecks | Getroffene verlieren 3 s lang Leben (je 0,5 s 20 % des Treffers). Stapelt nicht. |
| Nachrechnen | 0,3 s nach dem Puls ein zweiter mit 40 % Schaden. |
| Wurzelziehen | Getroffene laufen 1 s mit 70 % Tempo. |
| Zinseszins | +5 % Pulsschaden je getroffenem Gegner, höchstens +50 %. |
| Solarzelle | Ein Puls mit mindestens 3 Treffern lädt 2 Schild nach. |
| Virus | Wer in der Zone steht, nimmt je Sekunde 30 % des Waffenschadens. |
| Zweiter Tab | Zweiter Schuss mit eigener Zone auf einen anderen Gegner. |
| Bluescreen | Der Treffer hält das Ziel 0,5 s fast an. Bosse nicht. |
| Backup | In der eigenen Zone lädt der Schild 2 pro Sekunde nach. |
| Tacker | Getroffene laufen 1,5 s mit 60 % Tempo. |
| Konfettiregen | Das Konfetti bleibt 1,5 s liegen und schadet je 0,5 s mit 15 % des Treffers. |
| Großauftrag | Jede 3. Salve macht doppelten Schaden. |
| Aktenordner | Jede Salve, die trifft, lädt 3 Schild nach. |
| Bumerang | Nach dem letzten Treffer fliegt er zum Spieler zurück und trifft unterwegs erneut. |
| Krümelspur | Hinterlässt 1 s lang eine Spur, die je 0,5 s 25 % des Treffers macht. |
| Radierschwung | Jeder weitere Treffer eines Wurfs macht 15 % mehr Schaden als der vorige. |
| Übereifer | Jeder Treffer verkürzt die laufende Abklingzeit um 0,1 s. |
| Espresso | Schadensfaktor des Buffs 1,25 → 1,5, Dauer −2 s. |
| Milchkaffee | Beim Trinken 15 Leben heilen. |
| Wachmacher | Während des Buffs +10 % Krit-Chance. |
| Thermobecher | Während des Buffs 25 % weniger Schaden nehmen. |

Alle Verlangsamungen nutzen die vorhandene Schnittstelle der Gegner, an Gegner-Code ändert sich nichts. Mehrere
Bremsen addieren sich nicht, die stärkste gilt.

## 3. Waffen-Level (für Story 028)

| Waffe | Level 1 | Level 2 | Level 3 | Level 4 |
|---|---|---|---|---|
| Stift | dünnes Geschoss | größeres, schnelleres Geschoss | durchschlägt 1 Gegner | durchschlägt 2 Gegner |
| Taschenrechner (Radius) | 100 px | 115 px | 130 px | 145 px |
| Laptop (Zone) | 80 px | 100 px | 120 px | 140 px und 1 Sprung |
| Locher (Kegel) | 50° | 60° | 70° | 80° |
| Radiergummi (Treffer je Wurf) | 2 | 3 | 4 | 5 |
| Kaffeebecher (Optik) | ein Dampfschwaden | zwei | drei | drei und zweiter Ring |

Schaden und Abklingzeit je Level bleiben wie in `waffen-konzept.md`. Die Ultimates bleiben wie gebaut
(Stift: alle Gegner auf der Linie, Laptop: bis zu 3 Sprünge).

## 4. Level-Up, wenn nichts mehr zur Wahl steht

Ohne passive Upgrades gibt es pro Run höchstens 11 sinnvolle Level-Ups (2 neue Waffen, 3 Waffen mit je 3 Leveln),
mit allen Ultimates 14. Bis Woche 14 kommen etwa 22 Level-Ups.

Dann gibt es zwei Karten zur Wahl, ohne dauerhafte Werte-Boni:

- **Pause machen:** 30 Leben heilen und Schild auffüllen.
- **Nebenjob:** 10 Credits, ausgezahlt mit den Credits am Run-Ende.
