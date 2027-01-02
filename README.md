# The source code of the Fancy Lighting mod for tModLoader

### [Steam Workshop Page](https://steamcommunity.com/sharedfiles/filedetails/?id=2822950837)
### [Terraria Community Forums Thread](https://forums.terraria.org/index.php?threads/fancy-lighting-mod.113067/)

This mod is not endorsed by the creators of either Terraria or tModLoader.

[EasyXnb](https://github.com/SuperAndyHero/EasyXnb) is required to build this mod. The EasyXnb config file can be found in the Effects directory.

## Mod.Call() API

View the [Mod.Call() API documentation](ModCallAPI.md) for mod developers.

## Latest Version

### v1.3.0 (2027-01-??)
- Added Sky Light Object Shading
- Added Sky Light Background Shading
- Added Water Reflections
- Sky Light Cloud Shading and Sky Light Normals Shading can now be enabled separately
- Decreased zoom when using ultrawide resolutions to match 16:9
  - This can be disabled using a new compatibility setting
- Decreased the default Normal Map Strength from 5 to 4
- Tweaked cloud shading
- Increased the default Cloud Shading Strength from 5 to 6
- Tweaked Fancy Atmosphere
- Made sunlight/moonlight slightly bluer when it is raining heavily and Fancy Sky Light Colors is enabled
- Optimized the Fancy Lighting Engine when using Ultra lighting quality
- Increased the Fancy Lighting Engine quality from High to Ultra in the High preset
- Made various optimizations to Smooth Lighting
- Fixed a bug with tile entity smooth lighting that caused relics to appear too bright
- Tweaked tile smooth lighting glow rendering to be slightly more accurate
- Fixed a bug that caused cave backgrounds to be too bright when using Smooth Lighting
- Fixed a bug that caused rain to affect the strength of Fancy Sky Light Shading even while in space
- Fixed a bug that caused Depth of Field to not automatically enable color lighting despite needing it
- Fixed a bug with starburst that occurred in the Abyss from Calamity Mod
- Fixed a bug with the GetConfigState mod calls that caused the state of the Fancy Atmosphere setting to be incorrectly reported
- Fixed a vanilla bug that caused walls to not be drawn near the edges of the world when using resolutions above 1920x1200
- The underworld background is now brightened in camera mode as well when using full HDR rendering
- Fixed some potential graphical glitches
