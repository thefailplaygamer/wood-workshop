# Technische Architektur

Stand: 8. Dezember 2026. Was hier steht, ist verbindlich, bis es hier geändert wird.

## Engine

Unity 6.3 LTS, genau `6000.3.24f1`. Diese Version wird gepinnt und nicht gewechselt.

Gründe für Unity: Host-Coop über Steam ist in dieser Engine ein gelöstes Problem, die
erfolgreichen Vertreter des Genres laufen darauf, und es gibt fertige Transports und viel
Material für genau diesen Fall. C# ist für viele Zahlen, viel UI und viel Datenhaltung die
produktivere Sprache als C++, und sie läuft auch ohne Unity (siehe Simulationskern). Beim
Asset-Angebot für Holz, Maschinen, Werkstatt und Charaktere gibt es keine echte Alternative.

Gründe für LTS: Support bis Dezember 2027. Die ebenfalls installierte `6000.6.2f1` wird für
dieses Projekt nicht benutzt, weil ein Versionswechsel mitten im Projekt regelmäßig Wochen kostet.

Render-Pipeline: URP mit Forward+. Trägt zehn Spieler und hunderte Maschinen auf Mittelklasse-
Hardware. HDRP wäre an dieser Stelle ein Performance-Grab ohne optischen Gewinn für den
gewählten Stil.

## Multiplayer

Netcode for GameObjects als Netzwerkschicht, der Host ist autoritativ und rechnet die komplette
Fabrik. Clients senden Absichten ("ich will diese Maschine bedienen"), niemals Ergebnisse.

Zwei Verbindungsarten hinter einer gemeinsamen Schnittstelle:

```
ITransport
 +- SteamTransport    Facepunch.Steamworks, Lobbycode mit acht Zeichen, Freundeseinladung,
 |                    NAT-Traversal und Relay kostenlos über Steam
 +- DirectTransport   Unity Transport, Beitritt über Adresse und Port, LAN und Testläufe
```

Das Spiel startet und speichert ohne Steam. Steamworks wird erst initialisiert, wenn jemand eine
Steam-Lobby öffnet oder betritt. Scheitert das, bleibt der Menüpunkt ausgegraut und alles andere
funktioniert weiter. Kein Code außerhalb von `SteamTransport` und der Erfolgs-Anbindung darf
Steam-Typen kennen.

Die wichtigste Entscheidung in diesem Dokument: Maschinen, Kisten, Förderbänder und Dübel sind
keine NetworkObjects. Sie sind Daten in Arrays auf dem Host und gehen als komprimierte
Delta-Pakete mit zehn Hertz über die Leitung, nur Änderungen und nur das, was in Sichtweite
liegt. NetworkObjects bekommen ausschließlich Spieler, getragene Gegenstände und fallende Bäume.
Dreihundert Maschinen mit zweitausend Dübeln als einzelne Netzwerkobjekte würde jede Engine
erschlagen, das ist der Grund, warum viele Coop-Fabrikspiele im Mehrspielermodus ruckeln.

## Simulationskern ohne Unity

Die Spiellogik ist reines C# und kennt `UnityEngine` nicht. Das ist die Grundlage für Tests,
Balancing und schnelle Iteration.

```
WoodWorkshop/                      Unity-Projekt
  Assets/_Project/
    Core/      WoodWorkshop.Core.asmdef     Items, Rezepte, Maschinen, Inventar, Wirtschaft,
                                            Tick-Simulation, Fortschritt, Spielstandmodell
    Net/       WoodWorkshop.Net.asmdef      Transports, Replikation, Lobby
    Game/      WoodWorkshop.Game.asmdef     Views, Input, Audio, Bauen
    UI/        WoodWorkshop.UI.asmdef       HUD und Menüs
    Dev/       WoodWorkshop.Dev.asmdef      Konsole, Overlays, Szenarien
    Tests/                                  NUnit gegen Core
  Assets/StreamingAssets/content/           JSON: woods, machines, recipes, upgrades, prices
  tools/balance-runner/                     dotnet-Konsolenprojekt, referenziert Core direkt
  docs/
```

Der Ordner heisst Dev und nicht Debug, weil ein Namensraum `WoodWorkshop.Debug` im ganzen
Projekt jeden Aufruf von `UnityEngine.Debug` verdecken würde.

Abhängigkeit über das Template hinaus: Newtonsoft.Json für Inhalte und Spielstände, weil es in
Unity und im balance-runner gleich funktioniert.

Tastatur und Maus laufen bis M7 über das alte `Input`, weil das ohne Asset-Datei auskommt. Die
Projekteinstellung steht auf "Both", damit der Umstieg auf das Input System später ohne Umbau
geht. Rebindbare Tasten kommen in M7.

Unity meldet dazu in den Projekteinstellungen gelb: "This project uses Input Manager, which is
marked for deprecation." Das ist genau diese Entscheidung und kein Fehler. Die Meldung
verschwindet in M7 mit dem Umstieg und bis dahin bleibt sie stehen.

Simulationstakt: feste zehn Hertz. Alles Produktive läuft in ganzzahligen Schritten und ist
deterministisch, damit `timescale 1000` dasselbe Ergebnis liefert wie Echtzeit und der
Schichtbetrieb in einem Rutsch nachgerechnet werden kann. Spielerbewegung und Minispiele laufen
framerate-abhängig und gehören nicht in diese Zone.

Der balance-runner rechnet eine komplette Kampagne über achtzig Stunden in Sekunden durch und
gibt Kostenkurve, Zeit bis Meilenstein und Engpässe als CSV aus. Ohne dieses Werkzeug lässt sich
ein Incremental-Spiel mit langsamer Progression nicht balancieren, weil niemand vierzig Stunden
spielt, um eine Zahl zu prüfen.

## Inhalte als Daten

Holzarten, Maschinen, Rezepte, Preise, Upgrades und Freischaltungen liegen als JSON in
`StreamingAssets/content/`. Beim Start werden sie geladen und geprüft: fehlende Referenzen,
unmögliche Rezepte, Kostensprünge, doppelte IDs. Fehler landen als Liste in der Konsole, nicht
als Absturz. In Entwicklungsbuilds lädt F5 die Dateien im laufenden Spiel neu.

Balancing ist damit Textarbeit und braucht weder Unity noch einen Compiler. Dieselbe Struktur
trägt später Mods: ein zusätzlicher Ordner, aus dem Inhalte geladen werden, und ein Hash über
alle Inhaltsdateien, den Host und Gäste beim Verbinden vergleichen.

## Arbeitsweise im Editor

Szenen und Prefabs entstehen so weit wie möglich aus Code. `Tools > Wood Workshop > Rebuild
Bootstrap Scene` baut die Startszene aus einem Skript neu, Maschinen-Prefabs werden aus den
JSON-Definitionen generiert, zuerst mit Platzhalter-Mesh, Collider, Snap-Punkten und Audioquelle.
Optik wird später darübergelegt. Jede Änderung bleibt so im Git-Diff lesbar, statt in einer
Binärszene zu verschwinden.

## UI

Bis M3 bleibt die Oberfläche primitiv und entsteht aus Code. Debug-Konsole und Overlays laufen
über IMGUI, weil das ohne eine einzige Asset-Datei funktioniert und sich nicht in den Weg stellt.
Richtige Menüs, Shop und Maschinenfenster kommen ab M3 mit UI Toolkit, die Politur in M7.

## Töne

Jeder Ton wird im Code als Samplefolge geschrieben, damit das Spiel ohne Binärdateien im
Repository läuft und jede Änderung im Diff steht. Liegt in `StreamingAssets/sounds` eine Datei
mit demselben Namen, gewinnt die Datei. Gelesen wird unkomprimiertes PCM wav, acht bis
zweiunddreißig Bit, von einem eigenen kleinen Leser, nicht über `UnityWebRequest`.

So lassen sich echte Aufnahmen ohne Codeänderung nachlegen, und solange keine da sind, ist das
Spiel nicht stumm.

## Spielstand

Eine Datei pro Firma, JSON mit gzip, atomar geschrieben über temporäre Datei und Umbenennen,
dazu drei rotierende Backups. Autosave alle zwei Minuten und beim Beenden. Ablage unter
`%USERPROFILE%\AppData\LocalLow\<Firma>\WoodWorkshop\Saves\`.

Jeder Spielstand trägt eine `schemaVersion`. Beim Laden laufen Migrationsschritte nacheinander
durch. Das wird ab dem ersten Tag eingebaut, sonst sind alle älteren Spielstände beim ersten
Umbau verloren. Version 2 kam mit dem Rucksack des Spielers und der Auslage des Verkaufsstands,
alte Spielstände starten dort leer und behalten ihr Lager. Ein Test lädt einen Spielstand der
Version 1 und prüft genau das.

Im Spielstand steht auch die Belegschaft: eine Liste von Spielerschlüsseln (Steam-ID oder bei
direktem Beitritt ein lokal erzeugter Schlüssel) mit Charakter, Kleidung, Statistik und Spind.
Unbekannter Schlüssel bedeutet neuer Charakter, bekannter Schlüssel bedeutet, der alte ist
wieder da.

Keine Datenbank, weil es keine Abfragen gibt, sondern nur alles laden und alles sichern. Eine
Datei ist dafür schneller und absturzsicherer. Wenn später Langzeitstatistik über Monate dazu
soll, kommt SQLite als getrennte Statistikdatei neben den Spielstand, nie als Spielstand selbst.

Spielerprofile existieren bewusst nicht global. Sie gehören zum Spielstand des Hosts.

## Steam

Die Entwicklung läuft mit AppID 480, dem öffentlichen Testspiel Spacewar. Damit funktionieren
Steam-Lobbys, Lobbycodes, Freundeseinladungen und P2P vollständig, ohne Kosten und ohne eigenen
Store-Eintrag. Jeder, der Steam installiert hat, kann mitspielen.

Weil AppID 480 von vielen Testprojekten benutzt wird, filtert die Lobby-Suche über einen eigenen
Metadaten-Schlüssel, sonst landet man in fremden Lobbys.

Die eigene AppID über Steam Direct kostet einmalig hundert Dollar und wird erst in M8 gebraucht,
wenn Store-Seite, Erfolge und Workshop dazukommen. Bis dahin entstehen keine Kosten. Wer gar
kein Steam benutzen will, nimmt den direkten Beitritt über Adresse und Port.

Facepunch.Steamworks deckt Lobby, P2P, Freundesliste und später Erfolge und Cloud ab.

## Oracle-Cloud-Server

Für das Spiel selbst nicht nötig, Steam und der direkte Beitritt erledigen das Netzwerk.
Sinnvoll ist der Server als Build-Maschine, die nachts einen Windows-Build zieht und die Tests
laufen lässt, als Quelle für einen Patchnotes-Feed im Hauptmenü, als Sammelstelle für
freiwillige Balancing-Telemetrie ("wie lange brauchen Spieler bis Akt II") und für
Playtest-Feedback aus dem Spiel heraus. Dazu Website und Presskit.

Nicht dafür: Spielserver, Spielstände, Accountsystem. Das wäre laufendes Risiko ohne Gegenwert.

## Performance

Zielhardware GTX 1060 und Ryzen 5, 1080p, 60 Bilder pro Sekunde, mit zehn Spielern und
ausgebauter Halle.

Kein Rigidbody pro Dübel. Gegenstände auf Förderbändern sind Array-Einträge und werden per
GPU-Instancing gezeichnet, ein Draw-Call für tausende Dübel. Die Maschinenlogik läuft als ein
Durchlauf über flache Arrays, nicht als `Update` pro Maschine. Bäume im Wald sind LODs und
Impostor, erst ein gefällter Baum wird ein echtes Objekt. Partikel für Staub und Späne haben ein
hartes Budget, das bei vielen Spielern automatisch sinkt. Maschinengeräusche laufen aus einem
Pool und werden nach Entfernung gekappt, sonst spielen zweihundert Loops gleichzeitig.

## Werkzeuge

Git mit Unity-`.gitignore`, große Binärdateien über Git LFS. Remote ist
`github.com/thefailplaygamer/wood-workshop`, Branch `main`.

Die Zeit im Takt liegt in Mikrosekunden als Ganzzahl. Sekunden als Fließkommazahl aufzusummieren
verliert Schritte: 600 Frames mit je einer Sechzigstelsekunde ergaben 99 statt 100 Takte, und
damit laufen zwei Maschinen je nach Bildrate auseinander.

Prüfen ohne Unity, zum Beispiel wenn keine Lizenz aktiv ist:

```
dotnet test tools/core-tests
powershell -ExecutionPolicy Bypass -File tools/compile-check.ps1
```

Das erste führt die Core-Tests aus, das zweite kompiliert alle Skripte gegen die installierten
Unity-Assemblies. Beide nutzen dieselben Quelldateien wie das Unity-Projekt, es gibt keine Kopie,
die auseinanderlaufen kann.

Tests: `dotnet test` für den Core, also Wirtschaft, Rezepte, Spielstandmigration. Unity-
Playmode-Tests nur für das, was Unity wirklich braucht.

Die Unity-Version steht in `ProjectVersion.txt` und wird nicht nebenbei angehoben. Ein
Editor-Upgrade ist eine Entscheidung mit eigenem Branch.
