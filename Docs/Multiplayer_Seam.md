# Bainovia Multiplayer Seam (Phase 12, bots-first v1)

## Decision

Bots-first single-player for v1 (recommended in the megaplan). No LAN multiplayer in this phase.

One human player plus 4 ally bots vs 5 enemy bots. All gameplay runs on a local server
(host) inside the Unity process. No network client is shipped in v1.

## Server-authoritative seam

The following systems are server-authoritative. A future client can be added without
rework because all gameplay state lives on the host:

- `NetworkHeroMotor` (movement, health, mana, gold, XP, items, stats) — server writes,
  observers replicate via FishNet.
- `LaneMinionUnit` (minion HP, death, CS/gold/XP credit) — server applies damage.
- `TowerController` (tower HP, targeting, shots) — server applies damage.
- `MinionWaveSpawner` (wave timing, spawn positions) — host-only.
- `CrystalController` / `InhibitorController` (structure HP, match-over) — server applies damage.
- `CampEnemy` / `BossEnemy` (camp HP, rewards, buffs) — server applies damage.
- `UtilityBotBrain` (bot decisions) — runs on server only.
- `MobaMatchState` (match time, kills, match-over) — server writes.

Host-only structures (not networked objects in v1):
- `MinionWaveSpawner`, `CampSpawner`, `BossSpawner` — only the host spawns.
- `AbilityCaster` rune mutation state — server-side only.

## What a future client needs

1. A `NetworkObject` player prefab with `NetworkHeroMotor` + `AbilityCaster` + input.
2. Client-side prediction for movement (optional; v1 uses server authority).
3. RPC for cast requests (`ServerRequestCast` already exists).
4. Shop buy/sell RPC (currently direct calls; wrap in ServerRpc).
5. Rune socket RPC (currently direct; wrap in ServerRpc).
6. Disconnect handling: pause match, show reconnect screen.

## Phase 36 update (2026-12-28)

Current state: bots-first v1 still in effect. All gameplay runs on the local host.
Host/join UI buttons added to the main menu (disabled placeholders).
Hero positions sync over FishNet via NetworkHeroMotor (server writes, observers replicate).

Remaining gaps for LAN:
- Shop buy/sell RPC (direct calls; wrap in ServerRpc).
- Rune socket RPC (direct; wrap in ServerRpc).
- Disconnect/reconnect handling.
- Client-side prediction for movement.
- Networked minion sync (currently host-only).

## Open items (not done in Phase 12)

- Shop UI on B key (shop auto-opens near shop; B toggle not wired).
- Rune socket panel in HUD.
- Item icons (generated sprites).
- Bots buying items / socketing runes.
- Level 15 tune (XP curve).
- Pause integrity (ESC) and Tab journal gating (Tab journal now blocked in MOBA mode).
EOF
echo "done"