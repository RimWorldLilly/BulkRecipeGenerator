# Bulk Recipe Generator (Lilly Edition)

Diese Mod für RimWorld 1.7 erzeugt beim Spielstart Massenvarianten geeigneter Rezepte. Mit **Rezepte jetzt aktualisieren** in den Mod-Optionen lassen sie sich auch während einer Spielsitzung neu erstellen. Zutatenmengen, Produktmengen und Arbeitsaufwand werden mit dem ausgewählten Faktor multipliziert. Die Einstellungen sind in unabhängigen **Vorlagen** organisiert.

## Funktionen

- Mehrere Vorlagen erstellen, umbenennen, aktivieren, sortieren, duplizieren und löschen.
- Multiplikatorlisten pro Vorlage festlegen und einzelne Multiplikatoren aktivieren. Zulässig sind Ganzzahlen von 2 bis 1.000.000.
- Werkbänke und Rezepte je Vorlage getrennt auswählen oder alle Werkbänke einschließen.
- Werkbänke und Rezepte nach Quell-Mod durchsuchen.
- Der Rezeptauswahldialog zeigt die Thing-Kategorien der Produkte als aufklappbaren Baum wie der Kategorienfilter im Spiel. Unterkategorien lassen sich ein- und ausklappen; bei Auswahl einer übergeordneten Kategorie bleiben Rezepte aller Unterkategorien enthalten. Rezepte ohne Kategorie werden separat angezeigt.
- Suchen, nach Auswahlstatus filtern sowie sichtbare Gruppen auswählen oder leeren.
- Wenn mehrere Vorlagen denselben Faktor für dasselbe Quellrezept anfordern, werden die Zielwerkbänke zusammengeführt und kein doppeltes Rezept-Def erzeugt.

## Regeln für Ziele

Eine Vorlage muss aktiv sein und mindestens einen aktivierten Multiplikator enthalten.

Der Rezeptumfang wird für jede Vorlage ausdrücklich festgelegt. Eine neue Vorlage verwendet standardmäßig **nur ausgewählte Rezepte** und erzeugt nichts, bis mindestens ein Rezept ausgewählt wurde. Aktiviere **Alle geeigneten Rezepte verwenden**, um alle geeigneten Rezepte einzubeziehen. Bei bestehenden Vorlagen wird der bisherige Rezeptumfang anhand der gespeicherten Rezeptliste wiederhergestellt.

| Rezeptumfang | Werkbankumfang | Erzeugte Ziele |
|---|---|---|
| Alle geeigneten Rezepte | Alle kompatiblen Werkbänke | Alle geeigneten Rezepte auf jeder Werkbank, die sie verwenden kann |
| Nur ausgewählte Rezepte | Alle kompatiblen Werkbänke | Ausgewählte Rezepte auf allen kompatiblen Werkbänken |
| Alle geeigneten Rezepte | Nur ausgewählte Werkbänke | Alle geeigneten Rezepte, die an den ausgewählten Werkbänken verfügbar sind |
| Nur ausgewählte Rezepte | Nur ausgewählte Werkbänke | Schnittmenge aus ausgewählten Rezepten und ausgewählten Werkbänken |
| Nur ausgewählte Rezepte, keine Auswahl | Jeder Werkbankumfang | Keine Varianten werden erzeugt |
| Nur ausgewählte Werkbänke, keine Auswahl | Jeder Rezeptumfang | Keine Varianten werden erzeugt |

Sind beide Zieltypen angegeben, werden sie mit UND verknüpft. Ein ausgewähltes Rezept muss an der ausgewählten Werkbank tatsächlich verfügbar sein. **Alle Werkbänke** ignoriert die individuelle Werkbankauswahl.

Fordern mehrere Vorlagen denselben Faktor für dasselbe Quellrezept an, wird ein einzelnes Rezept-Def erzeugt und die Menge der zulässigen Werkbänke zusammengeführt.

## Verwendung

1. Harmony und Bulk Recipe Generator aktivieren.
2. In den Mod-Optionen die Standardvorlage bearbeiten oder eine neue Vorlage erstellen.
3. Die zu generierenden Multiplikatoren aktivieren. Bei Bedarf eine Ganzzahl von 2 bis 1.000.000 hinzufügen.
4. Über **Werkbänke auswählen** und **Rezepte auswählen** Ziele festlegen. Suche, Mod-Filter, der aufklappbare Kategorienbaum und Auswahlstatusfilter lassen sich kombinieren. Mit +/- neben einer Kategorie werden ihre Unterkategorien ein- oder ausgeblendet.
5. Nach Änderungen **Rezepte jetzt aktualisieren** in den globalen Optionen anklicken. Ein Neustart übernimmt die Einstellungen ebenfalls.
6. Die erzeugten Varianten in der Bill-Liste der Werkbank verwenden. Bei aktiviertem Kontextmenü die ursprüngliche Rezeptzeile rechts anklicken, um deren Varianten auszuwählen.

Rezept-Defs werden beim Spielstart erzeugt. Werden Multiplikatoren, Ziele oder die Arbeitsmengenbegrenzung während einer Sitzung geändert, **Rezepte jetzt aktualisieren** in den Mod-Optionen anklicken. Dadurch werden die generierten Defs neu erstellt und alle Rezept-Caches der Werkbänke geleert. Bestehende Bills werden weder gelöscht noch geändert. Bills mit deaktivierten Varianten vorher entfernen.

## Globale Optionen

- **Rezepte jetzt aktualisieren**: erstellt die generierten Rezept-Defs anhand der aktuellen Vorlagen neu und leert die Werkbank-Caches ohne Neustart.
- **Einstellungen bestehender Original-Bills kopieren**: Beim Aktualisieren wird jeder vorhandene Produktions-Bill auf kolonisten-eigenen Werkbänken geladener Karten für jede dort verfügbare Massenvariante geklont. Wiederholungsmodus und Mengen, Zutatenfilter, Arbeiterbeschränkungen, Qualitäts- und Trefferpunktbereiche sowie Lageroptionen bleiben erhalten. Bereits vorhandene oder vom Spieler geänderte Massen-Bills werden nicht überschrieben. Standardmäßig deaktiviert.
- **Ausführliche Protokollierung**: zusätzliche Diagnosemeldungen ausgeben.
- **Kontextmenü**: Varianten im Rechtsklickmenü des ursprünglichen Rezepts anzeigen. Andernfalls erscheinen sie direkt in der Rezeptliste der Werkbank.
- **Massenrezepte für Qualitätsprodukte**: Rezepte mit Produkten aktivieren, die eine Qualitätskomponente besitzen.
- **Gleiche Qualität für alle Gegenstände**: allen ausgegebenen Gegenständen dieselbe Qualität geben.
- **Maximale Arbeitsmenge**: Varianten überspringen, wenn der Arbeitsaufwand des Quellrezepts oder der skalierte Aufwand den Grenzwert überschreitet.
- **Bills mit generierten Rezepten entfernen**: entsprechende Bills von kolonisten-eigenen Werkbänken auf aktuell geladenen Karten entfernen. Vorher die Anzahl prüfen.

## Migration und Spielstände

Beim ersten Laden nach dem Update werden die alten globalen Multiplikatorlisten in eine Standardvorlage übertragen, die alle Werkbänke einschließt. Bills mit generierten Rezept-Defs können im Spielstand verbleiben; entferne sie vor der Deinstallation. Die Löschfunktion durchsucht kolonisten-eigene Werkbänke auf aktuell geladenen Karten.

## Kompatibilität und Lizenz

- Unterstützte Version: RimWorld 1.7
- Erforderliche Abhängigkeit: Harmony
- Package ID: **lilly.bulkrecipegenerator**
- Rezepte werden anhand geladener Defs ermittelt. Die Kompatibilität mit jeder Mod-Kombination und jedem benutzerdefinierten Crafting-System ist nicht garantiert.

Diese Lilly Edition ist eine separat paketierte Version auf Basis des Originals von Lowlofir und der Fortsetzung von Mlie. Sie ist nicht die ursprüngliche Workshop-Veröffentlichung und impliziert keine Befürwortung durch die ursprünglichen Autoren.

Originalprojekt: https://ludeon.com/forums/index.php?topic=48838.0  
Originalcode: https://github.com/Lowlofir/BulkRecipeGenerator  
Fortsetzung von Mlie: https://github.com/emipa606/BulkRecipeGenerator  
Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=2377889028  
Lilly Edition: https://github.com/RimWorldLilly/BulkRecipeGenerator

MIT-Lizenz. Bei einer Weiterverbreitung sind die Urheberrechts- und Lizenzhinweise aus [LICENSE.md](LICENSE.md) beizubehalten.
