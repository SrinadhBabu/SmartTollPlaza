# Smart Toll Plaza 0.9.5 • Untested beta for Cities: Skylines II

Compiled against the installed game assemblies. No gameplay testing. Use a separate save. The cover is illustrative. Do not load two versions together.

## Placement and management
Choose Pick road, click a road, then confirm Manual, Auto pass or Mixed. The 3D preview shows a sample layout at the segment midpoint. Road geometry determines the number of usable vehicle lanes. Long straight roads with clear shoulders work best. Short, shared or steep lanes and some transit lanes only allow electronic collection or exemptions. No intersection, terrain, sidewalk or bridge clearance check. The model can overlap trees, medians or adjacent buildings.

Lanes cycles through Auto pass, Manual, Freight (trucks stop), Free, Bus pass (buses free) and Express (no speed cap). Emergency vehicles are exempt. The automated approach cap starts at 30 km/h. Manual gates request a stop. The overhead number shows the base car price. Green and red signs reflect gate state. A light strip flashes on collection. Nearby spotlights run from 18:00 to 06:00 at Balanced or High detail.

## More tools
- Design offers five procedural variations, color presets, a plaza name, solar panels, an optional office and relocation. Scanner sets lanes to express. Leave around six metres clear for the decorative office. Move preserves the account and policies and uses the new layout you choose.
- Traffic offers a wet weather speed reduction, queue relief at three slow vehicles per lane, peak automatic collection by direction and optional daily maintenance. Maintenance releases one lane for free passage from 02:00 to 03:00. These controls change payment and speed behavior only. They do not add, reverse, physically close or reserve road lanes or change route selection.
- Passes offers a monthly car/taxi cap of ten base fares per vehicle and plaza, resident and electric discounts, a return discount on an opposite crossing at the same consecutive site within 24 hours, and a congestion surcharge. Distance adds $1 per rounded kilometre since the last different plaza within 24 hours, capped at 250 km. The mod checks the vehicle odometer first and falls back to direct distance when missing or implausible. The panel counts fallbacks. Optional simulated failures can add a simulated $25 fine. No tickets are issued to citizens.
- Reports shows costs, revenue and traffic by period, 30 completed days of history, a daily expense breakdown and estimated recovery using session net income and elapsed completed days. Network shows relative plaza positions, live queue colors and a clickable session profit ranking.

## City funds
Transfers start enabled. Construction costs $500 per lane, relocation $250 per move, booked at the next simulation update. Daily costs include $8 maintenance and $4 power per lane ($1 with solar), $24 staff per manual or freight lane, $24 for an office and $12 for optional faster gates when staffed lanes exist. Paid transactions cost $2 manual or $1 electronic. Money shows actual balance changes separately. Unlimited funds and disabled transfers use estimates. No driver deductions or native budget line. Treasury behavior, lights, placement, traffic and shader compatibility require in-game verification.

## Local layouts
Select Save layout before leaving. Restore layout in an empty session in the same city. One local file per city name, up to 12 plazas. Reads 0.9.4 layouts. Saving replaces the file in the new format. Back up old layouts before saving. City edits may prevent restore. Counters, travel and pass history are session-only. Tracking is bounded to 65,536 recent vehicles across the network and 32,768 monthly cap entries per plaza.

[Feedback](https://forum.paradoxplaza.com/forum/threads/smart-toll-plaza-beta.1957257/) • [Project](https://github.com/SrinadhBabu/SmartTollPlaza)

## Build
Run Build.ps1 in PowerShell 7 with -Managed pointing to Cities2_Data\Managed. The output is Package\SmartTollPlaza.dll.
