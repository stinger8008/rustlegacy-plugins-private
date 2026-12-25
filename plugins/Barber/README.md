# Barber: Barber

Players pick a hair style and a beard, see them in 3D and save. They come back after death and after a reconnect. A helmet hides the hair.

![Hair and beards in game](../../images/barber_characters.jpg)
*Hair and beards in game*

![The barber window](../../images/barber.jpg)
*The barber window*

## Commands
- `/barber` opens the window
- `/barber tune` (admin) sliders for where the hair and beard sit

## Install
Put `Barber.cs` in the server's `plugins/` folder and add the line `Barber` to `enabled.txt`. Settings are in `config/Barber.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
`models/barber/*`. They are in the [Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3858366662). Sources: [CREDITS.md](../../CREDITS.md).

## Notes
`tools/barber_uygula.py` bakes the values saved with `/barber tune` into the models. It needs the base models of the addon project (`_araclar/barber_base`), which are not in this repo.
