# Back Row

A chair. Sit in it and see your slide the way that chair sees it.

Back Row takes a slide, a room and a seat, and draws what a person in that seat sees: smaller letters, a slanted screen, heads in the way. It counts the seats that can read every line and tells you whether size or heads are the problem.

New project, begun on December 27, 2026, for UNO TANK. Made with [Uno Platform](https://platform.uno).

## Definitions

- **Clear**: small letters look at least twice as tall as the smallest these eyes can make out.
- **Hard**: they can be made out, with effort.
- **Too small**: they can't.
- **Behind a head**: more than 30% of the line is covered by people sitting in front.

The smallest letter for 20/20 sight is five minutes of arc, as on an eye chart. A small letter is taken as half the type size, and a slide as 540 points tall. See `src/Backrow.Core/Reading.cs`.

Not included: glare, weak projectors, low contrast. A picture of your slide is shown from the seat, but its text isn't read; type the lines you want judged.

## Layout of the repository

- `src/Backrow.Core`: rooms, slides, sight, links. Plain .NET.
- `src/Backrow`: the Uno Platform app. `Views/ViewCanvas.cs` draws the view, `Views/SeatsCanvas.cs` the seats.
- `tests/Backrow.Core.Tests`: eight tests, `dotnet test`.

## Build

Needs the .NET 10 SDK, and the `wasm-tools` workload for the browser.

```
cd src/Backrow
dotnet run -f net10.0-desktop
dotnet publish -f net10.0-browserwasm -c Release -o publish -p:WasmShellWebAppBasePath=./
```

The second command puts a static site in `publish/wwwroot`.

## Tools and licences

Written with Claude Code (Claude Opus 5.6) and the Uno Platform docs MCP. Nothing in the app calls a model or a server.

MIT, see `LICENSE`. Zilla Slab, IBM Plex Sans and IBM Plex Mono are under the SIL Open Font License, see `licenses`.
