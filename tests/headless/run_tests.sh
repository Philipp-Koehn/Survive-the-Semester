#!/bin/bash
# Führt alle Headless-Tests aus. Sichert vorher den lokalen Spielstand (MetaProgress)
# und stellt ihn danach wieder her, weil Testläufe Credits gutschreiben können.
# Aufruf aus dem Projektordner: bash tests/headless/run_tests.sh [Ausgabeordner]
# Nur einzelne Orte/Wochen: LOCATIONS="campus" WEEKS="3 5" SPAWN_WEEKS="5" bash tests/headless/run_tests.sh
# Läuft unter macOS, Linux und Windows (Git Bash). Pfade lassen sich per Variable setzen:
#   GODOT=/pfad/zu/godot   SAVE=/pfad/zu/meta_progress.json   bash tests/headless/run_tests.sh
OUT="${1:-/tmp/sts-tests}"
case "$(uname -s)" in
  Darwin)
    DEFAULT_GODOT="/Applications/Godot_mono.app/Contents/MacOS/Godot"
    USERDATA="$HOME/Library/Application Support/Godot/app_userdata" ;;
  MINGW*|MSYS*|CYGWIN*)
    DEFAULT_GODOT="$(command -v godot || command -v Godot || echo godot)"
    if command -v cygpath > /dev/null; then USERDATA="$(cygpath -u "$APPDATA")/Godot/app_userdata"
    else USERDATA="$APPDATA/Godot/app_userdata"; fi ;;
  *)
    DEFAULT_GODOT="$(command -v godot || command -v godot4 || echo godot)"
    USERDATA="${XDG_DATA_HOME:-$HOME/.local/share}/godot/app_userdata" ;;
esac
GODOT="${GODOT:-$DEFAULT_GODOT}"
SAVE="${SAVE:-$USERDATA/Survive The Semester/meta_progress.json}"
if ! [ -x "$GODOT" ] && ! command -v "$GODOT" > /dev/null; then
  echo "Godot nicht gefunden ($GODOT). Bitte mit GODOT=/pfad/zu/godot angeben."; exit 1
fi
echo "Godot: $GODOT"
echo "Spielstand (wird gesichert und wiederhergestellt): $SAVE"
mkdir -p "$OUT"
[ -f "$SAVE" ] && cp "$SAVE" "$OUT/meta_progress.backup.json"
# Tests laufen mit einem neutralen Spielstand (keine Upgrades), damit die Ergebnisse
# nicht vom eigenen Fortschritt abhängen. Der echte Spielstand wird am Ende wiederhergestellt.
mkdir -p "$(dirname "$SAVE")"
echo '{"Credits":0,"UnlockedStarters":[],"SelectedStarter":"","PassiveLevels":[0,0,0]}' > "$SAVE"

dotnet build > "$OUT/build.log" 2>&1 || { echo "Build fehlgeschlagen, siehe $OUT/build.log"; exit 1; }

run() { "$GODOT" --headless --path . --quit-after 40000 -s res://tests/headless/level_test.gd -- "$@" > "$OUT/$(echo "$@" | tr ' ' '_').log" 2>&1; }

# Wochen: 1 Gänge, 3 Campus, 5 Campus + Zwischenprüfung, 6 Bibliothek, 9 Mensa,
# 10 Mensa + Zwischenprüfung, 12 Hörsaal, 15 Prüfungsphase
LOCATIONS="${LOCATIONS:-gaenge campus bibliothek mensa hoersaal}"
WEEKS="${WEEKS:-1 3 5 6 9 10 12 15}"
SPAWN_WEEKS="${SPAWN_WEEKS:-1 5 6 9 12}"
for l in $LOCATIONS; do run "$l" & done
run ortswechsel &
run kurve &
run gruppe &
run ruhezone &
run durchlaufen &
run dash &
run muedigkeit &
wait
# Spielmodus und Endlos-Modus: Kurve, Start in Woche 15+, Rundenende (Semester -> Runde 2, Runde 2 -> 3)
run modus &
run modus endlos &
run endlos_kurve &
for w in 13 23; do run endlos_runde "$w" & done
for w in 15 18 22 25 50; do run endlos_start "$w" & done
wait
# Boss-Skalierung im Endlos-Modus: Professor Runde 1/2/4, Zwischenprüfung Runde 1/2/3
for r in 1 2 4; do run endlos_boss prof "$r" & done
for r in 1 2 3; do run endlos_boss zp "$r" & done
wait
# Teilung des Hausaufgabenstapels: frei, an Wand/Hindernis, nicht beim Auflösen, Wochenzählung, aus/keine Kette
for m in teilen teilen_wand teilen_aufloesen teilen_woche teilen_aus; do run "$m" & done
wait
# Boss-Hitbox und Stift: Bild gegen Hitbox, Physik, 16 Winkel, [INFO] für Philipps Fälle
for b in prof zp zpp; do run boss_treffer "$b" & done
wait
for c in kills trittbrett boss nachzuegler notbremse; do run wochenende "$c" & done
wait
for l in gaenge campus bibliothek mensa hoersaal; do run items "$l" & done
wait
for l in gaenge campus bibliothek mensa hoersaal; do run flaeche "$l" & done
wait
for l in gaenge campus bibliothek mensa hoersaal; do run spender "$l" & done
wait
for f in professor marker_betreten zwischenpruefung; do run bossort "$f" & done
run endboss &
for w in 5 10; do run zwischenpruefung "$w" & done
wait
# Hängenbleiben hinter Hindernissen: isoliert (nur das Hindernis) und im Gedränge, je 8 gleichzeitig
n=0
for v in isoliert gedraenge; do
  for c in pavillon baumgruppe hecke regalreihe saeule tisch tisch_alt muelleimer spinde sitzreihe regal_wand; do
    run haengen "$c" "$v" &
    n=$((n + 1)); [ $((n % 8)) -eq 0 ] && wait
  done
done
wait
for w in $SPAWN_WEEKS; do run spawn "$w" & done
wait
n=0
for w in $WEEKS; do
  run soak "$w" 60 &
  n=$((n + 1))
  [ $((n % 4)) -eq 0 ] && wait   # höchstens 4 Läufe gleichzeitig
done
wait

# Dauerläufe im Endlos-Modus nur mit SOAK=1 (lang): Woche 30 und 50, je 120 s
if [ "${SOAK:-0}" = "1" ]; then
  for w in 30 50; do run soak_endlos "$w" 120 & done
  wait
fi

if [ -f "$OUT/meta_progress.backup.json" ]; then cp "$OUT/meta_progress.backup.json" "$SAVE"; else rm -f "$SAVE"; fi
echo "Fertig. Logs in $OUT"
