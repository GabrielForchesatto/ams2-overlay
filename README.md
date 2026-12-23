# AMS2 Overlay

[Português](README.pt-BR.md) · Part of [AMS2 ideas for Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza)

On-screen telemetry, TV graphics and lap analysis for Automobilista 2, read from the game's own shared memory. One small Windows program, nothing to install.

## What it solves

Puts on screen the information used to decide pace, strategy and overtakes. The same data feeds the broadcast graphics and the lap analysis after the session.

## Features

| Feature | Description |
|---|---|
| **Relative** | Cars ahead and behind on track, with the gap in seconds |
| **Standings** | Gap, last lap, best lap and current penalty of each driver (DT, SG, warning, DSQ) |
| **Delta** | Difference to the best lap, predicted lap and ideal lap (sum of the best sectors) |
| **Fuel** | Consumption per lap, laps left, and litres left over or missing at the end. The estimate starts on the first lap, and consumption is saved per track and car |
| **Pedals** | Brake, throttle and clutch history. The brake line turns yellow while the ABS is active |
| **Dash** | Gear, speed, revs, shift light, brake balance, and ABS and TC level |
| **Multi-page display** | Relative, times, tyres, fuel, track and strategy in the same space, changed with the wheel's d-pad |
| **Penalties** | Drive-through, stop & go, warnings and invalid laps. A pending penalty stays on screen until it is served |
| **TV graphics** | Tower, focused driver with live sectors, battle, events, penalties and session bar, on screen or as OBS pages |
| **Improving lap alert** | In qualifying, points out a driver who starts sector 3 ahead of their own best lap |
| **Lap analysis** | Two laps compared corner by corner: time lost, braking point, minimum speed, pedals, steering and gear |

## Screens

The interface is in Brazilian Portuguese. All drivers and laps here are invented.

### While driving

Each box is a separate widget: you choose which ones to show and where. In the standings, the orange labels are pending penalties (`DT` drive-through, `SG` stop & go). In the delta, the last line is the ideal lap. In the fuel widget, "sobra 10.9 L" means that 10.9 L will be left at the end of the race.

![Driving widgets: standings, relative, delta, multi-page display, tyres, fuel, dash, inputs, damage and flag](docs/img/widgets-pilotagem.png)

### For the broadcast

The same data as graphics for viewers, on screen or in OBS. Standings and tower fill the side. The focused driver follows the camera. The improving lap alert, battle, penalties and events appear only when there is something to show.

![TV widgets: standings, tower, focused driver, improving lap alert, battle, penalties, events and session](docs/img/widgets-transmissao.png)

### After the race: lap analysis

Compares the chosen lap (blue) with the best one (white):

1. **The sentence** says where the most time went: here, turn 7, 0.21 s, for braking 7 m earlier.
2. **The track** shows in orange where time was lost, with both cars at the same moment of the lap.
3. **The graphs** show the difference, speed, brake, throttle, steering and gear.
4. **The table** shows each turn: time lost, minimum speed and where you braked in each lap.

![Lap analysis at Interlagos, lap 2 against the best lap](docs/img/analise-de-voltas.png)

## Suggestions for the base game

1. Penalty column in the standings and a permanent notice while a penalty is pending.
2. Relative, ideal lap and fuel to the end as native HUD elements.
3. Broadcast mode in the spectator view: tower, battle, focused driver with sectors.
4. Lap comparison after the session. The data already exists in the game; here it is 32 KB per lap.
5. In the shared memory: weather forecast, gap to each car, track edges, tyre data of other cars, penalties in seconds and track limit warnings. Today none of these is published.
6. Global shortcuts: while the game is in front, Windows shortcuts stop working, including Print Screen and `RegisterHotKey`. The overlay has to read the keyboard directly.

## Download

In [Releases](https://github.com/GabrielForchesatto/ams2-overlay/releases/latest):

- `AMS2Overlay.exe`: the complete program in a single file, with nothing to extract. Recommended.
- `AMS2Overlay-5.9.2.zip`: the same program with 31 track outlines for the widget preview in the panel, a sample lap file and the OBS pages for people who want to edit them.
- `Source code (zip)`: the whole project.

Windows 10 or 11. The .exe is not signed, so SmartScreen may warn on first run: **More info › Run anyway**.

## First use

1. In AMS2: **Options › System › Shared Memory = Project CARS 2**.
2. In AMS2: **Options › Video › Display mode = borderless window** (no overlay can show over exclusive full screen).
3. Open `AMS2Overlay.exe`, unlock the widgets (Ctrl+Q), drag them into place and lock again.
4. **Only if you live stream**: in OBS, add a browser source with `http://localhost:8790/transmissao/index.html`, which lists every page.

## Samples

- [`amostras/voltas`](amostras/voltas): simulated laps at Interlagos. Copy the file into a `voltas` folder next to the .exe and open **Análise de voltas** on the Home page.
- [`transmissao/pilotos.exemplo.csv`](transmissao/pilotos.exemplo.csv): names, initials, numbers and colours for a league broadcast.
- [`mapas`](mapas): 31 track outlines learned from the cars' positions. The widget preview in the panel uses the one of the last track played.

## Build and test

Uses the C# compiler that comes with Windows (.NET Framework 4). Nothing to install.

```powershell
.\compilar.ps1
.\tools\testar.ps1
```

Keep the project in a short path: the tests write files with long names and Windows stops at 260 characters. [`docs`](docs) has the architecture, every widget and the lessons learned (in Portuguese).

[`tools/gravador-replay`](tools/gravador-replay) is a separate recorder: with a replay playing, it saves the position and speed of **every** car to CSV, because the shared memory keeps publishing them.

## Good to know

- Cost: all widgets at once use about 10% of one processor core on a Ryzen 5 5600G at 2560 × 1440.
- Reads the shared memory only.
- It makes no internet connection. The OBS server answers only on this PC.
- The track view in the lap analysis was tested with simulated laps. The track edges are approximate, estimated from where the laps went.

## Licence

[MIT](LICENSE). Community project, not affiliated with Reiza Studios. Automobilista 2 and its trademarks belong to their owners.
