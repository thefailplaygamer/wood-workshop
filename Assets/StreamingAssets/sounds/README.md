# Töne

Jeder Ton kommt aus einer von drei Quellen, und die erste, die etwas liefert, gewinnt:

1. eine wav-Datei in diesem Ordner, die jeder austauschen kann, ohne etwas neu zu bauen
2. die Aufnahme, die mit dem Spiel kommt, in `Assets/_Project/Resources/sounds/`
3. der im Code geschriebene Ton, damit das Spiel nie stumm ist

Format für diesen Ordner: wav, unkomprimiertes PCM, 8, 16, 24 oder 32 Bit, Mono oder Stereo, am
besten 44100 Hz. Alles andere wird mit einer Warnung im Log abgelehnt. Die mitgelieferten
Aufnahmen gehen auch als ogg oder mp3, weil der Editor sie beim Import umwandelt.

Diese Namen werden gesucht:

| Datei              | Wann                                         |
|--------------------|----------------------------------------------|
| `chop.wav`         | Axt trifft den Baum                          |
| `clunk.wav`        | etwas hinstellen, Bandabschnitt, Station     |
| `snap.wav`         | Rohling bricht, Baum knackt                  |
| `crash.wav`        | Baum fällt                                   |
| `stroke.wav`       | ein Sägezug                                  |
| `chisel.wav`       | Beitel am Holz, läuft in einer Schleife      |
| `spin.wav`         | Drechselbank und Schleifstein laufen an      |
| `lid.wav`          | Kiste und Stand gehen auf                    |
| `coin.wav`         | Verkauf                                      |
| `tap.wav`          | etwas aufgenommen                            |
| `step.wav`         | Schritt im Hof                               |
| `stepfloor.wav`    | Schritt in der Halle                         |
| `ambient.wav`      | die Luft über dem Hof, als Schleife          |
| `ambientroom.wav`  | die Luft in der Halle, als Schleife          |
| `work.wav`         | jede laufende Maschine, als Schleife         |
| `work_<art>.wav`   | eine Maschinenart allein, zum Beispiel `work_saw.wav` |

Für jeden Namen in der Tabelle liegt eine Aufnahme bei, nur `work_<art>` nicht.
Fehlt `ambientroom`, ist der Hallenton der Hofton hinter einem Tiefpass. Fehlt `work_<art>`, nimmt
jede Maschine `work` und läuft dabei in ihrer eigenen Tonhöhe.

Mit `ton` in der Konsole steht zu jedem Namen, woher er gerade kommt. `ton neu` lädt die Dateien
noch einmal, ohne das Spiel zu beenden.

Nur Dateien ablegen, die wirklich frei nutzbar sind. CC0 ist am einfachsten, weil dann keine
Namensnennung nötig ist. Alles andere gehört mit Quelle und Lizenz in `CREDITS.md` im
Hauptordner, bevor die Datei ins Repository kommt.
