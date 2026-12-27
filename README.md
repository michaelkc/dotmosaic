# Dot mosaic maker

Turns a photo into a mosaic of the 1×1 LEGO dots you own, and saves it as a model for BrickLink Studio.
Everything runs in the browser. Photos are never uploaded.

## Run it

You need the .NET 10 SDK.

    dotnet run --project src/DotMosaic.Web
    dotnet test

## How it is split

- `src/DotMosaic.Core` is the engine: matching, stock, the preview picture and the Studio export. It has no UI and no package dependencies.
- `src/DotMosaic.Web` is the Blazor WebAssembly front end. It collects input, calls `MosaicEngine.BuildAsync` in a web worker (`MosaicWorker.cs`, `js/worker.js`) so that the page stays quick, and shows the result.
- `tests/DotMosaic.Core.Tests` tests the engine.
- `samples` holds one exported model in both file formats.

## How dots are chosen

1. Each stud of the photo is compared with every dot you own, in every rotation. The baseplate color counts wherever the dot leaves a gap.
2. Dots are then shared out so that the whole picture has the lowest total color error your quantities allow. A stud stays bare only when you have run out of dots.

Colors are compared in Oklab. Color codes and values come from LDraw's `LDConfig.ldr`.
The colors offered for each shape are the known ones on BrickLink, read once on 2026-12-27 and stored in `Colors.cs`. The app never contacts BrickLink.
Transparent dots are matched as an estimated blend with the baseplate color.

Seen from above, the slopes (49307 and 54200) cover a stud just like a square tile, so tiles are used first when both fit equally well.
All curved slopes arch between the front and back edges, and all 54200 slopes have their high side at the bottom of the picture. You can turn them in Studio.

"White with print" is one made-up color for all white square and round 1×1 tiles with a print. It is matched as a slightly darker white and exported as plain white tiles.

The "every shape and color" switch in the app uses `Inventory.Everything`: all tiles and slopes in all their known colors, without limits.

## The files

- `.ldr` is plain LDraw text, which Studio can open or import.
- `.io` is a zip with the same LDraw text as `model.ldr`, a thumbnail and Studio's small info file. The format has no public specification.

The baseplates are the first building step, and each row of dots is one more.

## Not included

Heart tiles (39739) stick out over the neighboring studs in LDraw's model of them, so they cannot sit in a filled grid. Dots larger than 1×1 are not supported yet.

## Put it on a website

Every push to `main` runs the tests and publishes the app to https://michaelkc.github.io/dotmosaic/ (`.github/workflows/pages.yml`).

To host it somewhere else, run `dotnet publish src/DotMosaic.Web -c Release -o out` and upload `out/wwwroot`. In a subfolder, change `<base href="/" />` in `index.html` to that folder.

`wwwroot/kiln` is a copy of the Kiln styling from michaelkc.github.io. Its fonts are under the SIL Open Font License.
