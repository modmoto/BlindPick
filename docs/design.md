# BlindPick – Design

## Purpose

Two players each write two lists, lock in one blindly, and both chosen lists are revealed once both have chosen.

## Architecture

Hexagonal (ports & adapters). UI is replaceable, the API is the only interface.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | Blazor WebAssembly PWA, hosted by the REST project | One origin, one deployment, works offline |
| 2 | MongoDB for data and Hangfire jobs | One database to run and back up |
| 3 | Separate sync process, same container | Slow or failing syncs do not affect the API |
| 4 | A game is a link; a player is recognised by a random key kept in the browser's local storage (header `X-Player-Token`) and, when signed in, by the account | No sign-up needed; reopening the tab resumes the seat, an account resumes it on every device |
| 5 | Both lists and the pick are stored on the server while typing; the opponent only gets the picked list, after both have picked. Picks can be switched until then, editing a list takes the pick back | Closing the tab loses nothing; the client sends one request at a time with its whole state, so requests cannot overtake each other |
| 6 | Little traffic: typing is sent after a 1.5 s pause (at once when it takes a pick back), the game is polled every 2 s (up to 8 s offline, not while the tab is hidden) and an unchanged game is answered with an empty 304. Unsent input stays in the browser until the server confirms it | Simple, no push channel needed; works with a bad connection |
| 7 | Concurrent writes use a version number on the game document | Two players joining or choosing at once must not overwrite each other |
| 8 | Daily Hangfire job deletes anonymous games older than 30 days; games with a signed-in player are kept | Links are throwaway, "My picks" is not |
| 9 | Sign-in with the shared identity provider is optional and only adds "My picks"; no admin area, the Hangfire dashboard exists only in the sync process | Open the own picks from other devices without forcing anyone to sign up |
| 10 | Invite by QR code (generated in the browser with QRCoder) or copied link, in an overlay opened on demand that closes once the opponent joins; no NFC | Web pages cannot talk phone to phone, Web NFC only reads tags and is missing on iOS; the link never goes to a third party |
| 11 | Lists need no text, an empty one can be picked (with a hint). The lists typed last stay in the browser as the default of the next game, without a clear button. On phones the two lists are previews side by side that fly out at the top when tapped; after the reveal the opponent comes first | At the table a word like "Firebats" is enough; the same two lists are used over a tournament |
| 12 | Signing in takes the anonymous seats of this browser into the account (when a game is joined, and for all stored keys after sign-in). An account never holds both seats of a game | A pick made before signing in by accident is not lost |
| 13 | A device without unsent input takes over the lists and the pick from the server | The same account can have a game open on two devices |

## Open points

- Replace the placeholder icons (`wwwroot/icon-*.png`, `favicon.svg`).
