# AMS2 Overlay

[Português](README.pt-BR.md) · Part of [AMS2 ideas for Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza)

On-screen telemetry, TV graphics and lap analysis for Automobilista 2, read from the game's own shared memory. One small Windows program, nothing to install.

## How it started

Is the car ahead slower than me, or does it only look that way because of the slipstream? Does he have a penalty to serve? Will my fuel last? In the middle of a race, almost every decision depends on something I could not see. I started the overlay in November to have those answers without taking my eyes off the track.

A few days later the same data had a second use. My group broadcasts its races, and the game's image alone does not tell the viewer who is fighting for what. I drew everything again for people who watch: tower, battle, penalties, and a warning for whoever picks the camera when someone is on a good lap.

Then came the question of the day after: where did I lose time? The widgets show the moment and move on. So the overlay began to record every lap, and a page compares two of them corner by corner. It starts with a sentence, because reading telemetry graphs takes practice.

Everything comes from the shared memory the game already publishes, and nothing in the game's files is touched. What the game does not provide, such as the gap to each car, I work out from the time each one passes points ten metres apart. The first version used 27% of a processor core. Redrawing only what had changed brought it down to about 10%.

## What it does

| What | Why |
|---|---|
| **Relative and standings** with gaps, last lap, best lap and each driver's current penalty (DT, SG, warning, DSQ) | You see who still has a penalty to serve before deciding whether to defend the position |
| **Delta** with predicted lap and ideal lap (sum of best sectors) | Shows how much is left in the car, sector by sector, without leaving the track |
| **Fuel** estimated from the first lap, remembered per track and car | You know whether you reach the end before the first full stint |
| **Multi-page display** (relative, times, tyres, fuel, track, strategy) changed with the wheel's d-pad | Everything in one place without taking a hand off the wheel, in the style of the Le Mans Ultimate MFD |
| **Penalties** panel: drive-through, stop & go, warnings, invalid laps | A pending penalty stays on screen until it is served, so nobody is disqualified for missing a message |
| **TV graphics** on screen or as OBS pages: tower, focused driver with live sectors, battle, map, events, penalties, session bar | I broadcast league races and needed the gaps, the battles and the penalties on screen for the viewers |
| **"Improving lap" alert** in qualifying, when a driver starts sector 3 ahead of their own best | The director can switch the camera before the lap ends |
| **Lap analysis**: two laps compared corner by corner, with both cars on the track at the same moment | Says where the time was lost and why ("you braked 7 m earlier and went through 1 km/h slower") instead of leaving the driver to read graphs |

## The screens, one by one

The interface is in Brazilian Portuguese. All drivers and laps here are invented.

### While driving

Each box is a separate widget: you choose which ones to show and where. In the standings, the orange labels are pending penalties (`DT` drive-through, `SG` stop & go). In the delta, the last line is the ideal lap. In the fuel widget, "sobra 10.9 L" means that 10.9 L will be left at the end of the race.

![Driving widgets: standings, relative, delta, multi-page display, tyres, fuel, dash, inputs, damage and flag](docs/img/widgets-pilotagem.png)

### For the broadcast

The same data, drawn for viewers, on screen or in OBS. Standings and tower fill the side; the focused driver follows the camera; the improving lap alert tells the director who to show; battle, penalties and events appear when there is something to show.

![TV widgets: standings, tower, focused driver, improving lap alert, battle, penalties, events, map and session](docs/img/widgets-transmissao.png)

### After the race: lap analysis

Two laps side by side: the chosen one (blue) and the best (white). Read it from top to bottom:

1. **The sentence** says where the most time went: here, turn 7, 0.21 s, for braking 7 m earlier.
2. **The track** shows in orange where time was lost, with both cars at the same moment of the lap.
3. **The graphs** show the difference, speed, brake, throttle, steering and gear.
4. **The table** shows each turn: time lost, minimum speed and where you braked in each lap.

![Lap analysis at Interlagos, lap 2 against the best lap](docs/img/analise-de-voltas.png)

## What Reiza could bring to the base game

1. Penalty column in the standings and a permanent notice while a penalty is pending.
2. Relative, ideal lap and fuel to the end as native HUD elements.
3. Broadcast mode in the spectator view: tower, battle, focused driver with sectors.
4. Lap comparison after the session. The data already exists in the game; here it is 32 KB per lap.
5. In the shared memory: weather forecast, gap to each car, track edges, tyre data of other cars, penalties in seconds and track limit warnings. Today none of these is published.
6. Global shortcuts: while the game is in front, Windows shortcuts (including Print Screen and `RegisterHotKey`) stop working. I had to poll the keyboard to get around it.

## Download

In [Releases](https://github.com/GabrielForchesatto/ams2-overlay/releases/latest):

- `AMS2Overlay-5.9.zip`: the program with 31 track maps, the OBS pages and a sample lap file. Recommended.
- `AMS2Overlay.exe`: the program only. The widgets work; the OBS and lap analysis pages need the `transmissao` folder from the zip next to it.
- `Source code (zip)`: the whole project.

Windows 10 or 11. The .exe is not signed, so SmartScreen may warn on first run: **More info › Run anyway**.

## First use

1. In AMS2: **Options › System › Shared Memory = Project CARS 2**.
2. In AMS2: **Options › Video › Display mode = borderless window** (no overlay can show over exclusive full screen).
3. Open `AMS2Overlay.exe`, unlock the widgets (Ctrl+Q), drag them into place and lock again.
4. OBS: add a browser source with `http://localhost:8790/transmissao/index.html`, which lists every page.

## Samples

- [`amostras/voltas`](amostras/voltas): simulated laps at Interlagos. Copy the file into a `voltas` folder next to the .exe and open **Análise de voltas** on the Home page.
- [`transmissao/pilotos.exemplo.csv`](transmissao/pilotos.exemplo.csv): names, initials, numbers and colours for a league broadcast.
- [`mapas`](mapas): 31 track outlines learned from the cars' positions.

## Build and test

Uses the C# compiler that comes with Windows (.NET Framework 4). Nothing to install.

```powershell
.\compilar.ps1
.\tools\testar.ps1
```

Keep the project in a short path: the tests write files with long names and Windows stops at 260 characters. [`docs`](docs) has the architecture, every widget and the lessons learned (in Portuguese).

[`tools/gravador-replay`](tools/gravador-replay) is a separate recorder: with a replay playing, it saves the position and speed of **every** car to CSV, because the shared memory keeps publishing them.

## Good to know

- Cost: all widgets at once use about 10% of one core on a Ryzen 5 5600G at 2560 × 1440. The first version used 27%.
- Reads the shared memory only. It does not write to the game or change its files.
- It makes no internet connection. The OBS server answers only on this PC.
- The track view in the lap analysis was tested with simulated laps. The track edges are approximate, estimated from where the laps went.

## Licence

[MIT](LICENSE). Community project, not affiliated with Reiza Studios. Automobilista 2 and its trademarks belong to their owners.
