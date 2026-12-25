# AracMasasi: Vehicle Workbench

Players build their own vehicles: the Catamount and a motorbike. Vehicles come out locked and open with a key. Keys can be copied, and a Handmade Lockpick can steal a vehicle.

![The workbench in a garage](../../images/garage_inside.jpg)
*The workbench in a garage*

![Render of the model](../../images/vehicle_workbench.jpg)
*Render of the model*

## Commands
- `/carlock` locks or unlocks your vehicle
- `/vehicle give` (admin) a table and lockpicks
- `/vehicle list` (admin) saved vehicles

## Install
Put `AracMasasi.cs` in the server's `plugins/` folder and add the line `AracMasasi` to `enabled.txt`. Settings are in `config/AracMasasi.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
`models/vworkbench/*`. They are in the [Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662). Sources: [CREDITS.md](../../CREDITS.md).

## Notes
The motorbike is an sbox.game package: `rust.motorbikea`.

`generator/` makes the model and the icons.
