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

Eigene Sockets statt Netcode for GameObjects. Der Grund steht schon in den Projektregeln: die
Fabrik besteht aus Daten in Arrays und nicht aus NetworkObjects, und genau die Objektreplikation
ist das, wofür man NGO nimmt. Übrig bliebe ein Transport, zwei zusätzliche Pakete, die zur
Unity-Version passen müssen, und eine Denkweise, gegen die der Rest des Codes arbeitet. Ein
längengerahmter TCP-Strom über `System.Net.Sockets` ist weniger Code als die Anpassung und
hängt an nichts. Für Spiel über das Internet bleibt es bei Steam, dessen Relay die NAT-Frage
ohnehin löst, und der direkte Beitritt ist für LAN und Tests da.

Der Host ist autoritativ und rechnet die komplette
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
funktioniert weiter. Kein Code außerhalb von `SteamTransport` darf Steam-Typen kennen.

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
Richtige Menüs, Shop und Maschinenfenster kommen ab M3 mit UI Toolkit, die Politur in M7. Das
Hauptmenü ist vorgezogen, weil ohne es niemand ins Netz kommt, und steht ebenfalls auf IMGUI.
Es wird mit allem anderen umgezogen, die Seiten und ihre Wege bleiben.

## Das Netz

```
ITransport                 Bytes hin und her, sonst nichts
 +- TcpTransport           Adresse und Port, ein Lesefaden je Verbindung
 +- LoopbackTransport      Host und Gast in einem Prozess, mit Verzögerung und Verlust
 +- SteamTransport         Lobby und P2P über Steam

NetHost                    nimmt auf, wendet Absichten an, schickt zehnmal die Sekunde
NetClient                  schickt Platz und Wünsche, glaubt alles andere
WorldPicture               merkt sich, was die Gäste schon wissen, und schickt nur den Rest
IHostWorld / IGuestWorld   die Naht zum Spiel, ohne eine einzige Maschine zu kennen
NetGame                    die Unity-Seite, beide Enden in einer Komponente
```

Die Netzschicht kennt kein `UnityEngine` und läuft deshalb in `dotnet test` mit. Host und Gast
spielen dort über einen Loopback-Draht eine ganze Sitzung durch, inklusive Abweisen wegen
falscher Inhaltsdateien.

Wer hereinkommt, bekommt die ganze Werkstatt an der Tür: die Willkommensnachricht trägt den
vollen Zustand, Geld, Lager, Maschinen mit ihrer Einstellung, Bänder, Aufträge, Mannschaft und
die Zeichen im Raum, dazu was auf dem Boden liegt, was in den Ablagen wartet und welche Bäume
stehen. Das ist der Spielstand, den ein Gast nie als Datei bekommt. Die Protokollnummer steht auf
7, und zwei verschiedene Nummern reden nicht miteinander.

Beim Hereinkommen legt `NetGame` die eigene Firma des Gastes beiseite und sperrt das Speichern.
`NetGame.Away` sagt dem Rest des Spiels, dass gerade eine fremde Werkstatt auf dem Schirm ist.
Nach dem Abschied, egal ob gegangen, gekappt oder vom Host geschlossen, kommt die eigene Firma
zurück und der Grund steht im Hauptmenü.

Wiedererkannt wird ein Gast an einem Schlüssel, den sein Rechner einmal würfelt und in den
`PlayerPrefs` behält. Damit findet er in jeder Firma, in der er schon war, seinen Rucksack
wieder, auch unter einem anderen Namen.

Schritte und Werkstatt reisen getrennt. Die Spielerbilder gehen zwanzigmal in der Sekunde
hinaus, Positionen in Zentimetern, Winkel in einem Byte, und dürfen verloren gehen: über Steam
laufen sie unzuverlässig, denn ein verlorener Schritt ist beim nächsten vergessen, während ein
wiederholter alles dahinter aufhält. Jeder Schritt trägt die Uhr seines Absenders. Der Körper
eines Mitspielers läuft 120 Millisekunden hinter dem letzten Wort her und geht zwischen zwei
Schritten, statt zu springen.

Ein Schnappschuss kommt zehnmal in der Sekunde und sicher an. Er trägt, was sich ändert, solange
jemand arbeitet: welches Fach jeder in der Hand hat, wie weit eine Station ist, das Werkstück auf
jeder Drechselbank, angeschlagene Bäume und die Töne der anderen. Die Werkstatt selbst ist in
zwanzig Teile zerlegt (`WorldState.Part`), und `WorldPicture` schickt nur die, deren Bytes sich
geändert haben, dazu reihum einen weiteren. Damit steht ein falsches Bild nach spätestens zwanzig
Bildern wieder richtig. Eine klingelnde Kasse schickte vorher die ganze Halle an alle.

Der Autospeicher schreibt auf einem eigenen Faden. Vorher stand der Host dafür einen Moment lang
still, und mit ihm alle Gäste.

Welches Fach ein Gast gewählt hat, zählt er mit. Der Host schickt die Nummer der letzten Wahl
zurück, die er gehört hat, und erst wenn sie stimmt, gilt sein Fach. Sonst springt die Hand beim
schnellen Drehen am Mausrad zurück.

Die Minispiele rechnet jeder auf dem eigenen Rechner. Säge, Hobelbank, Drechselbank und Axt
antworten im selben Bild, in dem geklickt wird. Zum Host geht nicht das Ergebnis, sondern der
Schlag selbst: am Baum und an der Werkbank, wie weit die Marke neben dem Grünen stand
(`Aim.Pack`), an der Säge die Seite und der Abstand zum letzten Zug. Der Host spielt denselben
Schlag nach und kommt zum selben Urteil. Sein Fortschritt zählt am Ende, und weicht er ab, holt
der Gast ihn ein. Zugtempo und Pause zwischen zwei Hieben prüft der Host mit drei Zehnteln
Nachsicht, weil das Netz Nachrichten bündelt.

Bewegung entscheidet der Gast selbst, alles andere der Host. Das ist die eine Ausnahme von
"Clients senden Absichten": eine Figur, die auf die Antwort des Hosts wartet, fühlt sich kaputt
an, und beim Mitspielen unter Freunden ist das die richtige Abwägung. Jede Maschine, jeder
Gegenstand und jeder Cent bleibt beim Host.

Ein Gast benennt, was er meint, über eine feste Kennung: `sawhorse`, `lathe`, `crate`, `baum7`.
Der Host sucht sein eigenes Ding dazu, prüft die Reichweite über den Kopf des Gastkörpers und
entscheidet. Koordinaten vom Gast werden nie geglaubt.

Auf dem Host hat jeder Gast einen echten Körper mit `PlayerActor` und eigenem Rucksack. Darum
funktionieren Stationen im Netz, ohne dass eine einzige Station davon weiß: sie bekommen wie
immer den Handelnden übergeben und arbeiten mit dessen Rucksack.

Fenster und Maus gehören dem, der davor sitzt. Eine Station fragt `actor.IsLocal`, bevor sie
ein Fenster öffnet oder `Input` liest, sonst würde ein Gast am Sägebock die Maus des Hosts
benutzen.

Arbeit beginnt mit einem Druck auf die Taste und läuft weiter, bis sie noch einmal gedrückt wird,
jemand weggeht oder nichts mehr zu tun ist. `IHoldInteractable.Lasts` sagt, ob es weitergeht.

Kiste, Stand und Tafel sind `ILocalWindow`. Ein Gast öffnet sie auf dem eigenen Schirm und
bewegt darin nichts selbst, sondern schickt je Zug eine Bitte: aus welchem Behälter, aus welchem
Fach, in welchen Behälter, in welches Fach. Der Host prüft, ob der Gast überhaupt an der Kiste
steht, und führt den Zug mit denselben Regeln aus wie eine Hand vor Ort, `Transfers.Move` im
Kern. Auf dem Schirm des Gastes passiert der Zug sofort, und das nächste Bild vom Host setzt
ihn gerade, falls er nicht durchging.

Die Drechselbank ist der Sonderfall, weil sie Maus und Bild braucht. Der Host hält das
Werkstück, der Gast schickt jeden Schnitt einzeln, in Hunderttausendsteln, und macht ihn sofort
in seiner eigenen Ansicht. Beide schneiden dieselbe Folge mit denselben Zahlen, also entsteht auf
beiden Seiten dasselbe Holz. Der Host zählt die Schnitte und schickt die Zahl mit den Radien
zurück, und verglichen wird nur, wenn beide gleich weit sind. Wer am Ende welchen Dübel bekommt, steht beim Host, und
das Urteil geht als Zeile an genau diesen einen Gast.

Im Bild der Welt steht nicht eine Bank, sondern jede Bank mit einem Werkstück darin, so wie bei
den Bäumen: ein Eintrag je Bank mit ihrem Namen, nichts für eine leere. Ein Gast zeichnet nur
die Bank, an der er selbst steht, liest die Einträge der anderen aber zu Ende, weil die Bytes
des nächsten dahinter liegen. Dass irgendwo gearbeitet wird, zählt das Spiel pro Bank und nicht
als eine Flagge, sonst würde eine fertige Bank die andere für frei erklären.

Maschinen, die man kauft, stehen nicht im Spielstand, sondern folgen aus ihm. Nach dem Kauf,
beim Bauen der Welt und wenn ein Gast die Upgrades des Hosts hört, läuft dieselbe Prüfung:
besitzt die Firma die zweite Bank und steht sie noch nicht da, dann stell sie hin. Drei Wege,
ein Ergebnis.

Ob zwei Rechner dasselbe sehen, prüft ein Lauf ohne Zuschauer. `-wwScript <Datei>` spielt eine
Liste von Konsolenzeilen ab, `wait 3` wartet, `tour` spielt die ersten Minuten als Gast,
`picture` schreibt die Werkstatt in eine Zeile, `quit` beendet. Vier davon auf einem Rechner sind
ein Host und drei Gäste, und ihre Zeilen müssen gleich lauten.

Ein Test und so ein Lauf berühren nichts, was einem Spieler gehört. `GameRuntime.UnderTest` legt
die Spielstände in einen eigenen Ordner im Zwischenspeicher, lässt Einstellungen, Tasten und den
Spielerschlüssel ungespeichert und nimmt den Port 27935 statt des üblichen. Man kann also testen,
während nebenan jemand spielt.

```
WoodWorkshop.exe -batchmode -nographics -wwScript host.txt -logFile host.log
```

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

Mehrere Spielstände sind mehrere Dateien in diesem Ordner, der Dateiname ist der Name des
Stands. Es gibt keine Indexdatei, denn ein Index, der dem Ordner widerspricht, ist schlimmer als
keiner. Die Liste im Menü entsteht beim Öffnen der Seite: Ordner lesen, jede Datei anschauen,
Firmenname, Kontostand, verkaufte Dübel und Spielzeit herausnehmen, nach Änderungsdatum
sortieren. Das Datum kommt vom Dateisystem, damit das Format dafür nicht angefasst werden muss.

Ein neuer Stand sucht sich erst einen freien Namen, aus "Werkstatt" wird "Werkstatt 2". Löschen
verschiebt die Datei samt ihren Backups in den Unterordner `Papierkorb` und hängt einen
Zeitstempel an. Niemand verliert zwanzig Stunden an einen Klick daneben, und das Spiel räumt
dort nichts von allein weg.

Namen werden auf Buchstaben, Ziffern, Leerzeichen, Strich und Unterstrich beschnitten und auf
vierundzwanzig Zeichen gekürzt. Ein Name ist ein Dateiname, und ein Dateiname darf nicht auf
einen anderen Ordner zeigen.

Beim Start wird der Stand geöffnet, der zuletzt gespielt wurde. Welcher das war, steht in den
`PlayerPrefs` und nicht im Spielstand. Ist er weg, nimmt das Spiel den zuletzt geänderten.

Ein anderer Stand bedeutet eine andere Welt. Laden ersetzt deshalb die Firma und baut die
Werkstatt neu auf, wie ein neues Spiel. Sonst stünden die Bäume und die herumliegenden Bretter
aus einem fremden Spiel in der geladenen Firma.

Maschinen stehen seit Version 5 im Spielstand, mit Ort, Vierteldrehung, Inhalt beider Kisten,
dem laufenden Takt und der Laufzeit seit der letzten Wartung.

Jeder Spielstand trägt eine `schemaVersion`. Beim Laden laufen Migrationsschritte nacheinander
durch. Das wird ab dem ersten Tag eingebaut, sonst sind alle älteren Spielstände beim ersten
Umbau verloren. Version 2 kam mit dem Rucksack des Spielers und der Auslage des Verkaufsstands,
alte Spielstände starten dort leer und behalten ihr Lager. Version 3 machte aus Axt, Beitel und
Säge Gegenstände und legt sie einmalig ins Lager. Version 4 gab jedem Mann seinen eigenen
Rucksack und schob den einen Rucksack, den ein alter Spielstand hatte, zum Host. Version 5
nahm die Maschinen dazu, ein älterer Stand bekommt eine leere Halle. Version 25 nahm den Boden,
die Ablagen und die Baumstümpfe auf, die vorher nur in der Welt lagen und beim Laden weg waren.
Version 26 gab dem Holzstapel im Hof ein eigenes Lager. Stämme, die ein alter Stand in der Kiste
hat, bleiben dort liegen. Version 27 macht aus dem alten handgedrehten Dübel mit der Güte 2 einen
schlichten, überall im Spielstand. Für jeden Schritt gibt es einen Test, der einen alten Spielstand lädt
und nachsieht.

Im Spielstand steht auch die Belegschaft: eine Liste von Spielerschlüsseln (Steam-ID oder bei
direktem Beitritt ein lokal erzeugter Schlüssel) mit Namen, Rucksack und Statistik. Unbekannter
Schlüssel bedeutet neuer Charakter, bekannter Schlüssel bedeutet, der alte ist wieder da, mit
dem Werkzeug, das er beim Ausloggen dabei hatte.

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

Eine eigene AppID über Steam Direct kostet einmalig hundert Dollar und ist nicht geplant. Das
Spiel wird nicht verkauft, es läuft über die Test-App und wird über GitHub verteilt, also
entstehen keine Kosten. Wer gar kein Steam benutzen will, nimmt den direkten Beitritt über
Adresse und Port.

Die Erfolge liegen deshalb im Spielstand und nicht bei Valve. Ohne eigene AppID gäbe es dort
nichts, wohin sie gehen könnten, und ein Erfolg, der nur auf einem Rechner mit Steam zählt, wäre
in einem Spiel, das ohne Steam läuft, die Hälfte wert.

Facepunch.Steamworks deckt Lobby, P2P und Freundesliste ab.

Der Transport dafür steht in `SteamTransport.cs` und ist der einzige Ort im Projekt mit
Steam-Typen. Ohne das Symbol `WW_STEAM` kompiliert dieselbe Datei eine Fassung, die nur sagt,
dass Steam fehlt. Scharf ist sie so geworden:

1. Facepunch.Steamworks liegt in `Assets/Plugins/Steamworks/`, dazu Valves eigene Dateien
2. `steam_appid.txt` mit `480` liegt im Projektverzeichnis und ist nicht im Repository, weil es
   zu jedem Rechner gehört und nicht zum Projekt
3. `WW_STEAM` steht in den Scripting Define Symbols für Standalone

Damit ist der Zweig scharf und wird mitkompiliert. Geprüft ist er auch: eine Lobby ging auf, gab
ihren Code und ihre Nummer her und ging wieder zu, und die Freundesliste ließ sich lesen. Was
noch aussteht, ist ein Spiel zu zweit über Steam, dafür braucht es einen zweiten Rechner.

Danach geht `net host steam` und gibt einen achtstelligen Code aus, den der Gast mit
`net join <code>` eingibt. Beitreten sucht die Lobby über `LobbyList.WithKeyValue`, die Pakete
laufen über `SteamNetworking`. Valve nennt diese P2P-Schnittstelle veraltet zugunsten von
`SteamNetworkingSockets`. Wenn das eines Tages bricht, bricht es in dieser einen Datei.

Ohne Code geht es auch. Der Gastgeber öffnet mit "Freunde einladen" das Steam-Fenster und fragt
seine Freunde direkt, und wer im Beitrittsmenü steht, sieht die Freunde, die gerade eine
Werkstatt offen haben, und geht mit einem Klick hin. Dahinter steht `SteamFriendly` in derselben
Datei: es hält den Steam-Client offen, hört auf `OnGameLobbyJoinRequested` und liest beim Start
`+connect_lobby` aus der Kommandozeile, damit auch eine Einladung bei geschlossenem Spiel
ankommt. Ein Beitrittsziel der Form `steam:<Lobbynummer>` geht durch dieselbe Tür wie ein Code.
Der Rest des Spiels kennt davon nur `OpenWorkshop`, einen Namen und eine Zahl.

Ein Rechner ohne Steam-Client ist davon nicht betroffen: `SteamClient.Init` scheitert, der
Transport sagt es in einer Zeile, und das Spiel läuft weiter. Der Test dazu prüft beide Fälle
und öffnet dabei keine Lobby, weil ein Testlauf keine Werkstatt in Valves Testspiel stellen soll.

## Menü und Einstellungen

Das Menü ist keine eigene Szene. Die Welt wird gebaut wie immer, das Menü stellt sich davor,
parkt die Kamera in der Dachecke und hält den Spieler über `InputGate` fest. Das kostet eine
Zeile beim Start und spart das Laden einer zweiten Szene samt allem, was dabei schiefgehen
kann.

Ob der Titel oben ist, steht in `GameFlow` und nicht im Menü. Dadurch kommt ein Test mit
`GameFlow.Begin()` an der Oberfläche vorbei, ohne sie zu kennen, und die Konsole öffnet eine
Seite über `GameFlow.OpenPage` statt über einen Verweis auf die UI.

Die Pause hält die Werkstatt nicht an. Ein Gast kann den Host nicht anhalten, also hält auch der
Host nichts an, wenn er Escape drückt. Was läuft, läuft weiter, und das ist der Preis für Coop
ohne Sonderfälle.

Lautstärke, Mausgeschwindigkeit und der eigene Name liegen in `PlayerPrefs` und nicht im
Spielstand. Der Spielstand gehört der Firma und wandert zwischen Spielern, die Lautstärke gehört
dem Rechner. Töne sind in Werkzeuge und Hinweise geteilt, weil die Säge das ist, was ein
Gespräch übertönt, und die Kasse nicht.

Ein neues Spiel ersetzt erst die Firma und baut danach die Welt neu, in dieser Reihenfolge,
damit der neue Spieler die neue Belegschaft bekommt. Abgerissen wird mit `DestroyImmediate`:
zwei Werkstätten in einem Bild wären zwei Spieler, zwei von jeder Station und eine Kamera, die
niemandem gehört. Statische Verweise auf Fenster und Werkbank werden davor geleert, Unity
räumt nur die Verweise auf zerstörte Objekte selbst auf, nicht die Flaggen daneben.

Der alte Stand wird vor dem Zurücksetzen nach `company_01.save.vorher` kopiert. Die rotierenden
Sicherungen `.bak1` bis `.bak3` sind nach drei Autospeichern aufgebraucht, diese Datei nicht.

Die Knöpfe heißen, was sie tun. Der Witz steht in den Zeilen darunter, nie auf dem Knopf, weil
niemand raten soll, was "Gesellen rufen" mit Hosten zu tun hat.

## Maschinen

Jede Maschine ist ein Eintrag in einer Liste, die in einem Durchlauf getaktet wird. Keine
Maschine hat ein eigenes `Update`, kein Dübel ist ein Objekt mit Physik, und das Ganze liegt im
Kern ohne Unity, damit sich an den Zahlen schrauben lässt, ohne das Spiel zu starten.

Die Reihenfolge in der Liste entscheidet alles, was in einer Reihenfolge entschieden werden
muss: wer das letzte Watt bekommt und wer das letzte freie Fach. Zwei Rechner kommen damit zum
selben Ergebnis, ohne sich darüber abzustimmen.

Ein Takt ist ein Zehntel einer Sekunde, und die Dauer eines Durchlaufs steht als ganze Zahl von
Takten fest, sobald er anfängt. Harte Hölzer dauern länger, mit demselben Faktor, den auch die
Handarbeit benutzt. Das Holz des Werkstücks wandert mit: was aus Buche hineingeht, kommt aus
Buche heraus, und zwei Hölzer in einem Dübel gibt es nicht.

Fertige Arbeit, die nicht in die Kiste passt, wird nicht weggeworfen. Der Durchlauf bleibt
fertig stehen und die Maschine wartet, bis jemand die Kiste leert. Angefangen wird ein Durchlauf
nur, wenn alle Teile da sind, und abgeliefert wird nur, wenn die ganze Ladung Platz hat.

Eine halbautomatische Maschine läuft, solange jemand daneben steht. Das Spiel setzt dafür ein
Häkchen pro Maschine, der Kern fragt es nur ab. Erst der Vollautomat läuft allein, und damit ist
diese Grenze eine Zeile und kein Sonderfall.

Strom ist eine Grenze und keine Kurve: reicht der Anschluss nicht, bleibt die Maschine stehen,
die in der Liste zu spät kommt. Verschleiß zählt Laufzeit und nicht Standzeit. Nach den
Laufstunden aus den Inhaltsdaten will die Maschine Wartung und produziert bis dahin nichts mehr.

Eine Maschine, die nichts zu tun hat, zieht keinen Strom und sagt auch nicht, dass ihr jemand
fehlt. Sie sagt, dass sie Holz braucht. Die Reihenfolge der Prüfungen ist genau deshalb so
gewählt: zuerst Verschleiß, dann ob überhaupt etwas zu tun ist, dann die Hand daneben, dann der
Strom. Die Antwort, die der Spieler liest, soll die sein, die weiterhilft.

Ein Gitter gibt es nicht. Eine Maschine kennt ihre Position und ihre Vierteldrehung, und ob sie
irgendwo hinpasst, entscheidet sich über die Grundflächen aus den Inhaltsdaten. Beim Laden wird
nichts geprüft: ein Spielstand ist eine Tatsache und kein Vorschlag, und eine Halle, die anders
lädt als sie verlassen wurde, wäre schlimmer als eine, die eine später geschriebene Regel bricht.

Möbel sind keine Maschinen. Werkbank, Sägebock, Drechselbank, Kiste und Verkaufsstand stehen
nicht im Spielstand, sondern werden beim Bauen der Welt als belegte Flächen angemeldet. Darum
landet eine gekaufte Maschine nie in der Werkbank, und darum muss die Liste beim Neubauen der
Welt gelöscht werden.

Wo eine Maschine stehen darf, also innerhalb der Mauern oder im Hof, entscheidet das Spiel und
nicht der Kern. Der Kern weiß nichts über Wände, und wie groß die Halle ist, ist eine Frage an
diese Welt und nicht an die Regeln der Produktion.

Eine Maschine wird nicht hingezaubert. Gekauft wird sie in den Hof geliefert, von dort trägt sie
jemand mit F hin, dreht sie mit R und stellt sie mit E ab. Grün heißt, sie darf da stehen. Beim
Gast läuft dasselbe lokal, der Wunsch geht aber als Absicht an den Gastgeber, und der prüft den
Abstand und die Fläche noch einmal, bevor er sie wirklich verschiebt.

## Meisterbrief

Ein Meisterbrief ist ein Eintrag in `upgrades.json` mit `"Kind": "perk"` und einem `MinReputation`.
Gekauft wird er mit Geld wie alles andere, nur eben nicht vor dem Ruf, und die Sperre liegt in
`TryBuyUpgrade`, nicht in der Oberfläche.

Die Wirkung läuft über dieselben Multiplikatoren wie die Werkzeuge: `setup_time` beim Umrüsten,
`mistake` bei den Leuten, `order_pay` beim Ausschreiben eines Auftrags, `ramp_cut` an der Rampe.
Die Fabrik kennt die Firma nicht, deshalb setzt `Fitting()` ihr `SetupFactor`, so wie es ihr auch
sagt, wohin die Späne gehen.

## Rampe

Die Rampe ist ein Kauf, kein Gegenstand, und wird wie Regale und Scheune beim Kauf in die Welt
gebaut. Ihr Platz ist eine eigene Inventarliste, kein Lager: was darauf liegt, ist verkauft und
innerhalb von Sekunden weg. Ein Stück alle drei Takte, damit eine Linie, die mehr schafft, sich
sichtbar auf der Rampe stapelt.

Bezahlt wird mit 86 Prozent des Marktpreises. Weniger als der Stand, und das ist der ganze Punkt:
der Stand lohnt die Zeit, die Rampe lohnt die Linie. Was über die Rampe geht, drückt den Preis
genauso wie ein Verkauf am Stand.

Ein Band darf auf der Rampe enden, `WorldEnds` kennt sie neben Kiste und Stand. In der Nacht
verlädt die Schicht weiter. Spielstand Version 15.

## Preise

Der Preis einer Ware ist der Grundwert mal Holz mal Güte, und darüber liegt der Markt. Der Markt
hat zwei Teile. Die Laune kommt aus Takt und Name, zwischen 82 und 124 Prozent, und steht zwei
Stunden Spielzeit lang. Das Zweite ist selbstverschuldet: was der Handel gerade abgenommen hat,
zieht den Preis dieser einen Größe herunter, zwölftausend Dübel halbieren ihn, und jede Runde
fällt die
Menge um die Hälfte, bis sie weg ist. Unter 45 Prozent geht nichts.

Gerundet wird einmal am Ende, damit hundert Stück hundertmal eins wert sind.

Die Laune braucht keinen Spielstand und keine Leitung: sie kommt aus der Uhr, die beide Seiten
haben. Übertragen und gespeichert werden nur die Mengen, die der Handel abgenommen hat.
Aufträge rechnen weiter mit dem Grundwert, denn ein angenommener Auftrag ist ein Preis, der schon
zugesagt wurde. Spielstand Version 14.

## Leute

Was eine Hand kostet und wie oft sie etwas verschneidet, steht in `crew.json`. Angestellt wird am
Brett im Hof, an eine Maschine gestellt wird sie im Fenster der Maschine selbst, denn dort ist
klar, um welche es geht.

Wer an einer Maschine steht, zählt als die Hand, auf die eine halbautomatische Maschine wartet,
holt sich zwei Durchläufe Material aus der Kiste und bringt zurück, was herauskommt. Das Feld
`Helper` an der Maschine wird jeden Takt neu gesetzt und am Ende des Takts gelöscht, sonst würde
eine Maschine an einer Hand weiterlaufen, die längst gegangen ist.

Gelaufen wird wirklich. `Walk` legt ein Gitter aus halben Metern über Halle und Hof, stanzt die
Stellflächen der Maschinen heraus und sucht mit A-Stern den kürzesten Weg. Das Gitter wird nur
dann neu gebaut, wenn eine Maschine dazukommt, umgestellt oder abgebaut wird, und dafür zählt
`Factory.Layout`. Gleicher Boden, gleiche Frage, gleicher Weg: Host und Gast dürfen niemanden
unterschiedlich laufen lassen.

Der Platz an einer Maschine ist die offene Zelle daneben, denn die Maschine selbst füllt ihre
Zellen. Angekommen ist angekommen, nicht "nah genug": der Weg endet genau auf diesem Platz.

Der Ablauf ist eine Runde. An der Maschine stehen, solange sie laufen kann. Reicht es nicht mehr
für einen Durchlauf, zur Kiste laufen, eine Tracht holen, zurücklaufen, einlegen. Stämme holt er
vom Stapel im Hof, wenn dort welche liegen. Was herauskommt,
wird erst mitgenommen, wenn es eine Fuhre wert ist oder die Maschine wegen voller Kiste steht.
Wer unterwegs ist, hält nichts am Laufen, und genau deshalb ist eine Maschine am Band mehr wert
als eine Maschine an einem Menschen.

Welches Holz er greift, ist das, wovon die Kiste am meisten hat, damit eine Linie auf einem Holz
bleibt und die Umrüstzeit nicht zweimal in der Stunde anfällt. Was jemand in den Armen hat,
gehört der Firma: wer geht oder gekündigt wird, legt es in die Kiste.

Der Stapel im Hof ist `CompanyState.Pile`, ein Lager wie die Kiste, aber eines, das nur Stämme
nimmt (`Inventory.Only`). Was dort liegt, zeichnet `LogPile` Stamm für Stamm mit der Rinde seiner
Holzart.

Die Körper sind Kisten, gebaut in `Figure`, bewegt von einem einzigen `Update` in `Crewmates`.
Beine und Arme werden um einen Winkel gedreht, der aus den gelaufenen Metern kommt, nicht aus der
Bildrate, und es gibt kein Animationssystem dahinter. Augen, Nase und Mund sind Quader am Kopf und
drehen sich mit ihm.

Wer etwas trägt, trägt es vor der Brust: `Figures.Grip` rechnet aus der Größe des Stücks, wie weit
weg es liegen muss, und Langes liegt quer über beiden Unterarmen. `People` kennt alle Körper in der
Welt. Man geht um andere herum statt durch sie, und das eigene Stück weicht zurück, wenn jemand
davorsteht.

Lohn ist stündlich fällig, auch für eine Stunde Herumstehen, und auch während der Schicht in der
Nacht. Ist kein Geld da, geht derjenige, und `Unpaid` zählt mit, damit es nicht lautlos passiert.
Was verschnitten wird, kommt aus dem eigenen Zähler der Hand und nicht aus Zufall: derselbe
Durchlauf verschneidet dieselben Stücke. Spielstand Version 13.

## Was der Handel zahlt

Jede Zahl, die einen Preis bildet, steht in `market.json`: die Güte-Faktoren für Ausschuss,
geschliffen, geriffelt und gewachst, der Rahmen, in dem die Tageslaune schwankt, die Menge bis
zur Halbierung und der Boden darunter, der Abschlag der Rampe, der Aufschlag des Holzhandels und
wie viele Stämme eine Lieferung bringt. Vorher standen sie als Konstanten in `Pricing`,
`Market` und `Shipping`, und damit an der einen Stelle, an der sich Preise nicht ändern
lassen, ohne neu zu übersetzen.

Der Prüfer sieht die Datei durch: ein Boden über dem unteren Rand der Laune würde nie greifen,
eine Güte, die weniger zahlt als die darunter, würde die Kette umdrehen, und ein Aufschlag unter
eins würde gekauftes Holz billiger machen als geholtes.

Ohne Datei gelten die Zahlen aus `MarketDef`, damit Tests und Werkzeuge ohne Inhaltsordner
dieselben Preise rechnen wie das Spiel.

## Aufträge

Die Tafel hängt neben der Tür. Welche Arten von Auftrag es gibt, steht in `orders.json`: Ware,
Güte, kleinste Menge und Spanne, Frist in Spielstunden, Zuschlag auf den Standpreis, Ruf, und ab
welchem Ruf die Art überhaupt angeboten wird. Ein Angebot auf der Tafel ist dann ausgeschrieben
und keine Verweisung auf die Art, denn ein angenommener Auftrag muss bleiben, was er war, auch
wenn die Inhaltsdaten sich ändern.

Gezogen wird aus einer Zahl, die aus dem Takt kommt, nicht aus dem Zufall der Maschine. Host und
Spielstand müssen dieselbe Tafel schreiben, sonst wäre Laden ein neuer Würfelwurf. Gefragt wird
nur nach Holz, das die Firma verarbeiten darf, also nie nach Teak ohne Forstrecht.

Unter jedem Auftrag steht, woraus die Ware entsteht und an welcher Station. Das liest `Origin` aus
den Rezepten ab: zuerst von Hand, dann die einfachste eigene Maschine, dann die einfachste, die es
gibt.

Solange das Spiel zu ist, steht die Frist. Beim Laden rücken alle Termine um die verpasste Zeit
weiter, denn liefern konnte in der Zwischenzeit niemand.

Eine versäumte Frist kostet den Ruf, den der Auftrag gebracht hätte. Ein Angebot, das niemand
genommen hat, kostet nichts: es war kein Versprechen. Abgeliefert wird vollständig aus der Kiste,
halb ist keine Lieferung.

Die Tafel gehört dem Host. Ein Gast sieht sie im Bild und schickt zwei Absichten, mit Marke
davor: annehmen und abliefern. Spielstand Version 12.

## Schicht

Beim Laden steht im Spielstand, wann er geschrieben wurde, in Sekunden seit 1970 in UTC.
`Shift.Run` nimmt die Zeit seit damals, kappt sie bei acht Stunden und läuft dieselbe Schleife,
die eine normale Sekunde läuft: Maschinen, dann Transport, Takt für Takt. Ein anderer Weg wäre
ein anderes Spiel.

Was keine Hand hat, steht. Ein Halbautomat ohne jemanden daneben meldet `NoHand`, genau wie im
laufenden Spiel, und deshalb zahlt eine Nacht nur das aus, was wirklich allein läuft. Die Uhr
läuft mit, sonst würde Nachwachsen über Nacht stehen, während die Produktion läuft.

Ein Spielstand ohne Zeitstempel bekommt keine Schicht. Stunden zu verschenken, auf die niemand
gewartet hat, wäre ein Geschenk und kein Ergebnis. Gezählt wird vorher und nachher, was in
Maschinen, auf Bändern und in der Kiste liegt, damit die Zeile, die der Spieler liest, eine
echte Zahl ist.

## Wald

Ein Sektor ist ein Ring um den Hof, beschrieben in `sectors.json`: innerer Rand, äußerer Rand,
Anzahl Bäume, die Holzarten, und das Recht, das ihn freigibt. Welche Art wo wächst, entscheidet
niemand im Code. Die Ringe liegen lückenlos hintereinander, und genau einer gehört dir von
Anfang an.

Ohne Recht steht der Baum da und bleibt stehen. `FellableTree.Mine` fragt das Recht des Sektors,
der Hinweis sagt, wessen Wald das ist, und ein Hieb passiert nicht. Wer ein Recht kauft, darf die
Holzarten dieses Sektors auch verarbeiten: die Liste der bekannten Arten kommt in
`CompanyState.Fitting` aus den Rechten und wird nie von Hand gepflegt.

Nachwachsen bleibt beim Grove. Ein Setzling merkt sich seinen Sektor, damit auf einem
Eichenstumpf wieder eine Eiche steht.

Holzzukauf ist `Pricing.Delivery`: fünf Stämme zum Sechsfachen ihres Werts. Teuer bleibt
hier Absicht, denn wer in den Wald geht, soll immer besser dastehen.

## Umrüsten

Eine Maschine steht für ein Rezept, ein Holz und eine Güte eingerichtet. Kommt ein Durchgang,
der in einem der drei abweicht, läuft zuerst die Umrüstzeit aus den Inhaltsdaten ab. Umrüsten
ist Arbeit, es macht nur nichts: die Maschine sagt, wie viele Sekunden noch, die Lampe wird gelb,
und erst danach zählt der erste Takt des Durchgangs.

Null Sekunden heißt, dass es kein Umrüsten gibt, und das ist für eine Bandsäge richtig. Für die
Riffelpresse sind es zwölf. Weil auch ein Holzwechsel zählt, kostet eine Linie, die gemischt
gefüttert wird, sichtbar Zeit, und genau dafür gibt es den Sortierer.

Was die Maschine eingerichtet ist, steht im Spielstand, Version 10. Eine Maschine von vorher
steht für das eingerichtet, was sie gerade lief, damit der erste Durchgang nach dem Laden nichts
zusätzlich kostet.

## Größen

Eine Größe ist ein Eintrag in `sizes.json`: Durchmesser, Länge, ein Zeitfaktor, wie viel
Sägemehl danebenfällt und ab welcher Automatikstufe sie überhaupt geht. Die Ware selbst heißt
`dowel_8x40`, trägt `Family` und `Size` und steht damit in zwei Reihen gleichzeitig: alle
Dübel und alle 8x40. Eine neue Größe ist eine Zeile JSON und dreimal zwei Waren, kein Code.

Die Rezepte nennen weiter `dowel_8x40`. Beim Durchgang setzt `Factory.InSize` die Ware ein, auf
die die Maschine eingestellt ist, und `Factory.Length` multipliziert den Zeitfaktor dazu. Wer
nichts umstellt, bekommt genau das, was im Rezept steht, und alles Alte läuft weiter.

Dicke Dübel fressen Holz. `Take` und `Give` sagen je Größe, wie viele Rohlinge hineingehen und
wie viele Dübel herauskommen: ein 6x30 kommt zu zweit aus einem Rohling, die dicksten brauchen
mehrere. Ohne Eintrag steht beides auf eins.

Wer zählt, zählt über die Familie. `ContentDatabase.IsFamily` beantwortet "ist das ein Dübel",
und sowohl der Verkauf als auch die Aufträge und die Statistik fragen dort, damit eine neue
Größe vom ersten Tag an mitzählt.

Was eine Maschine eingestellt ist, steht im Spielstand, Version 24, und geht mit dem
Schnappschuss an jeden Gast. Eine Maschine aus einem älteren Stand steht auf nichts eingestellt
und dreht damit das, was ihr Rezept sagt.

## Zeichen im Raum

`Marks` im Kern hält die Pfosten, die jemand hinstellt: Art, wer, Ort, Stockwerk und der Tick,
an dem er wieder verschwindet. Die Arten stehen in `marks.json` mit Farbe und Minuten. Vier je
Person, vierzig in der Werkstatt, der fünfte schiebt den ältesten weg.

Gespeichert wird nichts davon. Der Host hält sie, schickt sie mit der Welt, und ein Gast
übernimmt sie, ohne selbst etwas zu entscheiden. Eine Absicht `Mark` trägt nur den Ort in
Zentimetern, die Höhe nimmt der Host von der Figur, die er für diesen Gast führt.

## Zu zweit tragen

Jeder Mannschaftseintrag hat eine Zahl `Helpers`: wie viele andere in Reichweite stehen. Der
Host zählt sie einmal je Takt aus den Figurenplätzen und den Gesellen und schreibt sie in den
Kern, denn wo jemand steht, ist eine Frage an die Welt. `LimitFor` verdoppelt das Traggewicht,
sobald die Zahl über null liegt.

Damit ist die Regel an einer Stelle und nirgendwo sonst. Der Rucksack, die Kiste, das Holzlager
und die Rampe rechnen alle mit demselben Traggewicht und wissen nichts davon, dass jemand mit
anfasst.

## Güteklassen in Rezepten

Ein Teil eines Rezepts kann eine Güte tragen, ausgeschrieben: "Sanded", "Fluted", "Waxed",
"Scrap". Weggelassen heißt es das schlichte Ding, und das ist ein Rundling oder ein Rohling
immer. Am Eingang ist die Güte eine Forderung: der Schleifer nimmt den rohen Dübel und lässt den
gewachsten liegen, denn einen gewachsten Dübel zu schleifen ist Beschädigung.

Der schlichte Dübel heißt im Code `Quality.None`, egal ob er von der Drechselbank oder aus einer
Maschine kommt. Bis Version 26 gab es dafür zwei Werte. Sie hießen im Spiel gleich, stapelten sich
aber nicht, und kein Schleifer nahm den von Hand gedrehten. Ob ein Stück in ein Rezept passt, sagt
`ItemAmount.Fits`, und was eine Werkbank daraus macht, `ContentDatabase.AtBench`.

Zwei Wörter bedeuten etwas anderes. "Any" am Eingang nimmt, welche Güte dort liegt, und die
Maschine merkt sie sich für den Durchgang. "Keep" am Ausgang gibt genau diese Güte zurück. So
behält ein Bündel aus gewachsten Dübeln seine Güte, ohne dass es für jede Güte ein eigenes
Rezept braucht, und dieselbe Bündelmaschine macht aus einer Kiste ein rohes und ein gewachstes
Bündel.

`Factory.KeyOf` ist die einzige Stelle, die aus einem Rezeptteil einen Schlüssel macht. Die Frage
vor dem Durchgang und die Übergabe danach gehen beide dort durch und können deshalb nicht
verschieden antworten. Der Durchgang merkt sich seine Güte in `Machine.Grade`, neben dem Holz,
und das steht im Spielstand, Version 9.

Die Prüfung der Inhaltsdaten rechnet die Güte mit. Ausschuss ist ein Drittel wert, gewachst
doppelt, und ein Schritt, der Ausschuss nimmt und etwas Ganzes zurückgibt, ist genau der
Schritt, den es geben soll.

## Späne und Platz

Die Absauganlage ist ein Ziel und keine Regel: `Factory.Dust` zeigt auf eine Kiste oder auf
nichts. Zeigt sie auf eine Kiste, geht alles dorthin, was in den Inhaltsdaten als absaugbar
steht, und braucht kein Fach in der Maschine. Das sind die Späne, nicht die Abschnitte: ein
Abschnitt ist ein Stück Holz und gehört in die Kiste wie alles andere.

Gefragt wird vorher. `Fits` zählt den Platz am anderen Ende mit, zwei absaugbare Dinge in einem
Rezept teilen sich diesen Platz, und eine volle Kiste hält die Maschine an, statt die Späne ins
Nichts zu pressen.

Die Kiste wächst mit den Regalen. `Inventory.Grow` wird nur größer, denn kleiner müsste etwas
wegwerfen, und das tut in dieser Werkstatt nichts. Gesetzt wird beides in
`CompanyState.Fitting`: nach jedem Kauf, nach dem Laden und nachdem der Gast gehört hat, was die
Firma besitzt. Drei Wege, eine Antwort. Der Gast hört die Käufe deshalb vor der Kiste, sonst
käme der letzte Stapel in ein Regal, das noch nicht steht.

## Räume

Wo etwas stehen darf, entscheidet das Spiel und nicht der Kern. `Machines.Inside` prüft
Rechtecke: Halle, Hof, und die Scheune, sobald sie gekauft ist. Die Scheune steht hinter der
Nordwand, fünf Meter tief, und die Wand verliert dabei ihre Mitte und behält zwei Stücke und
einen Sturz.

In den zwei Metern der Tür sind Halle, Öffnung und Scheune ein Rechteck, deshalb darf ein langes
Band quer in der Tür stehen. Breiter als die Öffnung darf nichts dort stehen, und das ist die
Wand, die ihre Arbeit macht.

Gebaut wird die Scheune in `WorldBuilder.FitInto`, am gleichen Ort wie die zweite Drechselbank.
Der Kauf, der Spielstand und der Gast kommen alle dort vorbei, also baut keiner von ihnen eine
zweite.

## Schliff

Werkzeug wird stumpf. Der Schliff ist eine Zahl von null bis eins, eine je Art und nicht je
Stück: eine Werkstatt hat eine Axt in Gebrauch, und eine Zahl pro Stück bräuchte einen Platz in
jedem Stapel und in jedem Fach des Spielstands.

Der Bonus läuft gleichmäßig mit: eine halb stumpfe Axt gibt die Hälfte des Aufschlags, eine
ganz stumpfe gibt so viel wie keine. Damit ist ein gekaufter Vorteil etwas, das man behalten
muss, und kein Haken, den man einmal setzt.

Abgenutzt wird von der Arbeit und nicht von der Zeit. Jeder Hieb, jedes Stück an der Werkbank
und jeder Zentimeter am Beitel nehmen etwas mit, multipliziert mit der Härte des Holzes. Wie
viel, steht in den Inhaltsdaten; was dort keine Zahl hat, wird nie stumpf, und das ist für den
Handwagen richtig.

Zurück kommt der Schliff am Schleifstein neben der Tür. Ein Druck beginnt, geschliffen
wird, was in der Hand liegt, und der Schleifbock aus dem Katalog verdoppelt das Tempo. Nichts
davon läuft von allein, denn eine stumpfe Axt soll ein Grund sein, dorthin zu gehen.

Der Schliff steht im Spielstand, Version 8. Ein Spielstand von vorher hat keine Einträge, und
das heißt: alles neu und scharf.

## Sprachen

Englisch ist die Grundlage. Jeder Schlüssel steht auf Englisch in `content/lang/en.json`, jede
weitere Sprache ist eine Tabelle darüber, und ein fehlendes Wort zeigt den englischen Text. Ein
Schlüssel, den es nirgends gibt, zeigt sich selbst, denn ein Knopf mit der Aufschrift
`menu.start` ist ein Fehler, den man sieht.

Im Code steht kein Satz für den Spieler. `Lang.T("menu.start")` holt das Wort,
`Lang.T("hud.store", teile)` füllt die Lücken, und die Lücken sind numeriert, damit eine
Übersetzung sie umstellen kann. Deutsch klebt Holz und Gegenstand zusammen, Englisch setzt ein
Leerzeichen dazwischen: auch das ist ein Wort in der Tabelle und keine Regel im Code.

Inhaltsdaten bringen ihren englischen Namen mit. Eine Übersetzung gewinnt, wenn sie einen hat,
sonst steht der Name aus der JSON-Datei da. Auf Englisch gilt also die Datei, und wer dort ein
Wort ändert, ändert es auch in `en.json`. Darum braucht eine neue Maschine keinen Eintrag in
zwei Dateien, um sichtbar zu sein, aber einen, um deutsch zu heißen.

Vier Tests halten das zusammen: jede Sprache kennt jedes Wort, die Lücken passen zusammen, jeder
Inhalt mit Namen hat auch ein deutsches Wort, und Datei und englische Tabelle sagen dasselbe. In der Konsole listet `language keys`, was
in der laufenden Sprache fehlt.

Die Sprache gehört zum Rechner und nicht zur Firma. Sie steht in den Einstellungen neben
Lautstärke und Mausgeschwindigkeit, nicht im Spielstand, denn ein Spielstand wandert zwischen
Mitspielern.

## Transport

Ein Förderband ist dieselbe Art Ding wie eine Maschine: ein Eintrag in einer Liste, getaktet in
einem Durchlauf, ohne eigenes `Update` und ohne Physik. Was oben liegt, sind Pakete mit Fach,
Holz, Menge und Platznummer.

Bewegt wird in ganzen Fächern. Jeder Abschnitt sammelt pro Takt Tausendstel eines Fachs aus den
Inhaltsdaten, und sobald tausend zusammen sind, rückt die Ladung ein Fach vor. Damit hängt kein
Transport an der Bildrate, und vier Takte auf einmal sind dasselbe wie viermal ein Takt.

Vorgerückt wird von vorne nach hinten. Das vorderste Paket geht zuerst, sonst würde ein Paket in
einem Takt zweimal fahren. Was vom Ende abgeht, landet in dieser Reihenfolge: nächster
Abschnitt, Eingangskiste einer Maschine, Kiste oder Verkaufsstand, Boden. Ein Band, das nirgends
endet, verliert also wirklich die Ware auf den Boden, und dieser Fehler ist sichtbar statt
stillschweigend behoben.

Gezogen wird nur aus Maschinen. Ein Abschnitt, der mit seinem Anfang an einer Ausgangskiste
liegt, holt sich die fertige Arbeit von selbst. Aus einer Kiste zieht er nichts: wer eine Kiste
leeren will, legt dafür auf, sonst würde sich jedes Band stillschweigend am Lager bedienen.

Ein Paket, das gerade übergeben wurde, wartet den Rest des Takts ab. Ohne diese Zeile wäre eine
Naht zwischen zwei Abschnitten eine Abkürzung, und zwei kurze Bänder wären schneller als ein
langes.

Die Stufen kommen aus den Inhaltsdaten und nicht aus dem Code. Die Rutsche braucht Gefälle, also
einen tieferen Abschnitt davor; das Kurbelband braucht jemanden, der die Taste hält; das
Motorband braucht Strom. Strom wird getrennt gezählt, Maschinen und Bänder, damit die Frage
"wieviel ist noch übrig" nicht davon abhängt, wer in diesem Takt zuerst lief.

Abschnitte liegen auf einer Höhe, in Schritten von zwanzig Zentimetern. Zwei Abschnitte, die
mehr als fünfunddreißig Zentimeter auseinander liegen, stören sich nicht: eine Rutsche kann über
ein Band hinweggehen. Getragen wird wie eine Maschine, mit F, gedreht mit R, höher mit T und
tiefer mit Z, abgelegt mit E.

Wo Linien zusammenkommen, entscheidet die Art des Abschnitts. Ein gewöhnlicher gibt an den
ersten weiter, der Platz hat. Eine Weiche gibt abwechselnd, und zwar ab dem, der nach dem
letzten kommt, damit ein Stau auf der einen Seite die andere nicht anhält. Eine
Zusammenführung nimmt auf jedem freien Fach an, nicht nur hinten, damit drei Linien im selben
Takt abgeben können. Ein Sortierer liest das Paket: was eingestellt ist, fährt gerade weiter
und wartet notfalls darauf, der Rest geht zur Seite. Gerade weiter ist der Abschnitt mit
derselben Vierteldrehung, zur Seite der andere.

Ein Sortierer ohne Einstellung schickt alles zur Seite. Raten wäre schlimmer, und wer nichts
eingestellt hat, hat auch nichts gemeint.

Transport steht im Spielstand, Version 7, mit Position, Höhe, dem angesammelten Rest des Takts,
der Reihe der Weiche, der Einstellung des Sortierers und allen Paketen samt Fach. Eine Rutsche,
die flach zurückkommt, hätte aufgehört zu laufen, und ein Sortierer, der seine Einstellung
vergisst, sortiert nach dem Laden falsch.

## Oracle-Cloud-Server

Für das Spiel selbst nicht nötig, Steam und der direkte Beitritt erledigen das Netzwerk.
Sinnvoll ist der Server als Build-Maschine, die nachts einen Windows-Build zieht und die Tests
laufen lässt, als Quelle für einen Patchnotes-Feed im Hauptmenü, als Sammelstelle für
freiwillige Balancing-Telemetrie ("wie lange brauchen Spieler bis Akt II") und für
Playtest-Feedback aus dem Spiel heraus. Dazu Website und Presskit.

Nicht dafür: Spielserver, Spielstände, Accountsystem. Das wäre laufendes Risiko ohne Gegenwert.

## Oberflächen

Es liegt keine einzige Bilddatei im Projekt. Jede Textur wird beim ersten Zugriff gerechnet und
dann behalten, 256 mal 256 Pixel, in `Textures.cs`: Holz mit Jahresringen, Rinde, Beton, Putz,
Gras, Blech, Bretter, Kies, Stoff, Laub. Das Rauschen darin wiederholt sich am Rand genau,
deshalb sind alle Frequenzen ganze Zahlen. Ohne das sieht man jede Kachelgrenze.

Jede Holzart hat eine eigene Rinde (`Materials.BarkFor`), eigenes Laub und einen eigenen Wuchs in
`WorldBuilder.Crown`. Der gefällte Stamm trägt dieselbe Rinde, auf dem Boden, in den Händen und auf
dem Stapel.

Ein Material gibt es pro Oberfläche, nicht pro Objekt. Wie oft sich die Textur auf einem Ding
wiederholt, hängt von dessen Größe ab und steckt in einem `MaterialPropertyBlock` auf dem
Renderer. So trägt ein sechs Meter langer Boden nicht ein einziges gestrecktes Bild, und
trotzdem teilen sich alle Böden ein Material. `Materials.Tile` setzt das, und
`WorldBuilder.Box` ruft es für jedes Teil selbst auf.

Was ein Quader nicht kann, liegt in `Meshes.cs`: Giebel, verjüngter Stamm, Krone, Felskante,
Grasbüschel, Sägeblatt mit Zähnen. Jede Form wird einmal gebaut und geteilt, nicht einmal pro
Baum.

Die Kamera überlebt den Umbau der Welt in `Bootstrap.Rebuild`. An ihr hängt die Farbkorrektur,
und eine neue Kamera nach dem Laden hatte keine: die Halle war dann überbelichtet und blieb es
bis zum Neustart.

Händler und Baumenü sind beide ein `Catalog`: links die Seiten, rechts Karten mit Bild, einem Satz
und dem Preis. Auf welcher Seite etwas steht, sagt das Feld `Shelf` in `upgrades.json` und
`machines.json`, und ein Test sieht nach, dass nichts auf keiner Seite steht. Die Bilder macht
`Portraits`: es stellt das echte Modell weit weg von der Werkstatt auf, fotografiert es einmal und
behält das Bild.

Ein Satz des Spiels an den Spieler steht auf `RemarkSheet`, einer eigenen Platte im oberen Fünftel.
In der Mitte steht nur, was `[E]` gerade tut.

Was am Mauszeiger hängt, nimmt keine Klicks an (`Bits.Air`). Der gezogene Stapel liegt genau unter
der Maus und fing früher jedes Loslassen ab, darum ging Ziehen nicht.

Den Hieb rechnet `Figure.Swing`: eine Kurve von hoch bis im Holz, dieselbe für die eigene Hand und
für die Arme der anderen. Ein Zähler im Spielerbild sagt, wann jemand ausgeholt hat.

Namen über Köpfen und auf Zeichen hängen an `Nameplate`. Unity zeichnet Schrift in der Welt vor
jede Wand, also fragt die Komponente selbst, ob etwas dazwischen steht, und hält die Buchstaben
auf jede Entfernung etwa gleich groß. `Nameplate.Paint` malt dagegen auf ein Schild: die Buchstaben
bleiben, wo sie sind, und nur wer davorsteht, sieht sie.

## Bewegung in der Welt

Nichts davon hat ein eigenes `Update`. Die Maschinen dreht der Maschinen-Manager in der
Schleife, die er ohnehin pro Bild läuft, die Bänder der Band-Manager. Das laufende Band ist eine
Textur, deren Versatz wandert, keine bewegte Geometrie.

Der Wind ist ein Manager für den ganzen Wald (`Wind.cs`). Er kippt nur Bäume in Kameranähe, jeder
mit eigenem Takt aus seiner Position, und lässt einen Baum los, sobald er fällt. Zwei Dinge, die
dieselbe Transform drehen, zerren sonst aneinander.

Bilder ohne Editor: `PhotoTests` rendert über fünfzig Ansichten der Werkstatt in Dateien. Der Test
überspringt sich selbst, wenn Unity ohne Grafik läuft, und läuft im Tor deshalb nicht mit.

```
Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter PhotoTests
```

Im Spiel macht `foto` dasselbe für die aktuelle Ansicht.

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
