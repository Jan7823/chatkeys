# ChatKeys

Autokorrektur für den Twitch-Chat. Für Windows, in Chatterino und auf twitch.tv im Browser.

**[ChatKeys herunterladen](https://github.com/Jan7823/chatkeys/releases/latest/download/ChatKeys-win-Setup.exe)** (kostenlos, für Windows 10 und 11 mit 64 Bit)

![ChatKeys schlägt beim Tippen „Weihnachten“ vor](bilder/weihnachten.png)

## Was es macht

- **Wörter vorschlagen:** `Weihna`, dann Tab: `Weihnachten`
- **Tippfehler verbessern:** `vieleicht` wird mit der Leertaste zu `vielleicht`
- **Auf den Satz achten:** `ich warte seid gestern` wird zu `ich warte seit gestern`, dazu das/dass, den/dem, Kommas und mehr
- **Emotes in Ruhe lassen:** ChatKeys kennt die Emotes vom offenen Channel (7TV, BTTV, FFZ, Twitch). Tab geht bei Emotes wie immer an den Chat
- **Kürzel:** zum Beispiel `wsn` und Tab für `wideSpeedNod`
- **Pings:** Pingt dich jemand, stehen die Namen gleich zum Tabben bereit
- **Deutsch und Englisch:** wird für jeden Channel erkannt und lässt sich fest einstellen

## Installieren

1. [Setup herunterladen](https://github.com/Jan7823/chatkeys/releases/latest/download/ChatKeys-win-Setup.exe) und doppelklicken.
2. Windows zeigt vielleicht „Der Computer wurde durch Windows geschützt“, weil das Setup keine gekaufte Signatur hat. Dann auf „Weitere Informationen“ und „Trotzdem ausführen“ klicken.
3. ChatKeys fragt kurz nach deinem Twitch-Namen und der Sprache. Ein Login braucht es nicht.

Danach findest du ChatKeys im Startmenü. Schließt du das Fenster, läuft es unten rechts neben der Uhr weiter. Neue Versionen installierst du mit einem Klick in der App. Entfernen geht wie bei jeder App über die Windows-Einstellungen.

## Tasten

| Taste | Was passiert |
|---|---|
| Tab | nimmt genau das, was in der Leiste gelb ist. Nochmal Tab nimmt das Nächste |
| Leertaste | verbessert das Wort, wenn es falsch ist |
| Rücktaste | direkt nach einer Verbesserung: macht sie rückgängig |
| Strg + Leertaste | nimmt das Wort, wenn Tab gerade einem Emote gehört |
| Esc | blendet die Leiste aus |

Eine Wellenlinie heißt: Hier stimmt wohl etwas nicht, ChatKeys ist sich aber nicht sicher genug, um es selbst zu ändern.

## Datenschutz

- Was du tippst, bleibt auf deinem PC. Es wird nicht gespeichert und nicht verschickt.
- ChatKeys schaut nur auf das Chatfeld in Chatterino und auf Twitch.
- Für die Pings liest ChatKeys den offenen Chat anonym mit, ohne deinen Account.
- Aus Chatterino liest es nur deine Highlights und Nutzernamen, keine Zugangsdaten.
- Ins Internet gehen sonst nur Fragen nach Emotes (7TV, BetterTTV, FrankerFaceZ, ivr.fi, Twitch) und nach Updates (GitHub).
- Einstellungen und Sicherungen liegen in `%APPDATA%\ChatKeys`. Fehlerberichte bleiben auf deinem PC, bis du selbst einen meldest.

## Gut zu wissen

- Im Browser ist es mit Chrome getestet. Edge, Brave, Opera, Vivaldi, Firefox und Zen sind vorgesehen, aber noch nicht getestet.
- Wird dir ein Wort falsch verbessert? Hol es zweimal mit der Rücktaste zurück, dann merkt ChatKeys es sich.
- Etwas geht nicht? [Hier melden](https://github.com/Jan7823/chatkeys/issues/new)

## Lizenzen

ChatKeys benutzt freie Wörterlisten. Sie liegen in [`woerter`](woerter), das Skript dazu in [`wortlisten`](wortlisten), die Lizenzen in [`lizenzen`](lizenzen/LIESMICH.txt).

ChatKeys gehört nicht zu Twitch, Chatterino, 7TV, BetterTTV oder FrankerFaceZ.
