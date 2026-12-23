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
| `snap.ogg` | Holz bricht | opengameart.org/content/75-cc0-breaking-falling-hit-sfx | rubberduck | CC0 1.0 |
| `crash.ogg` | der Baum schlägt auf | opengameart.org/content/tree-chop-fall-thud | kheetor | CC0 1.0 |
| `spin.wav` | ein Motor läuft an | opengameart.org/content/68-workshop-sounds | bart | CC0 1.0 |
| `tap.wav` | etwas aufnehmen | dieselbe Sammlung | bart | CC0 1.0 |
| `clunk.wav` | etwas hinstellen | mixkit.co, "Small wood plank pile drop" | Mixkit | Mixkit Sound Effects Free License |
| `lid.wav` | Kiste auf und zu | mixkit.co, "Creaky closing wood door" | Mixkit | Mixkit Sound Effects Free License |

Die ersten sieben Dateien wurden am 13. Dezember 2026 geladen, die sechs darunter am
20. Dezember 2026.

### Was an den Aufnahmen geändert wurde

`stroke.wav` ist ein einzelner Zug aus einer Aufnahme mit vier Zügen, von 0,66 bis 1,02 Sekunden.
`chop.wav` beginnt am Anschlag, die Stille davor ist weg. `chisel.wav` ist der gleichmäßige Teil
der Aufnahme, von 0,65 bis 1,75 Sekunden, mit übergeblendetem Nahtpunkt, damit die Schleife nicht
klickt. `ambient.wav` hat denselben Übergang über 0,8 Sekunden. Die drei Töne, die im Raum stehen,
wurden auf einen Kanal gelegt, weil Stereo sich nicht orten lässt. Alle vier wav-Dateien liegen als
unkomprimiertes PCM mit 16 Bit vor, der Import im Editor macht daraus Vorbis.

Aus der zweiten Runde ist `spin.wav` die erste Sekunde einer Bohrmaschine, also der Anlauf ohne
das Laufen danach. `tap.wav` ist der Anschlag aus einer Aufnahme mit Stille davor und danach, von
0,22 bis 0,60 Sekunden. `clunk.wav` ist der Aufprall von 0,02 bis 0,60 Sekunden, der Rest der
Aufnahme sind weitere Bretter. `lid.wav` ist von 1,45 bis 2,35 Sekunden, davor knarrt die Tür
anderthalb Sekunden, und so lange dauert kein Kistendeckel. Alle vier liegen auf einem Kanal.
`snap.ogg` und `crash.ogg` sind unverändert, sie sind als Stereo-Vorbis so kurz, dass sich ein
Eingriff nicht lohnt, und werden beim Import auf einen Kanal gelegt.

### Mixkit

Die Mixkit Sound Effects Free License erlaubt Videospiele und verkaufte Projekte ausdrücklich und
verlangt keine Namensnennung. Sie erlaubt aber nicht, die Dateien für sich weiterzugeben, als
Rohmaterial oder neben dem Spiel. Deshalb liegen sie unter `Resources` und nicht in
`StreamingAssets`: dort wären sie lose Dateien im fertigen Build.

Der Lizenztext stand am 13. Dezember 2026 auf https://mixkit.co/license/ unter "Sound Effects Free
License", die Nutzungsbedingungen dazu auf https://mixkit.co/terms/ mit Stand 2. Oktober 2025.

### CC0

CC0 1.0 verlangt keine Namensnennung. Die Urheber stehen trotzdem oben, weil es sich gehört.

## Fremder Code

In `Assets/Plugins/Steamworks/` liegt Facepunch.Steamworks 2.5.2, geladen am 23. Dezember 2026
von github.com/Facepunch/Facepunch.Steamworks aus dem Release 2.5.2. Die Bibliothek steht unter
der MIT-Lizenz, Urheber ist Facepunch Studios. Sie ist die einzige Verbindung zu Steam und wird
nur von `SteamTransport.cs` benutzt.

Daneben liegen `steam_api64.dll`, `libsteam_api.so` und `libsteam_api.dylib`. Das sind Valves
eigene Dateien aus dem Steamworks SDK, die mit der Bibliothek ausgeliefert werden. Sie dürfen
mit einem Spiel weitergegeben werden, das Steam benutzt, und sonst nichts.

| Datei | Wofür | Quelle | Urheber | Lizenz |
|---|---|---|---|---|
| `Facepunch.Steamworks.Win64.dll` | Steam unter Windows | Release 2.5.2 | Facepunch Studios | MIT |
| `Facepunch.Steamworks.Posix.dll` | Steam unter Linux und macOS | Release 2.5.2 | Facepunch Studios | MIT |
| `steam_api64.dll` | Valves Teil davon, Windows | dasselbe Release | Valve | Steamworks SDK |
| `libsteam_api.so` | Valves Teil davon, Linux | dasselbe Release | Valve | Steamworks SDK |
| `libsteam_api.dylib` | Valves Teil davon, macOS | dasselbe Release | Valve | Steamworks SDK |

## Noch ohne Nachweis

In `Assets/StreamingAssets/sounds/` liegt noch eine Aufnahme, deren Herkunft nicht festgehalten
wurde: `coin.wav`, das Geld bei Auftrag und Verkauf. Sie bleibt auf Wunsch im Spiel, weil keine
der gesuchten Alternativen so klang. `crash.wav` und `lid.wav` lagen daneben und sind durch
`crash.ogg` und `lid.wav` unter `Resources` ersetzt.

Bevor das Spiel verkauft wird, muss `coin.wav` hier mit Quelle und Lizenz stehen oder ersetzt
werden. Geprüft ist bereits, dass sie nicht aus dem RPG Sound Pack von artisticdude stammt: die
dortige Münze ist 0,60 Sekunden lang, diese 1,68.
