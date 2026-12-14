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
| 4 | A game is a link; players are anonymous and recognised by a random key kept in the browser's local storage (header `X-Player-Token`) | No sign-up; reopening the tab resumes the seat, the first two keys claim the two seats |
| 5 | Both lists and the pick are stored on the server while typing; the opponent only gets the picked list, after both have picked. Picks can be switched until then, editing a list takes the pick back | Closing the tab loses nothing; the client sends one request at a time with its whole state, so requests cannot overtake each other |
| 6 | Little traffic: typing is sent after a 1.5 s pause (at once when it takes a pick back), the game is polled every 2 s (up to 8 s offline, not while the tab is hidden) and an unchanged game is answered with an empty 304. Unsent input stays in the browser until the server confirms it | Simple, no push channel needed; works with a bad connection |
| 7 | Concurrent writes use a version number on the game document | Two players joining or choosing at once must not overwrite each other |
| 8 | Daily Hangfire job deletes games older than 30 days | Links are throwaway |
| 9 | No sign-in at all, no admin area; the Hangfire dashboard exists only in the sync process, which listens inside the container | The site is fully anonymous; deviates from the template, which always has a login |
| 10 | Invite by QR code (generated in the browser with QRCoder) or copied link, in an overlay opened on demand that closes once the opponent joins; no NFC | Web pages cannot talk phone to phone, Web NFC only reads tags and is missing on iOS; the link never goes to a third party |
| 11 | Lists need no text, an empty one can be picked (with a hint). The lists typed last stay in the browser as the default of the next game, without a clear button. On phones the two lists are previews side by side that fly out at the top when tapped; after the reveal the opponent comes first | At the table a word like "Firebats" is enough; the same two lists are used over a tournament |

## Open points

- Replace the placeholder icons (`wwwroot/icon-*.png`, `favicon.svg`).
