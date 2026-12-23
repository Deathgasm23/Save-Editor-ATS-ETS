# Changelog

## 2.6.0
- Driver portraits from your game.
- Smooth zoom on the map.

## 2.5.0
- Create a job: choose the companies, the cargo and the urgency.
- Hire and dismiss drivers.
- Teleport by clicking a city on a map that shows the roads and countries of your game, with zoom buttons and the mouse wheel; hovering a dot shows the city name.
- Copy controls, game settings and shifter layouts from one profile to another, with a backup.
- Removed the quick actions bar on the left; the same actions stay on each list.

## 1.2.0
- New look: orange and cream, own title bar with a light/dark switch, quick actions on the left, navigation and Save on the right.
- Cities: garage, dealer and recruitment agency columns, separate filters, a garage and a driven-truck summary, buying the garages of the ticked cities.
- Every list opens as a table; filters can be reset.

## 1.1.5
- A new version is announced by a floating notice with an update button, at start and every half hour.
- Fixed: the check made at start was silently dropped while a save was loading.
- The application is responsive right after opening the last save: lists are built only for the page on screen (they used to keep the window busy for about ten seconds).

## 1.1.4
- The profile cards on the start screen also show the folder name.

## 1.1.3
- Teleport a truck (with its attached trailer) to the service station of a city.
- Fixed: on game version 1.62 the truck position and the current truck are read from the right record of the save (the position used to come from an outdated field).
- The map scan no longer keeps the application on "Loading"; it runs in the background and stops when the application closes.
- The profile list in the top bar also shows the folder name.

## 1.1.2
- Installer with its own window (real progress, English or Romanian following Windows); Inno Setup stays underneath for install, uninstall and update.
- Refreshed look: title bar in the theme colors, compact menu, a header explaining each page, a hint in the search box, checkboxes in the accent color.

## 1.1.1
- The updater also accepts tags written with a capital "V".

## 1.1.0
- Automatic updates from GitHub releases (verified with SHA-256), installer, map rescan after a game update, warning on an untested game version.
- Interface: start screen, cards with details, review before saving, notifications, collapsible groups.

## 1.0.0
- Portable packaging script (`package.ps1`), no .NET needed on the other computer.
- Convoy: a pack with the route and the starting position.
- Truck position: keep it, move it to another save, copy and paste.
- GPS routes: library, take from a save, apply, import and export.
- New interface: sidebar, dashboard, dark and light themes, settings.
- Discover all roads, dealers and agencies, using data read from the installed game.
- Drivers: list, skills, experience, move to another garage.
- The application reopens the last save.
- Fixed: rewriting large lists in a save no longer freezes the application.
