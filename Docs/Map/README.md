# Bainovia 5v5 map package

This is everything we decided for the Bainovia 5v5 map, in one place.

## Files
- map_spec.md: the map in numbers. One place per value. The build reads from here.
- images/map_final.png: the final map picture. This is the map.
- images/map_shapes_only.png: the same map as simple shapes, the one to build from.
- images/map_diagram.png: the same map with names and a legend, for reading.
- make_map.py, make_minimal.py: the scripts that draw the two diagrams. Change a place here and redraw.

## What was done so far in the game
- One map data file: Assets/_Core/Data/MobaMap.cs, blue side only, red = (-x, -z).
- Scene builder CreateMobaMap builds lanes, river, bridges, keeps, pits, 22 turrets, inhibitors, crystals, camps, shops, edge mountains.
- Old ARPG world off in the map view (LegacyWorld), not deleted.
- Snow half and sand half split on the river line.
- Six wave spawners with lane goals; minions walk the lanes.
- Turrets fight: target minions first, 60/90 damage, 2500 health, go dark at 0.
- Pits moved: ice (-48, 24), fire (48, -24). Octagon keeps. Camp rock pockets with glow discs.
- Crystal centred at (-78, -78) and (78, 78).
- Camps in the left wedge moved off the top lane: Thunder Wolf (-60, -30), Rune Stalker (-40, 0), Spiks (-66, 40).
- Mid bridge: solid stone, no fade, 1 m deck height with ramps, river bed 1.2 m lower.
- FullBuild is clean after every step: 0 errors, BAINOVIA BUILD SUCCEEDED.

## Not done yet
- The two small corner bridges at (-90, 90) and (90, -90).
- The final map picture as the look target for the rest of the shaping.
- Camp enemies do not exist yet (no Thunder Wolf, Rune Stalker, Frost Brute or Spiks in the map).
- Bosses do not spawn in the pits yet.
- Inhibitors and crystal do not take damage yet.
- Only one hero, one lane of play tested in -lanedemo.
- Nothing committed to git.
