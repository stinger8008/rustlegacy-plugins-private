# Dil: Language (English / Turkish)

Shows the texts of all the plugins in the language each player picks. The Turkish table is in this file. Without this plugin the others run in English.

## Commands
- `/lang` menu
- `/lang en`, `/lang tr`
- `/lang votes` (admin) votes for the next language

## Install
Put `Dil.cs` in the server's `plugins/` folder and add the line `Dil` to `enabled.txt`. Settings are in `config/Dil.json`. If you do not copy it, the defaults are written on the first start.

## Models and sounds
None needed.

## Notes
Other plugins ask it: `CallPlugin( "Dil", "t", steamId, english )`.
