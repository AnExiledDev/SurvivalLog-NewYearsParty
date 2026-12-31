# New Year's Party settings

Settings live in `BepInEx\config\com.dev.survivallog.newyearsparty.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

## Prices

| Setting | Default | What it does |
| --- | --- | --- |
| `CostPercent` | `100` | What this mod's decorations cost in scraps, as a percent. 50 is half price and 200 is double. Each scrap in the price stays between 1 and 99. Any value from `10` to `500`. |
| `WallpaperScraps` | `2` | How much Scrap Paper each wall costs when you put up one of this mod's wallpapers. 0 makes them free. Any value from `0` to `99`. |
| `FloorScraps` | `2` | How many Wood Chips each floor costs when you lay one of this mod's floors. 0 makes them free. Any value from `0` to `99`. |

## Fireworks

| Setting | Default | What it does |
| --- | --- | --- |
| `FountainSeconds` | `24` | How many seconds a fountain burns once you light it. Any value from `8` to `120`. |
| `SparklerSeconds` | `40` | How many seconds the sparklers burn once you light them. People nearby wave theirs for as long. Any value from `10` to `300`. |
| `SparkPercent` | `100` | How many sparks the fireworks draw, as a percent. Lower it if the game slows down while they burn. Any value from `10` to `100`. |
| `Volume` | `60` | How loud the fireworks are, as a percent. The game's sound effects volume changes them too. 0 is silent. Any value from `0` to `100`. |

## Sparklers

| Setting | Default | What it does |
| --- | --- | --- |
| `WaveMeters` | `6` | How close people have to be to lit sparklers to join in, in meters. Any value from `1` to `20`. |
| `PeopleWave` | `true` | People at home who stand near lit sparklers wave sparklers of their own. It is only for show and does not interrupt what they are doing. |

## Mirror ball

| Setting | Default | What it does |
| --- | --- | --- |
| `LightPercent` | `100` | How bright the spots of light from the mirror ball are, as a percent. 0 turns them off. Any value from `0` to `200`. |

## Furniture looks

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Adds two New Year looks for 16 kinds of furniture to the Renovation tab of Planning Mode. They are free. Turning this off puts the furniture in your home back to its normal look. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove New Year's Party, then load your save. This mod's wallpapers, floors and furniture looks go back to normal. Decorations you placed are saved as the game's Yoga Mats and Collage Photo Frames, so they are already safe. Then save the game, quit, and remove NewYearsParty.dll. LogOutput.log lists what was changed. Turning this off again does not bring the wallpapers, floors and looks back. |
