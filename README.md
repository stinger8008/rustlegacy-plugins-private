# Rust Legacy plugins

Source code of the plugins written for a Rust Legacy server on s&box. This repo is private, please do not share the code.

| | |
| --- | --- |
| ![Apache](images/apache_flying.jpg) | ![BTR patrol](images/btr_road.jpg) |
| ![Zombies](images/zombies_town.jpg) | ![Stone house](images/stone_house.jpg) |
| ![Vehicle Workbench in a garage](images/garage_inside.jpg) | ![Barber](images/barber_characters.jpg) |
| ![Radiation zone with placed buildings](images/rad_zone.jpg) | ![Road wreck with a loot crate](images/road_wreck.jpg) |

## Models, materials, props and sounds
Everything is in the Workshop addon: **[Rust Legacy Apache](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662)**

This repo holds the code only. Where each model comes from: [CREDITS.md](CREDITS.md).

## Model paths
The code looks for models at `models/...` and `sounds/...`. To use your own, put them at the same path or change the path in the plugin's settings. For some plugins, such as ZombieHorde and Barber, the animation names and bones must match too.

## Plugins
| Plugin | What it is | Needs its own models or sounds |
| --- | --- | --- |
| [ApacheHeli](plugins/ApacheHeli/) | Apache helicopter | Yes |
| [BtrDevriye](plugins/BtrDevriye/) | BTR patrol (APC) | Yes |
| [RoketAtar](plugins/RoketAtar/) | Rocket launcher (RPG-7) | Yes |
| [ZombieHorde](plugins/ZombieHorde/) | Zombie hordes | Yes |
| [ZombieSkin](plugins/ZombieSkin/) | Zombie models | Yes |
| [Barber](plugins/Barber/) | Barber | Yes |
| [StoneBuild](plugins/StoneBuild/) | Stone building pieces | Yes |
| [Garage](plugins/Garage/) | Garage | Yes |
| [ToolCupboard](plugins/ToolCupboard/) | Tool Cupboard (TC) | Yes |
| [AracMasasi](plugins/AracMasasi/) | Vehicle Workbench | Yes |
| [Tabela](plugins/Tabela/) | Signs | Yes |
| [Dekor](plugins/Dekor/) | Decor | Yes |
| [EnkazYol](plugins/EnkazYol/) | Road wrecks and buildings | Yes |
| [UzakCiglik](plugins/UzakCiglik/) | Distant screams | Yes |
| [BotSavasi](plugins/BotSavasi/) | Bot battle | No |
| [FreeCam](plugins/FreeCam/) | Free camera | No |
| [Teleport](plugins/Teleport/) | Teleport | No |
| [Yerler](plugins/Yerler/) | Places: your own models on the map | No |
| [Dil](plugins/Dil/) | Language (English / Turkish) | No |
| [Welcome](plugins/Welcome/) | Welcome | No |
| [Give](plugins/Give/) | Item menu | No |
| [Creative](plugins/Creative/) | Flying | No |

Dil is optional, but the Turkish texts come from it. When ToolCupboard is on, Garage, Tabela, Dekor and AracMasasi respect its protection.

Some plugin names and commands are Turkish. The names are kept because the plugins call each other by them.

Item icons load from an https address.
