# Bainovia MOBA changes, December 29, 2026

Branch: `pivot/moba-v1`. One commit per phase. Remotes: `origin` (thecursedgrounder-wq/bainovia) and `moba` (thecursedgrounder-wq/bainovia-moba).

## Phases 47 to 74

- 47 `9349fe2` Chat, replay, spectator, new-player onboarding. Built.
- 48 `4e72886` Chat sender names, replay viewer, spectator click-to-follow. Built.
- 49 `e9f8ea7` Replay recording and playback, spectator highlight ring, bot chat. Built.
- 50 `8361726` Replay like video, real ring, bot chat on events. Built.
- 51 `dd3f3d5` Replay picker, mute at chat send, hit flash on attack. Built.
- 52 `3064b37` Attack animation trigger, softer hit flash, bot animator wiring. Built.
- 53 `6669806` Prove attack swing plays for player and bot. Check passed.
- 54 `0d63512` Match start countdown, end screen. Built.
- 55 `59bade4` End screen with real match stats. Built.
- 56 `4accd20` Bots push to a winner. Built.
- 57 `1e460b4` Bots push one lane to a winner; real match probe prints winner. Check passed.
- 58 `e97f431` Bots fight heroes; kills give gold; real match shows both. Check passed.
- 59 `18821f6` Fix bot asymmetry (autoplay hero now fights); bots buy items. Check passed.
- 60 `8ee7b72` Fix tower-fall tracking (was inverted); single source of truth for match numbers; inhibitor respawn 600s. Check passed.
- 61 `8210b4b` End screen Play Again and Main Menu; match time limit 600s; surrender; reset on scene reload. Check passed.
- 62 `b411645` Verify all four abilities work; null ability shows not-ready on HUD; cooldown fraction fix. Check passed.
- 63 `1e06060` Bots use W, E and R too; HUD greys out on cooldown or low mana; flashes on rejected cast. Check passed.
- 64 `9af933c` HUD readable: key letter, cooldown seconds, mana cost, HP, mana, level, hero health bars. Check passed.
- 65 `4d75115` Low-mana drain and regen test; XP from kills; level cap 10; level shows HP, mana, damage; XP bar. Check passed.
- 66 `abc982a` Procedural audio cues; match bed; mute and pause compliance. Check passed.
- 67 `c9964ea` Controls panel from KeyBindingRegistry; tutorial hint (follow minions); dedup bindings. Check passed.
- 68 `b594aad` Fix key collisions: abilities on Q, E, R, F; spells on 1 and 2; HUD, panel and tutorial updated. Check passed.
- 69 `8b47151` HUD key letters check; bot difficulty Easy, Normal, Hard. Check passed.
- 70 `b034c92` Death and respawn screen; level-scaled respawn 5 to 25 seconds; killer named. Check passed.
- 71 `99cd65a` Scoreboard full rows: level or respawn, kills, deaths, assists, CS, gold, items; colored by team. Check passed.
- 72 `8e1ba45` Shop number keys; missing-gold display; stat revert on sell. Check passed.
- 73 `4a09354` Minimap hero dots for all ten heroes; camera box; ping on G in world and minimap. Check passed.
- 74 `eeb309c` Minimap towers, inhibitors, crystals, bosses, camps; bot ping reaction. Check passed.

## How to play

Exe path: `bainovia-unity/Builds/Windows/Bainovia.exe`. Run it, pick a difficulty on the main menu, then start a match.

Keys (from the code):
- W A S D: move. Mouse left click: attack. Mouse right click: camera orbit. Tab: scoreboard. B: shop. Esc: pause.
- Q: Storm Lance. E: Frost Bloom. R: Wind Surge. F: Spirit Verdict. 1: Flash. 2: Cinder Brand.
- Shift: dash (hold). Enter: chat. G: ping. Tab: scoreboard.

Shop: press B near your base shop. Six items. Click an item or press its number to buy. Gold goes down, the item appears in your item slots, and stats change at once. Sell last item returns 70% of the cost. Six item slots; shop says when full. Shop says plainly when you are too far away.

Level: cap is 10. Each level up gives +40 health, +20 mana, +3 physical might, +4 arcane, +0.01 damage reduction. Hero kills give 200 XP to the killer and 50 XP to nearby allies within 20 units.

Respawn: 5 seconds at level 1, up to 25 seconds at level 10. Formula: 5 + (level - 1) * 20 / 9 seconds. Bots use the same rule.

Difficulty (picked on main menu, saved in PlayerPrefs key `bn.difficulty`):
- Easy: bots decide every 10 ticks, chase 12 units, retreat at 30% health, use only Q.
- Normal: bots decide every 5 ticks, chase 18 units, retreat at 20% health, use Q and W.
- Hard: bots decide every 3 ticks, chase 24 units, retreat at 15% health, use Q, W, E and R.

Match time limit: 600 seconds. Winner by towers standing, then kills. Surrender is on the pause menu, blue team only.

Gold from kills: 300 to the killer, 75 to nearby teammates within 20 units. Assist gold: 75 to each assisting teammate.

## Not done yet

1. Main menu does not start a match directly; a person must click through save slots.
2. Bots do not react to ping by lane in a real match yet; only a first pass exists.
3. Minimap does not draw tower, inhibitor and crystal status changes smoothly; markers are simple dots.
4. No sound on many events beyond the listed cues; no voice.
5. No tutorial beyond a 30 second hint line.
6. No matchmaking, friends or lobby; single player vs bots only.
7. Replay viewer is basic.
8. No ranked or progression beyond match history.
9. Some HUD panels overlap on small screens.
10. No end-game rewards or unlockables.

## Exe and start

Exe path: `C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia\bainovia-unity\Builds\Windows\Bainovia.exe`.

Start a match: run the exe, pick difficulty on the main menu, click Play, pick a save slot, choose a hero. The match starts after a short countdown.
