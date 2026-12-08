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

Frühe Entwicklung. M0 steht: Projekt, Simulationskern, Werkstatt aus Code, First-Person-Steuerung,
Tragen und Ablegen, Lager und Verkauf, Debug-Konsole, Spielstand mit Migration, zwanzig Tests.

Zum Mitarbeiten reicht Unity 6000.3.24f1. Die Zahlen des Spiels lassen sich auch ohne Unity
prüfen:

```
dotnet run --project tools/balance-runner
dotnet test tools/core-tests
```

## Technik

Unity 6.3 LTS mit URP, Netcode for GameObjects, Steam über Facepunch.Steamworks. Die Spiellogik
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
