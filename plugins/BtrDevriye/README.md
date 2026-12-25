# BtrDevriye: BTR patrol (APC)

An armoured vehicle that drives along the island's road. Its wheels turn, its turret follows its target, it warns whoever comes close with a countdown, then fires its 30 mm cannon and machine gun. Destroyed, it leaves crates.

![On the road](../../images/btr_road.jpg)
*On the road*

![Render of the model](../../images/btr.jpg)
*Render of the model*

## Commands
- `/btr` where it is
- `/btr here`
- `/btr stop`
- `/btr point add <name>` a point of your own route
- `/btr point remove`
- `/btr points`
- `/btr info`

## Install
Put `BtrDevriye.cs` in the server's `plugins/` folder and add the line `BtrDevriye` to `enabled.txt`. Settings are in `config/BtrDevriye.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
`models/btr82/*`, `sounds/btr82/*`, and `models/apache/tracer.vmdl` for the tracers. They are in the [Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662). Sources: [CREDITS.md](../../CREDITS.md).
