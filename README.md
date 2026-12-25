# Rust Legacy plugins

Source code of the plugins written for a Rust Legacy server on s&box. This repo is private, please do not share the code.

| | |
| --- | --- |
| ![Apache](images/apache.jpg) | ![Zombie](images/zombie.jpg) |
| ![Stone building](images/stone.jpg) | ![Road wreck](images/wreck.jpg) |
| ![BTR](images/btr.jpg) | ![Vehicle Workbench](images/vehicle_workbench.jpg) |

The models, sounds and textures are **not** here, only pictures of them. Some are other people's work, and some may not be redistributed. Where they come from and their permissions: [CREDITS.md](CREDITS.md).

## Install
1. Put the `.cs` file of the plugin you want in `data/redfive/rustlegacy/plugins/`.
2. If it has a `config/` folder, put its `.json` file in `plugins/config/`.
3. Add the plugin's name to `plugins/enabled.txt`. Example: [enabled.example.txt](enabled.example.txt).
4. The server picks up the change by itself. In the console, `rl_plugins` shows the state and `rl_plugins_reload` restarts them.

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
