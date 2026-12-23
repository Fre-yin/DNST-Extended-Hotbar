# Extended Hotbar

**Deutsch** | [English](README.en.md)

Zehn aktive Fähigkeitsplätze, ein separater Basisangriff und drei Gegenstandsplätze für Dungeon Settlers.

**Version 1.0.6 für BepInEx, für die Spielversion DS_B.0.4.42.**

## Downloads

| Loader | Mod-Paket |
| --- | --- |
| BepInEx | [Extended-Hotbar-BepInEx-1.0.6.zip](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/download/v1.0.6/Extended-Hotbar-BepInEx-1.0.6.zip) |

Der Link führt direkt zum Mod-ZIP. Die automatisch erzeugten Quellcode-Archive sind keine Installationspakete.

Ab 1.0.3 gibt es nur noch die BepInEx-Ausgabe. Für MelonLoader bleibt [Extended-Hotbar-1.0.2.zip](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/download/v1.0.2/Extended-Hotbar-1.0.2.zip) die letzte Fassung. Sie läuft nur auf DS_B.0.4.29 und wird nicht weiter gepflegt.

## Voraussetzungen und Installation

- Windows x64 und Dungeon Settlers **Steam-Build 27594528 (DS_B.0.4.42)**. Für DS_B.0.4.41 bleibt [1.0.4](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/tag/v1.0.4) passend, für DS_B.0.4.29 bleibt [1.0.3](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/tag/v1.0.3) passend, für DS_B.0.4.23 bleibt 1.0.1 passend. Auf einem neueren Spielbuild prüft sich die Hotbar beim Start selbst und lädt, wenn alles noch passt. Sonst schaltet sie sich mit einer Warnung ab.
- Separat installiertes **BepInEx 6 Unity IL2CPP x64**, getestet mit **6.0.0-be.788+5b766a3**. BepInEx 5 und Mono werden nicht unterstützt.
- Pro Spielordner nur einen Loader verwenden. Das Paket enthält weder das Spiel noch den Loader.

1. Spielstände sichern und alle Spielinstanzen schließen. Verschiedene Spielkopien können dieselben Spielstände und Einstellungen verwenden.
2. Das Mod-ZIP entpacken.
3. Den enthaltenen **BepInEx**-Ordner mit dem Spielordner zusammenführen.
4. Die mitgelieferte Ordnerstruktur beibehalten: Mod-DLL und Grafikordner gehören zusammen. Bei einem Update die bisherigen Hotbar-Dateien vorher außerhalb des Mod-Ordners sichern.
5. Das Spiel starten, zunächst in einer Testkampagne prüfen und die gewünschten Tasten in den Spieloptionen belegen.

## Tasten selbst wählen

Native Standardtasten und bereits gespeicherte Belegungen bleiben erhalten. Zusätzliche Skill- und Gegenstandsaktionen starten ohne gespeicherte Belegung in beiden Spalten unbelegt.

Wähle deine Tasten selbst in den Spieloptionen. Es gibt kein vorgeschriebenes Tastenprofil. Bereits vorhandene Belegungskonflikte werden nicht automatisch bereinigt; passe bei Bedarf die betroffenen Aktionen einzeln an.

## Prüfstand und Grenzen

1.0.6 prüft sich nach einem Spielupdate beim Start selbst und lädt, wenn alles noch passt. Auf einer neuen Spielversion erscheint einmal ein Hinweis, und jeder Spielstand wird vor dem ersten Überschreiben kopiert. Das geht auch ohne Delvers Core.

Der 1.0.6-Build lief ohne Warnungen und Fehler, die 48 Offline-Prüfungen bestanden. Im Spiel geprüft mit BepInEx auf Steam-Build 27594528, zusammen mit Delvers Core 0.5.7.

1.0.5 läuft auf der Spielversion DS_B.0.4.42 (Steam-Build 27594528). Sonst ist gegenüber 1.0.4 nichts verändert.

Der 1.0.5-Build lief ohne Warnungen und Fehler, die 41 Offline-Prüfungen bestanden. Im Spiel geprüft mit BepInEx auf Steam-Build 27594528, zusammen mit Delvers Core 0.5.6.

Die Änderungen von 1.0.4, zusammen mit Delvers Core 0.5.4 für DS_B.0.4.41:
- Fingerabdruck und Patchziele passen zum Spielupdate 4.
- Leitet ein Modloader einen Spielstand in einen anderen Ordner, bleiben die Zusatzplätze für Gegenstände erhalten, und das Speichern gelingt.

Die Änderungen von 1.0.3, zusammen mit Delvers Core 0.5.1 für DS_B.0.4.29:
- Eine Leseschnittstelle für andere Mods: Sie können die Gegenstände auf den beiden zusätzlichen Itemplätzen einer Einheit lesen, ohne die Hotbar als Verweis einzubinden. Typ `DungeonSettlers10Slots.ExtendedHotbarApi`, Methode `ExtraItemKeys(string unitGuid)`.
- Alle Patches binden die Argumente des Spiels über ihren Namen. Ein künftiges Spielupdate mit geänderten Parametern fällt so beim Patchen auf.
- Nur noch die BepInEx-Ausgabe.

Der 1.0.3-Build lief ohne Warnungen und Fehler, die 36 Offline-Prüfungen bestanden. Die Spielanbindung, also Fingerabdruck, Patchziele und Speicherweg, ist gegenüber 1.0.2 unverändert. Im Spiel geprüft mit BepInEx auf Steam-Build 25846389, zusammen mit Delvers Core 0.5.1.

Die Änderungen von 1.0.2:
- Unterstützt Steam-Build 25846389 (DS_B.0.4.29).
- Die Tastennamen auf der Hotbar folgen dem Tastaturlayout, das in den Spieloptionen eingestellt ist (QWERTY, QWERTZ, AZERTY oder JIS), wie bei den Plätzen des Spiels.
- Die DLLs enthalten keinen lokalen Build-Pfad mehr.
- Autoren- und Lizenzangaben sind vereinheitlicht.
- Der eingestellte Extended Hotbar Helper ist nicht mehr Teil des Repositorys.

Die Änderungen von 1.0.1:
- BepInEx deaktiviert sich bei unbekanntem Spielbuild jetzt wie MelonLoader nur mit einer Warnung.
- Das BepInEx-Log enthält keinen lokalen Spielordner mehr.
- Der Speicherpfad-Abgleich ist robuster, und ein unbestätigtes Speichern wird im Log gemeldet.
- Die Warteschlange der Item-Eingabe wird sauberer bereinigt.
- Eine fehlerhafte Rahmenprüfung im UI-Prüfmodus ist korrigiert.

Einzelheiten stehen im [Changelog](DungeonSettlers10Slots/CHANGELOG.md).

Beide 1.0.2-Builds liefen ohne Warnungen und Fehler. Die Pakettests bestanden mit 33/33 für MelonLoader und 32/32 für BepInEx. Auf Steam-Build 25846389 bestanden die nativen Prüfungen in beiden Loadern: zehn Slots, Speichern und Laden, Tastaturmatrix, Gegenstandsplätze, zehn Sprachen, Rahmen und Loader-Lebenszyklus. Unter BepInEx wurde zusätzlich eine Kampagne geladen und die Hotbar mit ihren Tastennamen geprüft. In beiden Loadern wurden außerdem Kampagnen gemeinsam mit Dungeon Settlers Delvers: Core 0.4.1 und Frieren 0.4.1 geladen; Core erkannte die Ladepatches der Hotbar 1.0.2 als kompatibel, und Frieren meldet die Hotbar als kompatibel.

Version 1.0 bezeichnet den abgeschlossenen Funktionsumfang. Sichtbarer Kampf- und Langzeitbetrieb, Kampagnenwechsel, alle Auflösungen und beliebige Fremdmod-Kombinationen sind dadurch nicht vollständig geprüft. Abweichende Spielcode- oder Metadaten-Fingerabdrücke werden weiterhin blockiert.

Der getestete BepInEx-Loader meldet `Class::Init signatures have been exhausted, using a substitute!`; die dokumentierten Tests bestehen trotz dieser Meldung.

Das Entfernen der Mod konvertiert Mod-Spielstände nicht automatisch zu Vanilla-Spielständen. Bewahre Sicherungen auf.

## Projektfokus

Die weitere Arbeit konzentriert sich auf die beiden eigenständigen Hotbar-Mods. Für Installation und Tastenbelegung gilt die Anleitung auf dieser Seite.

[Selbst bauen](BUILDING.md)

Inoffizielles Community-Projekt, kein offizielles Produkt von CanOpener oder dem Publisher. Eigener Code und eigene Anleitungen: MIT; Spielgrafik, Demo und Spielinhalte sind ausgeschlossen. Siehe [LICENSE](LICENSE), [LICENSING.txt](LICENSING.txt), [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt) und [Grafikhinweis](Assets/NOTICE.txt).
