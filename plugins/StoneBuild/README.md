# StoneBuild: Stone building pieces

A stone tier between wood and metal: foundation, pillar, wall, doorway, window, ceiling, stairs, ramp, and a reinforced metal door. Zombie sacks sometimes hold a ready piece too.

![A two-floor stone house](../../images/stone_house.jpg)
*A two-floor stone house*

![In game](../../images/stone.jpg)
*In game*

![Stairs in game](../../images/stone_stairs.jpg)
*Stairs in game*

![Renders of an early version (the stairs changed since)](../../images/stone_pieces.jpg)
*Renders of an early version (the stairs changed since)*

## Commands
- `/stone` (admin) one of each piece
- `/stone bp` (admin) one of each blueprint

## Install
Put `StoneBuild.cs` in the server's `plugins/` folder and add the line `StoneBuild` to `enabled.txt`. Settings are in `config/StoneBuild.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
`models/stone/*`. They are in the [Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662). Sources: [CREDITS.md](../../CREDITS.md).

## Notes
`generator/` makes the meshes and the stone textures from scratch:

```
python mesh.py OUT
python tex.py OUT/textures
```
