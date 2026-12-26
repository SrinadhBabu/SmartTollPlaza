# Smart Toll Plaza

[Paradox Mods • 0.9.3 beta](https://mods.paradoxplaza.com/mods/174451/Windows) | Cities Skylines II 1.7.x for Windows

Place toll booths and electronic gantries on existing roads in Cities Skylines II. No paid DLC or extra mods required by the code.

## Getting started
Open Smart Toll Plaza near the top left. Choose Pick road and click anywhere along a vehicle road. Check the highlighted lane positions at the segment midpoint. Confirm booths or a gantry. Short, steep, shared or curved sections may offer a compact sensor only. Right-click to cancel picking.

Select a numbered toll marker to open its controls. Use Locate at the bottom of the dashboard with the standard city camera to center the view. The simulation must run to count traffic.

## Managing tolls
- Overview shows vehicles, revenue, costs and queues.
- Rates controls prices by vehicle type. Emergency vehicles pass free.
- Lanes lets you change how each lane collects payment.
- Settings includes peak pricing, discounts and optional city treasury transfers. Drivers do not lose individual funds.

## Saving and compatibility
Save city layout manually before leaving. Restore layout in an empty session using the same city name. This stores up to 12 sites locally, with one layout per city name. Statistics reset. Road edits can prevent restoration. Keep only one copy installed.

## Beta 0.9.3
Untested in game. Use a separate save. The cover is an illustration. Rendering, overlap with scenery and traffic stops remain unverified. Markers are independent of the 3D materials. Vehicle lanes are required. Segments under 6 m, runways and pedestrian-only roads are unsupported. Very short roads may miss vehicles. No automatic widening or toll-aware routing.

[Share feedback](https://forum.paradoxplaza.com/forum/threads/smart-toll-plaza-beta.1957257/) or [report a problem](https://github.com/SrinadhBabu/SmartTollPlaza/issues) with the road type and game version.

## Build from source

Use PowerShell 7 with the bundled Microsoft.CodeAnalysis assemblies and your own copy of Cities Skylines II. Run the following command from this directory, replacing the example path with your local game folder.

~~~powershell
.\Build.ps1 -Managed 'D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed'
~~~

The output is Package/SmartTollPlaza.dll. Game libraries are not redistributed. Build output may vary with compiler and game versions.

The local DLL submitted for version 0.9.3 has this SHA-256 checksum.

~~~text
79D82DC2757DC057C598E89FA7D5A5E89075750DEEDE7EBA4081882D11C0E80C
~~~

## Code guide

- System.cs handles road selection, vehicle detection, optional treasury changes and local storage.
- Ledger.cs handles billing, discounts and stop timing.
- Plaza.cs draws the dashboard and plaza models.

Layouts are written under ModsData/SmartTollPlaza in the game's persistent data folder. The mod has no network client or telemetry.

