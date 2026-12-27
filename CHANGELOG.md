# Changelog

All notable changes to Synopio, grouped by version in the style of [Keep a Changelog](https://keepachangelog.com/). The section of each version is used as its release notes. Changes on `dev` that are not released yet are collected under [Unreleased] and move into the section of the next version.

Alle wichtigen Änderungen an Synopio, gegliedert nach Version im Stil von [Keep a Changelog](https://keepachangelog.com/de/). Der Abschnitt einer Version wird als ihre Release-Notizen verwendet. Änderungen auf `dev`, die noch nicht veröffentlicht sind, stehen unter [Unreleased] und wandern mit der nächsten Version in deren Abschnitt.

## [Unreleased]

### English

#### Changed
- Updated third-party components: Markdig 1.8.0 for reading Markdown files, with fixes for tables, lists and code spans.

### Deutsch

#### Geändert
- Fremdkomponenten aktualisiert: Markdig 1.8.0 zum Lesen von Markdown-Dateien, mit Korrekturen bei Tabellen, Listen und Code-Abschnitten.

## [0.1.7] - 2026-12-13

### English

#### Fixed
- **Repair garbled words** no longer turns ordinary words before a comma, bracket or digit into other words (for example “er,” into “erst”) and leaves enumeration markers such as “i)” unchanged.
- **Remove headers and footers** no longer removes numbered headings such as “§ 3” or “Artikel 2” at the top of several pages, and only counts lines that repeat at the same place on the page.
- Opening a project no longer freezes the window while a document on a slow network drive is checked.
- Closing Synopio with text corrections that are not saved in a project now asks whether to save a project instead of discarding them.

#### Security
- Project files no longer open documents on other computers or device paths, which made Windows sign in to that server with your account; Synopio shows the path instead. Files on the share the project was opened from still open.

### Deutsch

#### Behoben
- **Verstümmelte Wörter reparieren** macht aus normalen Wörtern vor Komma, Klammer oder Ziffer keine anderen Wörter mehr (etwa aus „er,“ „erst“) und lässt Gliederungspunkte wie „i)“ unverändert.
- **Kopf- und Fußzeilen entfernen** entfernt keine nummerierten Überschriften wie „§ 3“ oder „Artikel 2“ oben auf mehreren Seiten mehr und zählt nur Zeilen, die an derselben Stelle der Seite wiederkehren.
- Das Öffnen eines Projekts friert das Fenster nicht mehr ein, während ein Dokument auf einem langsamen Netzlaufwerk geprüft wird.
- Beim Schließen mit Textkorrekturen, die in keinem Projekt gespeichert sind, fragt Synopio jetzt, ob ein Projekt gespeichert werden soll, statt sie zu verwerfen.

#### Sicherheit
- Projektdateien öffnen keine Dokumente auf anderen Computern oder Gerätepfaden mehr, bei denen sich Windows mit dem eigenen Konto am Server angemeldet hat; Synopio zeigt stattdessen den Pfad an. Dateien auf der Freigabe, von der das Projekt geöffnet wurde, werden weiterhin geöffnet.

## [0.1.6] - 2026-12-07

### English

#### Changed
- Opening a project is faster: each document is read and prepared only once, and the window no longer freezes while Synopio checks whether a document has changed since the project was saved.
- After each comparison, the synopsis list is refreshed in one step instead of row by row, so the window has less work to do with very long documents.

#### Fixed
- Damaged or password-protected files (for example an encrypted PDF or a Word file with broken content) no longer close Synopio; an error message is shown instead.
- Unexpected errors no longer close Synopio without a word. An error message is shown and the window stays open, so manual text corrections are not lost. A failed comparison is reported in the status bar.
- Copying rows while another program blocks the clipboard shows an error message instead of closing Synopio.
- Correcting text in the tab of the old or new version no longer jumps back to the synopsis after a short pause. Synopio switches to the synopsis only after a document or project was loaded.
- After several quick changes to the page range or text options, a document is only shown as ready, and compared, once its newest preparation is finished, instead of once the first one ends.
- Exporting the synopsis, saving a project and saving the settings write into a temporary file first. If writing fails, the previous file stays intact instead of a broken or empty one.
- Single, unpaired surrogate characters in a text (for example from a PDF with broken font mappings) no longer make loading, the comparison or the Word export fail; Synopio leaves them out.
- While a document is loading, it stays marked as busy until loading and text preparation are both finished, even if a page or text option is changed in the meantime. Dropping another file on it or opening a project is ignored during that time instead of starting a second load whose result could be overwritten by the first one.
- Opening a project asks first if a text was edited by hand, like loading a single document.
- If a document of a project cannot be read, opening the project changes nothing; before, one side could show the new file name with the old text. A document that is missing or whose changed version is not loaded leaves its side empty instead of keeping the previous document.
- A comparison that is still running when a side is emptied, for example because a document of a project is missing, no longer brings back the old synopsis afterwards.
- A correction typed in the text tab while Synopio is still preparing the same document, for example after the other document was loaded, is no longer overwritten by the prepared text.
- A project file with empty entries where a value is required or with an invalid document path, for example after editing it by hand, shows the usual message that loading failed instead of an unexpected error. Opened by double-click, it no longer closes Synopio.
- A Markdown file with very deeply nested emphasis, such as thousands of `*` in a row, no longer closes Synopio without a message; it is read like any other file.
- Comparing two documents with a deeply nested structure, such as specially crafted files with tens of thousands of words, no longer closes Synopio without a message.

### Deutsch

#### Geändert
- Projekte öffnen sich schneller: Jedes Dokument wird nur noch einmal gelesen und aufbereitet, und das Fenster friert nicht mehr ein, während Synopio prüft, ob sich ein Dokument seit dem Speichern des Projekts geändert hat.
- Nach jedem Vergleich wird die Synopse-Liste in einem Schritt statt Zeile für Zeile aktualisiert, sodass das Fenster bei sehr langen Dokumenten weniger Arbeit hat.

#### Behoben
- Beschädigte oder passwortgeschützte Dateien (zum Beispiel ein verschlüsseltes PDF oder eine Word-Datei mit fehlerhaftem Inhalt) beenden Synopio nicht mehr; stattdessen erscheint eine Fehlermeldung.
- Unerwartete Fehler beenden Synopio nicht mehr kommentarlos. Es erscheint eine Fehlermeldung und das Fenster bleibt offen, sodass Textkorrekturen erhalten bleiben. Ein fehlgeschlagener Vergleich wird in der Statusleiste gemeldet.
- Kopieren von Zeilen, während ein anderes Programm die Zwischenablage blockiert, zeigt eine Fehlermeldung, statt Synopio zu beenden.
- Beim Korrigieren im Text-Tab der alten oder neuen Fassung springt Synopio nach einer kurzen Pause nicht mehr zur Synopse zurück. Zur Synopse wechselt Synopio nur noch, nachdem ein Dokument oder Projekt geladen wurde.
- Nach mehreren schnellen Änderungen am Seitenbereich oder an den Textoptionen gilt ein Dokument erst als fertig und wird verglichen, wenn seine neueste Aufbereitung abgeschlossen ist, nicht schon, wenn die erste endet.
- Export der Synopse, Speichern eines Projekts und Speichern der Einstellungen schreiben zuerst in eine temporäre Datei. Schlägt das Schreiben fehl, bleibt die bisherige Datei erhalten statt einer kaputten oder leeren.
- Einzelne, ungepaarte Surrogat-Zeichen in einem Text (zum Beispiel aus einem PDF mit fehlerhafter Schriftzuordnung) lassen das Laden, den Vergleich und den Word-Export nicht mehr scheitern; Synopio lässt sie weg.
- Während ein Dokument lädt, bleibt es als beschäftigt markiert, bis Laden und Aufbereitung beide abgeschlossen sind, auch wenn zwischendurch eine Seiten- oder Textoption geändert wird. Eine weitere darauf gezogene Datei und das Öffnen eines Projekts werden in dieser Zeit ignoriert, statt einen zweiten Ladevorgang zu starten, dessen Ergebnis vom ersten überschrieben werden könnte.
- Das Öffnen eines Projekts fragt vorher nach, wenn ein Text von Hand bearbeitet wurde, wie beim Laden eines einzelnen Dokuments.
- Lässt sich ein Dokument eines Projekts nicht lesen, ändert das Öffnen des Projekts nichts; bisher konnte eine Seite den neuen Dateinamen mit dem alten Text zeigen. Ein fehlendes Dokument oder eines, dessen geänderte Fassung nicht geladen wird, lässt seine Seite leer, statt das vorherige Dokument stehen zu lassen.
- Ein noch laufender Vergleich bringt die alte Synopse nicht mehr zurück, wenn eine Seite inzwischen geleert wurde, zum Beispiel weil ein Dokument eines Projekts fehlt.
- Eine Korrektur im Text-Tab, die getippt wird, während Synopio dasselbe Dokument noch aufbereitet (zum Beispiel nach dem Laden des anderen Dokuments), wird nicht mehr vom aufbereiteten Text überschrieben.
- Eine Projektdatei mit leeren Einträgen an Stellen, die einen Wert brauchen, oder mit einem ungültigen Dokumentpfad, zum Beispiel nach einer Bearbeitung von Hand, zeigt die übliche Meldung, dass das Laden fehlgeschlagen ist, statt eines unerwarteten Fehlers. Per Doppelklick geöffnet, beendet sie Synopio nicht mehr.
- Eine Markdown-Datei mit sehr tief verschachtelter Hervorhebung, etwa Tausenden `*` hintereinander, beendet Synopio nicht mehr ohne Meldung; sie wird wie jede andere Datei gelesen.
- Der Vergleich zweier Dokumente mit tief verschachteltem Aufbau, etwa gezielt präparierter Dateien mit Zehntausenden Wörtern, beendet Synopio nicht mehr ohne Meldung.

## [0.1.5] - 2026-12-05

### English

#### Fixed
- The installer parameter `/NOICONS` now skips the Start menu entry as described.
- Uninstalling no longer leaves empty registry keys of the `.synopio` file association behind.

### Deutsch

#### Behoben
- Der Installer-Parameter `/NOICONS` lässt den Startmenü-Eintrag jetzt wie beschrieben weg.
- Die Deinstallation lässt keine leeren Registry-Schlüssel der `.synopio`-Dateizuordnung mehr zurück.

## [0.1.4] - 2026-12-05

### English

#### Fixed
- Long passages of similar wording, such as fee tables or recurring clauses, are now compared word by word. Before, a passage of roughly 80 similar paragraphs or more without a word that occurs only once was shown as completely changed, even if only a few words differed.

### Deutsch

#### Behoben
- Lange Passagen mit gleichförmigem Wortlaut, etwa Gebührentabellen oder wiederkehrende Klauseln, werden jetzt Wort für Wort verglichen. Bisher erschien eine Passage ab etwa 80 ähnlichen Absätzen ohne ein Wort, das nur einmal vorkommt, als vollständig geändert, auch wenn sich nur wenige Wörter unterschieden.

## [0.1.3] - 2026-12-04

### English

#### Changed
- Markdown files are read with a Markdown parser and compared as the text a reader sees: emphasis, link targets, escapes and table borders no longer appear as changes when a Markdown file is compared with a PDF, Word or text version. Numbered lists keep their numbers, bullet points are shown as `•`, and HTML and front matter are ignored.

### Deutsch

#### Geändert
- Markdown-Dateien werden mit einem Markdown-Parser gelesen und als der Text verglichen, den man beim Lesen sieht: Hervorhebungen, Linkziele, Escape-Zeichen und Tabellenstriche erscheinen nicht mehr als Änderung, wenn eine Markdown-Datei mit einer PDF-, Word- oder Textfassung verglichen wird. Nummerierte Listen behalten ihre Nummern, Aufzählungspunkte erscheinen als `•`, HTML und Front Matter werden übergangen.

## [0.1.2] - 2026-11-06

### English

#### Fixed
- The title bar no longer takes on the colors of the desktop background and stays neutral like the rest of the window.

### Deutsch

#### Behoben
- Die Titelleiste nimmt nicht mehr die Farben des Desktop-Hintergrunds an und bleibt neutral wie der Rest des Fensters.

## [0.1.1] - 2026-11-06

### English

#### Fixed
- When a project file is opened, garbled words in PDFs are repaired with the words of the other document as well, as they are when opening the files individually. Before, words such as `Änderungen` could appear as a change.

### Deutsch

#### Behoben
- Beim Öffnen einer Projektdatei werden verstümmelte Wörter in PDFs auch anhand der Wörter des anderen Dokuments repariert, so wie beim Öffnen der einzelnen Dateien. Vorher konnten Wörter wie `Änderungen` als Änderung erscheinen.

## [0.1.0] - 2026-11-06

### English

#### Added
- Compares two versions of a PDF, Word (DOCX), text or Markdown document and shows the differences side by side as a synopsis.
- Removes running headers, footers and page numbers, joins hyphenated words and repairs garbled words in PDFs, so layout differences are not reported as changes.
- Compares only a page range of a document if needed.
- The extracted text can be corrected by hand; corrections, page ranges and options are saved in a project file.
- Marks the changes next to the scroll bar and jumps from change to change.
- Exports the synopsis as a Word document.
- English and German user interface, light and dark mode, remembers the window size and position.
- Installer for the current user or all users that can associate `.synopio` project files with Synopio.

### Deutsch

#### Neu
- Vergleicht zwei Fassungen eines PDF-, Word- (DOCX), Text- oder Markdown-Dokuments und zeigt die Unterschiede nebeneinander als Synopse.
- Entfernt wiederkehrende Kopf- und Fußzeilen sowie Seitenzahlen, verbindet getrennte Wörter und repariert verstümmelte Wörter in PDFs, damit Layoutunterschiede nicht als Änderungen erscheinen.
- Vergleicht auf Wunsch nur einen Seitenbereich eines Dokuments.
- Der ausgelesene Text lässt sich von Hand korrigieren; Korrekturen, Seitenbereiche und Optionen werden in einer Projektdatei gespeichert.
- Markiert die Änderungen neben dem Scrollbalken und springt von Änderung zu Änderung.
- Exportiert die Synopse als Word-Dokument.
- Oberfläche auf Englisch und Deutsch, heller und dunkler Modus, merkt sich Fenstergröße und -position.
- Installer für den aktuellen Benutzer oder alle Benutzer, der `.synopio`-Projektdateien mit Synopio verknüpfen kann.
