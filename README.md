# Smart Toll Plaza

[Paradox Mods • 0.9.4 beta](https://mods.paradoxplaza.com/mods/174451/Windows)

Build a toll plaza with manual barriers, automatic pass lanes or a mix of both. This Cities Skylines II code mod uses the base game and requires no paid DLC.

## 0.9.4 beta • Please use a separate save
This update has not been tested in game. The cover is an illustration. The models use procedural geometry. Lighting, vehicle clearance, stopping behavior and budget changes need in-game verification.

## Place or upgrade a plaza
1. Open Smart Toll Plaza and choose Pick road. Click a vehicle road and check the highlighted lanes at the segment midpoint.
2. Choose Manual, Auto pass or Mixed. Right-click to cancel road picking.
3. Open Lanes to change an existing site without removing it. Use the buttons above the lane list for presets or click a lane mode to cycle through its options. Freight requests stops for trucks and heavy freight.
4. Use Locate in the regular city camera. Numbered markers appear while the panel is open. Choose Balanced or High for nearby canopy lights.

Manual lanes have striped moving arms and illuminated TOLL signs. Automatic lanes use PASS signs and overhead scanners without a stop. Short lanes under 23 m, shared two-way lanes, transit-only lanes, roundabouts and steep approaches stay electronic or free. One restricted lane no longer forces the entire plaza into automatic mode. For the best clearance, choose a wide, straight road with empty shoulders. The mod does not widen roads, reroute drivers or close lanes.

## City money
City transfers start ON in a standard city. To disable them for the session, open Settings. Unlimited funds cities use estimates only. Rates vary by vehicle type. Emergency vehicles pass free. The mod credits the city directly without debiting individual drivers.

- Manual and freight lanes cost $36 per game day. Each paid stop costs $2.
- Automatic and free lanes cost $12 per game day. A paid electronic crossing costs $1.
- Faster gates add $12 per plaza per game day while manual gates are present.
- Upkeep accrues by game minute. Charges can exceed receipts. The Money tab separates operating results from changes recorded in the city balance. No separate line appears in the built-in budget report.

## Layouts
Choose Save layout before leaving. Restore layout in an empty session using the same city name. Up to 12 plazas share one local layout per city name. Counters reset on reload. Road edits may prevent restoration. Keep only one copy installed.

[Feedback and Skyve discussion](https://forum.paradoxplaza.com/forum/threads/smart-toll-plaza-beta.1957257/) • [Source](https://github.com/SrinadhBabu/SmartTollPlaza) • [Report an issue](https://github.com/SrinadhBabu/SmartTollPlaza/issues)

## Build from source

Use PowerShell 7 with the bundled Microsoft.CodeAnalysis assemblies and your own copy of Cities Skylines II. Run the following command from this directory, replacing the example path with your local game folder.

~~~powershell
.\Build.ps1 -Managed 'D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed'
~~~

The output is Package/SmartTollPlaza.dll. Game libraries are not redistributed. Build output may vary with compiler and game versions.

The local DLL submitted for version 0.9.4 has this SHA-256 checksum.

~~~text
2A799832D8F1D1AE2073318EC94420C37FAA578E0181494738B3C83768932C51
~~~

## Code guide

- System.cs handles road selection, vehicle detection, optional treasury changes and local storage.
- Ledger.cs handles billing, discounts and stop timing.
- Plaza.cs draws the dashboard and plaza models.

Layouts are written under ModsData/SmartTollPlaza in the game's persistent data folder. The mod has no network client or telemetry.


