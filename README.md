# Smart Toll Plaza 0.9.7 • Cities: Skylines II • Untested beta

Build manual booths, automatic gates or free-flow scanners on existing roads. Set prices by vehicle type and track traffic, operating costs and city transfers.

## 0.9.7 bug fixes
- More tools and Main no longer overlap the draggable title. Select a plaza and open More tools to reach Design, Traffic, Passes, Reports and Network.
- Locate supports the gameplay and orbit cameras. Exit cinematic view before using it.
- Both directions now share one crossing line. Split lane segments no longer get separate rows of booths. Bicycle-only, virtual and lane-group paths are excluded.
- Placement warns about nearby tolls. Leave 100 m along the same stretch of road. The spacing check estimates road continuity from alignment and adjacent segments.
- Restore keeps the first conflicting plaza and reports skipped sites. Review the layout before saving. Saving keeps the previous layout as a .bak file.
- Canceling relocation clears the pending move. Map markers no longer intercept road picking.
- Compiled without gameplay testing. Check placement and lane settings on a separate save.

## What changed in 0.9.6
- Added two 4096 × 4096 textures for metal panels and cast concrete, plus roof seams and foundation bolts.
- Reduced canopy lighting from 2,600 to 680 lumens per lane. Removed glow from painted barriers and road stripes to reduce glare.
- Added gate signals on both faces of each canopy. The front shows the base car fare and the rear shows the lane number.
- Added early-opening barriers to eligible Auto pass lanes in both directions. Express, Free, Bus pass, Scanner and restricted electronic lanes remain barrier-free.

## Install or update
Subscribe on Paradox Mods and enable Smart Toll Plaza in your active playset. Existing subscribers can keep their subscription. Check that the installed version is 0.9.7 and disable duplicate local copies. Back up your layout and use a separate city save.

## Known limitations
Compiled and packaged without gameplay testing. The 4K surfaces require BC1 support and a compatible game material. The models use procedural geometry. The cover is illustrative. Lighting, vehicle clearance and traffic behavior remain unverified.

## Placement and management
Choose Pick road, click a road, then confirm Manual, Auto pass or Mixed. The 3D preview shows a sample layout near the segment midpoint. Road geometry determines the number of usable vehicle lanes. Long straight roads with clear shoulders work best. Short, shared or steep lanes and some transit lanes only allow electronic collection or exemptions. No intersection, terrain, sidewalk or bridge clearance check. The model can overlap trees, medians or adjacent buildings.

Lanes cycles through Auto pass, Manual, Freight (trucks stop), Free, Bus pass (buses free) and Express (no speed cap). Emergency vehicles are exempt. The automated approach cap starts at 30 km/h. Manual gates request a stop. Green and red signs reflect gate state. A light strip flashes on collection. Nearby spotlights run from 18:00 to 06:00 at Balanced or High detail.

## More tools
- Design offers five procedural variations, color presets, a plaza name, solar panels, an optional office and relocation. Scanner sets lanes to express. Leave around six metres clear for the decorative office. Move preserves the account and policies and uses the new layout you choose.
- Traffic offers a wet weather speed reduction, queue relief at three slow vehicles per lane, peak automatic collection by direction and optional daily maintenance. Maintenance releases one lane for free passage from 02:00 to 03:00. These controls change payment and speed behavior only. They do not add, reverse, physically close or reserve road lanes or change route selection.
- Passes offers a monthly car/taxi cap of ten base fares per vehicle and plaza, resident and electric discounts, a return discount on an opposite crossing at the same consecutive site within 24 hours, and a congestion surcharge. Distance adds $1 per rounded kilometre since the last different plaza within 24 hours, capped at 250 km. The mod checks the vehicle odometer first and falls back to direct distance when missing or implausible. The panel counts fallbacks. Optional simulated failures can add a simulated $25 fine. No tickets are issued to citizens.
- Reports shows costs, revenue and traffic by period, 30 completed days of history, a daily expense breakdown and estimated recovery using session net income and elapsed completed days. Network shows relative plaza positions, live queue colors and a clickable session profit ranking.

## City funds
Transfers start enabled. Construction costs $500 per lane, relocation $250 per move, booked at the next simulation update. Daily costs include $8 maintenance and $4 power per lane ($1 with solar), $24 staff per manual or freight lane, $24 for an office and $12 for optional faster gates when staffed lanes exist. Paid transactions cost $2 manual or $1 electronic. Money shows actual balance changes separately. Unlimited funds and disabled transfers use estimates. No driver deductions or native budget line. Treasury behavior, lights, placement, traffic and shader compatibility require in-game verification.

## Local layouts
Select Save layout before leaving. Restore layout in an empty session in the same city. One local file per city name, up to 12 plazas. Reads 0.9.4 through 0.9.6 layouts. Saving replaces the file in the new format. Back up old layouts before saving. City edits may prevent restore. Counters, travel and pass history are session-only. Tracking is bounded to 65,536 recent vehicles across the network and 32,768 monthly cap entries per plaza.

[Feedback](https://forum.paradoxplaza.com/forum/threads/smart-toll-plaza-beta.1957257/) • [Project](https://github.com/SrinadhBabu/SmartTollPlaza)

## Build
Run Build.ps1 in PowerShell 7 with -Managed pointing to Cities2_Data\Managed. Surfaces.cs generates the two texture maps during the build. The output is Package\SmartTollPlaza.dll.
