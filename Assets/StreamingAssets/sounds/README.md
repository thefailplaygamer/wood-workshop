# Töne

Hier liegen die echten Aufnahmen. Jede Datei überschreibt den im Code geschriebenen Ton mit
demselben Namen, ohne dass etwas neu gebaut werden muss. Fehlt eine Datei, bleibt der
geschriebene Ton.

Format: wav, unkomprimiertes PCM, 8, 16, 24 oder 32 Bit, Mono oder Stereo, am besten 44100 Hz.
Alles andere wird mit einer Warnung im Log abgelehnt.

Diese Namen werden gesucht:

| Datei        | Wann                                        |
|--------------|---------------------------------------------|
| `chop.wav`   | Axt trifft den Baum                         |
| `clunk.wav`  | Fehlschlag, Werkzeug klemmt, etwas fällt hin |
| `snap.wav`   | Rohling bricht, Baum knackt                 |
| `crash.wav`  | Baum fällt                                  |
| `stroke.wav` | ein Sägezug                                 |
| `chisel.wav` | Beitel am Holz, läuft in einer Schleife      |
| `spin.wav`   | Drechselbank läuft an                       |
| `lid.wav`    | Kiste und Stand gehen auf                   |
| `coin.wav`   | Verkauf                                     |
| `tap.wav`    | etwas aufgenommen                           |

Nur Dateien ablegen, die wirklich frei nutzbar sind. CC0 ist am einfachsten, weil dann keine
Namensnennung nötig ist. Bei allem anderen gehört die Quelle und die Lizenz in `CREDITS.md`
neben diese Datei, bevor die Datei ins Repository kommt.
