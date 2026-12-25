# ToolCupboard: Tool Cupboard (TC)

Protects the base it stands in: only its owner and the players they add can build around it. Players or a whole team are added from its E menu.

![Renders of the model](../../images/tool_cupboard.jpg)
*Renders of the model*

## Commands
- `/tc add <name>`
- `/tc remove <name>`
- `/tc list`
- `/tc admin` turns the admin bypass on or off
- `/tc give` (admin) one cupboard

## Install
Put `ToolCupboard.cs` in the server's `plugins/` folder and add the line `ToolCupboard` to `enabled.txt`. Settings are in `config/ToolCupboard.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
`models/toolcupboard/*` (without it, the game's own cabinet shows). They are in the [Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662). Sources: [CREDITS.md](../../CREDITS.md).

## Notes
Other plugins ask it before they place something: `CallPlugin( "ToolCupboard", "blocked", steamId, x, y )`.

`generator/mesh_tex.py` makes the model. It uses `AracMasasi/generator/mesh_tex.py`, so keep the folder layout.
