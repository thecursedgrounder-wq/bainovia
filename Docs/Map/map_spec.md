# Bainovia MOBA Map Blueprint (5v5, spec for the build)

The final map picture is images/map_final.png. Everything here follows it.
Map 200 m x 200 m, metres, centre (0, 0), x left to right, z bottom to top.
50/50 mirror: every blue place at (x, z) has a red twin at (-x, -z). Put only the blue side in data, compute the red side as (-x, -z).

## Terrain
- The river line x + z = 0 splits the map in two halves.
- Blue side (x + z < 0): white snow.
- Red side (x + z > 0): warm sand, pale red and ochre.
- River: straight band 14 m wide from (-100, 100) to (100, -100), pale blue water, thin ice at both banks.
- No old ARPG terrain, trees, fire or hero in the map view (LegacyWorld off).

## Lanes (8 m wide, road 0.2 m tall, lip 0.5 m both sides)
- Top lane: (-90, -55) -> (-90, 90) -> (60, 90)
- Mid lane: (-55, -55) -> (55, 55)
- Bottom lane: (-55, -90) -> (90, -90) -> (90, 60)

## Bridges
- Mid bridge at (0, 0), 12 x 10 m, solid stone material (no texture fade, no blended ends).
- Deck 1 m above ground, ramps on both ends, side rails 0.5 m.
- River bed 1.2 m below ground.
- Two small corner bridges for the lanes: top lane at (-90, 90), bottom lane at (90, -90), each 8 m wide x 10 m long, same style.

## Blue keep (floor -100..-55, -100..-55, 45x45)
- Octagon ring of wall segments, 2.5 m tall, pale stone with blue trim, gates on top and right.
- Crystal (nexus): (-78, -78), the exact centre of the base.
- Nexus towers: (-70, -86), (-86, -70).
- Inhibitors: (-80, -60) top, (-60, -60) mid, (-60, -80) bottom.
- Gates: (-90, -55), (-55, -55), (-55, -90).
- Spawn ring (-90, -90), heal pad (-92, -80), shopkeeper (-80, -92), Spirit Sanctuary (-68, -68).
Red fortress: floor (55..100, 55..100), octagon of dark iron and rock wall with small fire boxes on top, all above mirrored.

## Lane turrets (3 per lane per team: outer, inner, inhibitor turret)
- Top blue: (-90, -20), (-90, 10), (-90, 40). Top red: (20, 90), (-10, 90), (-40, 90)
- Mid blue: (-15, -15), (-30, -30), (-45, -45). Mid red: (45, 45), (30, 30), (15, 15)
- Bottom blue: (-20, -90), (10, -90), (40, -90). Bottom red: (90, 20), (90, -10), (90, -40)
Turret combat: range 10 m, health 2500, fires every 1 s, 60 damage to minions, 90 damage to heroes. Targets enemy minions first, then the enemy hero. At 0 health it turns dark grey and stops firing. Turrets glow blue or red by team.

## Wave spawners
- Six: blue gates (-90, -55), (-55, -55), (-55, -90); red gates (90, 55), (55, 55), (55, 90).
- Lane goals: (60, 90), (55, 55), (90, 60) and their mirrors.
- Wave: 3 melee + 2 ranged, one siege every third wave, first wave 10 s, then every 30 s.

## River and pits
- Ice pit (Ancient Spirit): (-48, 24), on blue snow, left of the river. Reward: +25% damage and rune power for 90 s.
- Fire pit (Alpha Wolf): (48, -24), on red sand, right of the river. Reward: summons a wolf pack that pushes a lane for 60 s.
- Both: floor r 6, ring of 11 tall blocks (pale blue ice crystals / dark rock) 3 m tall, gap faces away from the river so a team walks in from its own side, centre glow light.
- Ice pit has a pale blue glow, fire pit has red cracks and a red glow.
- Boss first spawn 4 min, respawn 3 min.

## Jungle camps (6 live + 1 abandoned per side, 3 live per quarter)
Blue:
- Thunder Wolf buff (-60, -30)
- Rune Stalker buff (-40, 0)
- Spiks (-66, 40)
- Frost Brute (-32, -64)
- Frost Brute (12, -40)
- Spiks (36, -64)
- Abandoned camp (4, -68)
Red: mirror (-x, -z): Rune Stalker (60, 30), Thunder Wolf (40, 0), Spiks (66, -40), Frost Brute (32, 64), Frost Brute (-12, 40), Spiks (-36, 64), abandoned (-4, 68).
Look: flat disk r 5, U of 3 rock blocks on the side away from the centre, small glowing disc in the middle (pale blue on snow, red embers on sand).
Rules: no camp closer than 24 m to a lane centre line; no two camps closer than 29 m; clear of ward spots and river traders.
Camp respawn 90 s, buff 60 s.

## Shops
- Blue (-80, -92), red (80, 92). North trader (-6, 18), south trader (6, -18), open at 2 min.

## Values
Map 200x200, lane 8, turret range 10, turret hp 2500, turret fire 1 s, turret dmg 60 minion / 90 hero, inhibitor hp 1800, crystal hp 4000, inhibitor respawn 3 min, boss first 4 min, boss respawn 3 min, camp respawn 90 s, buff 60 s, trader 2 min, heal pad 8%/s, first wave 10 s then every 30 s.

## Counts per team
9 lane turrets, 2 nexus towers, 3 inhibitors, 1 crystal, 6 live camps, 1 abandoned camp, 1 boss pit, 1 shopkeeper, 1 river trader.

## Note
The 3v3 (140 m) version was dropped. This 5v5 map is the one.
