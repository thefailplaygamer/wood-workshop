# Wood Workshop

Incremental-Factory-Coop-Spiel. Holzwerkstatt, Dübelproduktion, Unity, bis zehn Spieler.

Vor jeder Arbeit lesen: [docs/GDD.md](docs/GDD.md) für Design, [docs/TECH.md](docs/TECH.md) für
Architektur, [docs/ROADMAP.md](docs/ROADMAP.md) für die Reihenfolge,
[docs/SCHREIBSTIL.md](docs/SCHREIBSTIL.md) für jeden geschriebenen Satz.

## Harte Regeln

Unity bleibt auf `6000.3.24f1`. Version niemals ohne Rückfrage wechseln.

`WoodWorkshop.Core` enthält kein `using UnityEngine`. Spiellogik gehört immer dorthin.

Die Simulation läuft mit festem Takt von zehn Hertz und ist deterministisch. Keine Produktion
auf Basis von `Time.deltaTime`.

Der Host ist autoritativ. Clients senden Absichten, nie Ergebnisse.

Maschinen, Förderbänder und Gegenstände sind Daten in Arrays. Keine NetworkObjects, keine
MonoBehaviours mit eigenem `Update`.

Steam ist optional. Außerhalb von `SteamTransport` und der Erfolgs-Anbindung kennt kein Code
Steam-Typen. Das Spiel muss ohne laufenden Steam-Client starten, spielen und speichern.

Zahlen, Rezepte, Preise und Freischaltungen liegen als JSON in `StreamingAssets/content/`,
niemals im Code.

Das Spielstandformat wird nur zusammen mit einem Migrationsschritt geändert.

Szenen und Prefabs werden aus Code erzeugt, damit Änderungen im Diff sichtbar bleiben.

Alle Texte im Spiel kommen aus `StreamingAssets/content/lang/`. Englisch ist die Grundlage und
der Standard, Deutsch ist eine Tabelle darüber. Kein Satz für den Spieler steht im Code, auch
kein Hinweis und kein Name. Code und Kommentare auf Englisch.

Kein Namensraum heißt `Debug`, das verdeckt `UnityEngine.Debug`. Entwicklerwerkzeuge liegen in
`WoodWorkshop.Dev`.

Eingaben laufen bis M7 über das alte `Input`, die Projekteinstellung steht auf "Both".

Nach größeren Änderungen: `dotnet test tools/core-tests` und
`powershell -ExecutionPolicy Bypass -File tools/compile-check.ps1`. Beides läuft ohne Unity.

## Schreiben

[docs/SCHREIBSTIL.md](docs/SCHREIBSTIL.md) gilt für Dokumentation, Readme, Commits, Kommentare,
Logs und alle Texte im Spiel. Die wichtigsten Punkte: keine Gedankenstriche als Satzeinschub,
keine Mittelpunkte als Trenner, keine KI-Floskeln, und nichts erklären, was offensichtlich ist.

## Git

Remote: `github.com/thefailplaygamer/wood-workshop`, Branch `main`.

Commits laufen ausschließlich unter der Identität des Besitzers:

```
user.name  = Lurybu
user.email = 94940292+thefailplaygamer@users.noreply.github.com
```

Eine KI wird nie als Autor, Co-Author, Contributor oder in Credits genannt. Keine Signaturen und
keine Werkzeughinweise in Commit-Nachrichten. Commit-Nachrichten englisch, knapp, im Imperativ.

## Jedes neue Feature braucht

Einen Debug-Befehl, mit dem es ohne Spielfortschritt testbar ist. Vier gedachte Stufen von
Handarbeit bis Vollautomatik. Einen Core-Test, sobald Zahlen oder Spielstand betroffen sind.
