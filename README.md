# Wood Workshop

Ein Spiel über eine Holzwerkstatt, die Dübel herstellt.

Du fängst in einer Garage an, mit einer Handsäge und einer alten Drechselbank. Holz holst du
selbst aus dem Wald, jeden Dübel drehst du von Hand, und verkauft wird am Stand vor der Tür.
Irgendwann kaufst du die erste Bandsäge. Später laufen Förderbänder durch eine Halle, in der
Lehrlinge Eichendübel auf Paletten packen, während du draußen den nächsten Waldsektor
erschließt.

Allein spielbar, zusammen besser. Bis zu zehn Spieler in der Werkstatt eines Hosts, Beitritt über
Steam-Lobbycode oder direkt über Adresse und Port.

## Stand

Frühe Entwicklung, aber spielbar. Die Kette von Hand läuft: Baum fällen, Stamm am Sägebock
ablängen, an der Werkbank Rohlinge sägen, an der Drechselbank einen Dübel drehen, am Stand
verkaufen, im Katalog Werkzeug kaufen.

Darüber liegt der Rest der Werkstatt: Maschinen in vier Stufen von Hand bis Vollautomatik, jede
einzeln aufrüstbar, Förderbänder, die man in der Welt zieht, Lehrlinge, die zu Fuß nachlegen,
Aufträge, die Rampe, Strom und sechs Räume samt Hof, in denen das alles steht. Dazu
Simulationskern, Spielstand mit Migration, Debug-Konsole und Tests, die ohne Unity laufen.

Im Katalog stehen als frühe Käufe eine zweite und eine dritte Drechselbank. Nach dem Kauf stehen
sie in der Garage, und drei Leute drechseln nebeneinander.

Ein Dübel hat eine Größe, sechs Durchmesser mal fünf Längen, und jede Maschine wird darauf
umgerüstet. Verpackt wird bis zur Palette: fünfzig Dübel sind ein Bündel, zehn Bündel ein
Karton, zwanzig Kartons eine Palette.

## Sprache

Das Spiel ist auf Englisch, Deutsch liegt daneben. Umgeschaltet wird in den Einstellungen oder
in der Konsole mit `language de`. Die Texte liegen als JSON in
`Assets/StreamingAssets/content/lang/`, eine Datei je Sprache, Schlüssel gleich in allen. Wer
eine Sprache dazulegen will, kopiert `en.json` und übersetzt die rechte Seite. Ein Schlüssel
ohne Wort zeigt den englischen Text, und `language keys` in der Konsole listet die Lücken.

## Steuerung

```
WASD        gehen
Shift       rennen
Maus        umsehen
1 bis 9     Fach wählen, Mausrad geht auch
E           benutzen, an einer Station einmal zum Anfangen und einmal zum Aufhören
Maustasten  arbeiten, an jeder Station anders
Mausrad     an der Drechselbank die Spantiefe
M           Zeichen setzen, nochmal für das nächste
F           Maschine oder Bandabschnitt tragen
R           beim Tragen drehen
Mausrad     einen Bandabschnitt höher und tiefer legen
Q           beim Tragen zurück an den alten Platz
G           ablegen
Escape      Pause, und von dort ins Menü
F3          Konsole
F11         Overlay
```

Das Spiel startet mit einem Hauptmenü: weiterspielen, neues Spiel, hosten, beitreten,
Einstellungen, beenden. Escape öffnet dieselben Seiten mitten in der Arbeit. Die Konsole braucht
dafür niemand mehr.

Spielstände gibt es mehrere. Jeder ist eine Datei mit seinem Namen, die Liste im Menü zeigt
Firma, Kontostand, verkaufte Dübel, Spielzeit und wann du zuletzt dran warst. Ein neues Spiel
nimmt sich einen freien Namen und überschreibt nie einen vorhandenen Stand. Löschen verschiebt
die Datei in den Unterordner `Papierkorb`, dort bleibt sie liegen.

Beim Start kommt der Stand hoch, den du zuletzt gespielt hast. In der Konsole geht dasselbe:

```
save liste              zeigt alle Staende
save laden <name>       wechselt
save neu <name>         neues Spiel
save loeschen <name>    in den Papierkorb
```

Du hast neun Fächer und ein Traggewicht. Was eine Station fertigt, landet bei dir, und was nicht
mehr passt, bleibt in ihrer Ablage liegen. Je schwerer du trägst, desto langsamer gehst du. Wer
jemanden neben sich hat, trägt das Doppelte.

Gearbeitet wird nicht durch Warten. Am Baum triffst du mit der Maustaste das grüne Band, am
Sägebock ziehst du links und rechts abwechselnd, an der Werkbank triffst du eine Marke, die
jedes Mal springt, und an der Drechselbank stellst du mit dem Mausrad die Spantiefe und führst
mit der Maus. Jeder gute Treffer macht den nächsten schwerer, jeder Fehlschlag wieder leichter.

Axt, Beitel und Säge sind Gegenstände. Sie wirken nur, solange du sie dabei hast, die Axt nur in
der Hand. Ohne Axt fällst du mit der Faust, und das dauert.

## Zu mehreren

Hosten und Beitreten stehen im Menü. In der Konsole mit F3 geht dasselbe und etwas mehr:

```
net host                  Werkstatt aufmachen, zeigt Adresse und Code
net code                  den Code noch einmal zeigen
net join ABCDE-FGHJK      mit dem Code mitarbeiten
net join 192.168.1.20     oder gleich mit der Adresse
net host steam            Lobby über Steam, braucht die Steam-Bibliothek
net status                wer da ist und woran es sonst hängt
net leave                 wieder allein
net fakeclients 4         vier Strohmänner, um zu sehen was vier Leute kosten
net lag 120 5             120 ms Verzögerung und fünf Prozent Verlust, für die Nerven
```

Der Code ist zehn Zeichen lang und enthält die Adresse, der Steam-Code acht. Beide lassen die
Zeichen weg, die man sich am Telefon verliest, also keine Null neben einem O und keine Eins
neben einem I. Im Menü steht derselbe Code groß auf der Seite, mit einem Knopf, der ihn in die
Zwischenablage legt.

Der Host rechnet alles. Gäste laufen selbst, alles andere fragen sie an, und darum kann ein
Gast sich nicht reich schummeln. Jeder hat seinen eigenen Rucksack, und was jemand trägt, bleibt
ihm auch über den nächsten Start hinaus erhalten. Auch die Axt: wer eine will, kauft seine
eigene.

Alles geht zu mehreren: fällen, sägen, drechseln, einlagern, auslegen, verkaufen und kaufen.
Fenster öffnen immer auf dem eigenen Bildschirm, und was darin bewegt wird, entscheidet der
Host. Wer hereinkommt, bekommt die ganze Werkstatt an der Tür, bis hin zu den Zeichen, die
gerade im Raum stehen. Die eigene Werkstatt eines Gastes liegt derweil unberührt daneben. Geht der
Host, ist seine Firma gespeichert, und alle anderen stehen mit einer Meldung im Hauptmenü.

Alle brauchen dieselbe Version. Der Launcher sorgt dafür, wenn jeder ihn vor dem Abend einmal
startet.

Mit `M` stellst du einen Pfosten dorthin, wo du stehst, mit farbigem Kopf und deinem Namen
daran: hier, das hier holen, kaputt, meine Ecke. Nochmal drücken sagt das nächste, einmal mehr
nimmt ihn weg, und nach ein paar Minuten geht er von selbst.

An der Drechselbank zieht die waagerechte Mausbewegung den Meißel. Ruhig und gleichmäßig gibt
einen sauberen Dübel, grob gibt einen rauen, zu grob bricht der Rohling.

Stämme kommen auf den Holzstapel im Hof, alles andere in die Kiste.

Die Kiste ist das Lager. Mit etwas in der Hand legt `[E]` es hinein, mit leeren Händen öffnet
`[E]` sie und du nimmst wieder heraus. Der Verkaufsstand verkauft nur, was du selbst auslegst.

Zum Mitarbeiten reicht Unity 6000.3.24f1. Die Zahlen des Spiels lassen sich auch ohne Unity
prüfen:

```
dotnet run --project tools/balance-runner
dotnet test tools/core-tests
```

## Technik

Unity 6.3 LTS mit URP, ein eigenes Netz über Adresse und Port oder über eine Steam-Lobby, Steam
über Facepunch.Steamworks. Die Spiellogik
liegt in reinem C# ohne Unity-Abhängigkeit, damit sie testbar bleibt und eine komplette Kampagne
in Sekunden durchgerechnet werden kann. Der Host rechnet die Fabrik, Spielstände bleiben lokal
bei ihm. Steam ist optional, das Spiel läuft auch ohne.

## Dokumentation

[Game Design](docs/GDD.md) beschreibt Produktionskette, Automatisierung, Coop und Progression.
[Technische Architektur](docs/TECH.md) legt Engine, Netzwerk, Spielstand und Performance fest.
[Roadmap](docs/ROADMAP.md) enthält die Meilensteine M0 bis M8.
[Schreibstil](docs/SCHREIBSTIL.md) gilt für alle Texte im Projekt und im Spiel.

## Lizenz

Noch keine vergeben. Damit bleiben alle Rechte vorbehalten.
