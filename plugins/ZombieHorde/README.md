# ZombieHorde: Zombie hordes

Fills the island with three zombie types: walkers, runners and soldiers. They crowd the radiation zones, come to gunshots, and sometimes roam in herds.

![Walkers in a town](../../images/zombies_town.jpg)
*Walkers in a town*

![In game](../../images/zombie.jpg)
*In game*

## Commands
- `/horde` shows the count
- `/horde clear` removes them all
- `/horde walker|runner|soldier` spawns one in front of you

## Install
Put `ZombieHorde.cs` in the server's `plugins/` folder and add the line `ZombieHorde` to `enabled.txt`. Settings are in `config/ZombieHorde.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
`models/zombies/*`, `sounds/zombies/*`. They are in the [Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662). Sources: [CREDITS.md](../../CREDITS.md).

## Notes
ZombieSkin must be on too: it is what makes players load the addon.
