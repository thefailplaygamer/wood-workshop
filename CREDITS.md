# Verwendetes Material

Jede Aufnahme, die mit dem Spiel ausgeliefert wird, steht hier mit Quelle, Urheber und Lizenz.
Ohne Eintrag hier kommt keine fremde Datei ins Repository.

## Töne

Die Dateien liegen in `Assets/_Project/Resources/sounds/` und werden in den Build eingebacken.
Welcher Ton wann spielt, steht in `Assets/StreamingAssets/sounds/README.md`.

| Datei | Wofür | Quelle | Urheber | Lizenz |
|---|---|---|---|---|
| `stroke.wav` | ein Sägezug von Hand | mixkit.co, "Hand saw tool on wood" | Mixkit | Mixkit Sound Effects Free License |
| `chop.wav` | Axt trifft den Baum | mixkit.co, "Hammer hit on wood" | Mixkit | Mixkit Sound Effects Free License |
| `ambient.wav` | Luft über dem Hof, drinnen gedämpft | mixkit.co, "Wind in the forest" | Mixkit | Mixkit Sound Effects Free License |
| `chisel.wav` | Beitel am Holz, als Schleife | opengameart.org/content/68-workshop-sounds | bart | CC0 1.0 |
| `work.mp3` | laufende Maschine, als Schleife | opengameart.org/content/generator-loop | YCbCr | CC0 1.0 |
| `step.ogg` | Schritt im Hof | opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud | TinyWorlds | CC0 1.0 |
| `stepfloor.ogg` | Schritt in der Halle | dieselbe Sammlung | TinyWorlds | CC0 1.0 |

Alle sieben Dateien wurden am 13. Dezember 2026 geladen.

### Was an den Aufnahmen geändert wurde

`stroke.wav` ist ein einzelner Zug aus einer Aufnahme mit vier Zügen, von 0,66 bis 1,02 Sekunden.
`chop.wav` beginnt am Anschlag, die Stille davor ist weg. `chisel.wav` ist der gleichmäßige Teil
der Aufnahme, von 0,65 bis 1,75 Sekunden, mit übergeblendetem Nahtpunkt, damit die Schleife nicht
klickt. `ambient.wav` hat denselben Übergang über 0,8 Sekunden. Die drei Töne, die im Raum stehen,
wurden auf einen Kanal gelegt, weil Stereo sich nicht orten lässt. Alle vier wav-Dateien liegen als
unkomprimiertes PCM mit 16 Bit vor, der Import im Editor macht daraus Vorbis.

### Mixkit

Die Mixkit Sound Effects Free License erlaubt Videospiele und verkaufte Projekte ausdrücklich und
verlangt keine Namensnennung. Sie erlaubt aber nicht, die Dateien für sich weiterzugeben, als
Rohmaterial oder neben dem Spiel. Deshalb liegen sie unter `Resources` und nicht in
`StreamingAssets`: dort wären sie lose Dateien im fertigen Build.

Der Lizenztext stand am 13. Dezember 2026 auf https://mixkit.co/license/ unter "Sound Effects Free
License", die Nutzungsbedingungen dazu auf https://mixkit.co/terms/ mit Stand 2. Oktober 2025.

### CC0

CC0 1.0 verlangt keine Namensnennung. Die Urheber stehen trotzdem oben, weil es sich gehört.

## Noch ohne Nachweis

In `Assets/StreamingAssets/sounds/` liegen drei Aufnahmen, deren Herkunft nicht festgehalten
wurde: `coin.wav`, `crash.wav` und `lid.wav`. Bevor das Spiel verkauft wird, müssen sie entweder
hier mit Quelle und Lizenz stehen oder ersetzt werden.
