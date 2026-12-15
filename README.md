# LogLonger

Item pickups, skill level-ups, and other top-left HUD notifications appear in a vertical stack. New notifications appear at the top and each message has its own display timer. Notifications keep their in-game text, item counts, and icons.

Picking up more of the same item while its message is visible updates that message with the total quantity, moves it to the top, and restarts its timer. Once the message expires, the next pickup starts a new total.

## Screenshots

**Boar loot** — Two leather scraps and two boar meat appear on separate lines beneath the hotbar.

![Valheim HUD showing Added Leather Scraps x2 and Added Boar Meat x2](docs/screenshots/boar-loot.png)

**Deer loot** — The stack shows three deer meat, two deer hide, and one deer trophy with their item icons.

![Valheim HUD showing Added Deer Meat x3, Added Deer Hide x2, and Added Deer Trophy](docs/screenshots/deer-loot.png)

## Installation

Install BepInExPack Valheim, then import the ZIP through **Settings → Import local mod** in Thunderstore Mod Manager or r2modman. For a manual installation, place `LogLonger.dll` in `BepInEx/plugins/LogLonger/`.

LogLonger runs on the client. Each player who wants the notification stack installs it in their own profile.

## Configuration

Launch Valheim once with LogLonger installed to create its configuration file. In **Edit config**, open `fr.romaindurand.loglonger.cfg` and set **Notifications → DisplayDuration**. The value is in seconds and defaults to **4**. Use a positive number and restart Valheim after editing the file.

## Building from source

Set `VALHEIM_DIR` to your game folder and `BEPINEX_DIR` to your profile's BepInEx folder. Run `make` to build and copy the plugin to the profile, or `make package` to build, test, and create the ZIP in `dist/`.
