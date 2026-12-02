# Sounds für Spieler und Waffen: Bitte an Tim

Von: Philipp · Stand: 02.12.2026

Hi Tim, laut deinem Kommentar in `scripts/audio/SoundManager.cs` rufe ich die Sounds für Spieler und Waffen selbst mit `SoundManager.Play("...")` auf. Dafür fehlen noch die Dateien und die Einträge.

## Was ich von dir brauche

Die Dateien und die dazugehörigen `Eintragen(...)`-Zeilen (bei dir schon vorbereitet, aber auskommentiert):

| Name | Datei | Wann ich ihn abspiele |
|---|---|---|
| `xp` | `res://assets/sounds/player/xp.ogg` | Spieler bekommt XP (sehr häufig) |
| `level_up` | `res://assets/sounds/player/level_up.ogg` | Level-Up (das Spiel ist dann pausiert) |
| `schaden` | `res://assets/sounds/player/schaden.ogg` | Spieler wird getroffen |
| `kaffee` | `res://assets/sounds/weapons/kaffee.ogg` | noch offen, siehe unten |

## Fragen

1. **Welche Waffen sollen einen Sound bekommen?** Es gibt Stift, Taschenrechner und Laptop.
2. **Ist `kaffee` für eine bestimmte Waffe gedacht** oder nur ein Beispiel?
3. **Fehlende Sounds:** `SoundManager.Play` schreibt für einen nicht eingetragenen Namen einen Fehler in die Konsole. Ich baue die Aufrufe deshalb erst ein, wenn die Einträge da sind. Wenn ich vorher anfangen soll: Kannst du `PlayWennDa` öffentlich machen? Das überspringt fehlende Sounds still.

## Gut zu wissen

- XP und Waffen-Sounds laufen sehr oft. Bitte kurz und leise, wir hören sie am besten gemeinsam im Spiel ab.
