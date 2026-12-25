# ApacheHeli: Apache helicopter

An AH-64 that behaves like Rust's Patrol Helicopter. It enters from the edge of the map now and then, patrols over the towns, warns players holding a gun, then shoots. Shot down, it crashes and leaves burning crates and a wreck that gives metal.

![On patrol](../../images/apache_flying.jpg)
*On patrol*

![Shot down](../../images/apache_shot_down.jpg)
*Shot down*

![In game](../../images/apache.jpg)
*In game*

![The model](../../images/apache_model.jpg)
*The model*

## Commands
- `/heli` calls it
- `/heli here` near you
- `/heli stop` removes it
- `/heli info` health and damage
- `/heli yaw <degrees>` direction of the model

## Install
Put `ApacheHeli.cs` in the server's `plugins/` folder and add the line `ApacheHeli` to `enabled.txt`. Settings are in `config/ApacheHeli.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
`models/apache/*`, `sounds/apache/*`. They are in the [Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662). Sources: [CREDITS.md](../../CREDITS.md).
