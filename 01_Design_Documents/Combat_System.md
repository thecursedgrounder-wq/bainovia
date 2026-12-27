# BAINOVIA: SHATTERED BORDER — TECHNICAL COMBAT SPECIFICATION

## 1. Tick Rate, Input Buffer & Lag Compensation
* Server Tick Rate: 60 Hz (16.6667 ms per tick).
* Input Buffer: 150 ms (9 server ticks) queues ability inputs pressed during recovery.
* Hitbox Rewind: Server records 16 ticks (266.7 ms) of capsule transforms per entity.

## 2. Deterministic Stat Resolution Order
  FinalStat = ((BaseStat + Sum(FlatAdd)) * (1 + Sum(PercentAdd))) * Product(1 + PercentMult)
* Attack Speed Hard Cap: 2.50 attacks/sec.
* Move Speed Soft Caps: >550 units/s penalized by 20%; >650 units/s penalized by 50%.
* Penetration Hard Cap: 45% Percent Penetration.

## 3. Damage & Mitigation Formulas
1. EffectiveResist = Max(0, (BaseResist - FlatPen) * (1 - PercentPen))
2. MitigationMultiplier = 100 / (100 + EffectiveResist)
3. FinalDamage = RawDamage * MitigationMultiplier * (1 + DamageAmp - DamageReduction)
4. Shield Priority: SpellShield -> TemporaryBarrier (shortest expiry) -> PermanentShield -> HP.

## 4. Crowd Control Diminishing Returns (8.0s / 480-Tick Rolling Window)
* 1st Hard CC: 100% duration.
* 2nd Hard CC: 65% duration (resets 8.0s timer).
* 3rd Hard CC: 35% duration (resets 8.0s timer).
* 4th+ Hard CC: 0% duration (Unstoppable until 8.0s elapses without Hard CC).
* Soft CC (Slows) do not trigger DR; strongest Slow takes priority (no additive stacking).

## 5. Tower Aggro & Warm-Up Ramp
* Scan Radius: 1,150 units (11.5m), evaluated every 10 server ticks (166.7 ms).
* Priority: (1) Enemy Hero damaging allied Hero in range -> (2) Siege Unit ->
  (3) Melee Minion -> (4) Ranged Minion -> (5) Closest Enemy Hero.
* Warm-Up Ramp: +37.5% damage per consecutive hit on the same Hero (up to 2.5x on hit 5).
