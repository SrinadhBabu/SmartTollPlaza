# Smart Toll Plaza

[Paradox Mods • 0.9.2 beta](https://mods.paradoxplaza.com/mods/174451/Windows) | Cities Skylines II 1.7.x for Windows

Set tolls on existing roads without rebuilding your city. Choose booths for a stop, a gantry for moving traffic or digital collection where space is tight. No paid DLC or additional mods required by the code.

**Experimental release 0.9.2**  
This build has not been tested in game. Use a separate save. An earlier local build displayed pink materials. The rendering change is unverified. The cover is an illustration.

## Place a toll
Run the simulation, open Smart Toll Plaza at the upper left, select a road or center it on screen and choose Find road. Check the site marker before placing. Select the plaza number to cycle through your sites.

- Overview shows traffic, queues, operating costs and net income.
- Use Rates to set prices for cars, taxis, vans, buses, trucks and heavy freight. Emergency vehicles pass free.
- Use Lanes to change how each lane collects tolls. Booth plazas offer stop, trucks stop, electronic and free passage.
- Settings controls peak pricing, frequent driver discounts, optional payment failures and city treasury transfers. Treasury starts off. Transfers apply simulated net revenue without deducting individual driver funds.

## Roads and limits
Designed for streets and highways with eligible car lanes, including one-way, two-way and public transport roads. Short, steep, curved and shared-lane segments may use digital tolls only, with no physical structure. Choose a straight segment at least 44 metres long with clear shoulders for booths. No pedestrian-only paths, runways, forbidden lanes or segments shorter than 6 metres. Models may overlap roadside objects. Traffic stops and counting on very short sections may be unreliable. No toll-aware routing or actual lane closure.

## Saving
Up to 12 sites. Choose Save city layout before leaving. Restore layout after loading the city with the simulation running. One local layout per city name, shared across saves. Statistics reset. Edited roads may block restoration. Avoid running multiple toll mods together.

## Source and feedback
[Browse the source and build instructions](https://github.com/SrinadhBabu/SmartTollPlaza). [Report an issue](https://github.com/SrinadhBabu/SmartTollPlaza/issues) with the road type, game version and steps to reproduce it. Avoid sharing personal data.

## Build from source

Use PowerShell 7 with the bundled Microsoft.CodeAnalysis assemblies and your own copy of Cities Skylines II. Run the following command from this directory, replacing the example path with your local game folder.

~~~powershell
.\Build.ps1 -Managed 'D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed'
~~~

The output is Package/SmartTollPlaza.dll. Game libraries are not redistributed. Build output may vary with compiler and game versions.

The local DLL submitted for version 0.9.2 has this SHA-256 checksum.

~~~text
958B05B294F213AE132406F7B2A4F96986E31E2F307E733B093E014AFC3360DD
~~~

## Code guide

- System.cs handles road selection, vehicle detection, optional treasury changes and local storage.
- Ledger.cs handles billing, discounts and stop timing.
- Plaza.cs draws the dashboard and plaza models.

Layouts are written under ModsData/SmartTollPlaza in the game's persistent data folder. The mod has no network client or telemetry.
