# BAINOVIA - Motivation

> The note this file exists to keep, word for word:
>
> "This was a prototype at first. We need it as a game - with a catchy thing that makes you
> come back and want to play; for the game, the art, and the rank. It won't be built in a day,
> but so was Rome. This started as a project to take my diploma. Let's make it a game the
> world craves and feels home in."

This is the north star for every decision after it. When two options both "work",
pick the one that makes Bainovia feel more like a home and less like a demo.

---

## 1. From prototype to game

A prototype answers "can it work?".
A game answers "do I want to come back tomorrow?".

The prototype proved the bones: a werebear runs, runes cast, cooldowns tick, enemies
hit back, the HUD updates, the sanctuary kindles. That is the first stone. A game is
everything that makes a stranger choose to spend their evening here - and then an
hour of their next evening, and then tell a friend about it.

We are not done when the systems run. We are done when the first minute is
unforgettable, the fifteenth minute is addictive, and the hundredth minute feels
like coming home.

## 2. The thing that makes you come back

Every game people love has one sentence a player can say to a friend.
Bainovia's sentence:

> "Every night the storm comes for my world. I walk into it - bear-cloaked,
> rune-armed, a wolf-spirit at my heel - and every dawn I come back to the
> sanctuary I'm rebuilding."

That is the **Return Loop**, and everything we build has to feed it:

1. **Answer the storm.** Leave the hearth with a purpose (a hunt, a bounty, a
   spirit to free, a storm that changed the world overnight).
2. **Hunt in the wilds.** Werebear muscle and fire, rune magic at range, the
   spirit wolf at your side. Combat is heavy, readable, and loud.
3. **Carry something home.** Essence, rune shards, trophies, knowledge of a new
   weakness, rank progress.
4. **Kindle the sanctuary.** Spend what you brought back to make home stronger,
   warmer, safer - and to unlock the next thing that pulls you out again.
5. **The storm answers back.** The world shifts: new enemy ranks, harsher
   nights, rarer spirits, a boss that remembers you.

The hook is not one feature. It is the pull between the cold outside and the
warm inside, and the promise that tomorrow's storm will be worth walking into.

### What "catchy" means in practice

- **A fantasy nobody else is selling:** you are not a knight with a sword. You
  are the storm guardian - a man who becomes the beast, carrying forbidden runes
  and walking beside a spirit wolf.
- **Runes are verbs, not stats.** Each rune changes how a fight feels (shield,
  storm, ward, spirit, forbidden). Combos between runes and the werebear form
  are the skill ceiling players will chase.
- **The werebear transformation is the poster moment.** The first time a player
  presses Q and the hero swells into Ursan fury, they should want to show
  someone. That moment must feel expensive: sound, camera, VFX, animation,
  weight.
- **A return reason that resets:** something new every night, every week, every
  rank. Not filler - a reason.

## 3. Art

Art is the promise before the gameplay can speak. Ours is **Stylized Realism at
night: one cold world, and everything worth loving glows warm.**

- **Palette law:** the world is storm-navy, frost-white and slate; the player's
  things are rune-cyan and ember-gold. If it is warm, it matters. If it is cold,
  it is the storm.
- **Silhouette first.** A werebear should be recognizable as a black shape on a
  white field from the game's high camera. Every enemy, every rune, every
  sanctuary piece has a silhouette you can read in half a second.
- **The hero path is sacred.** The run cycle, the attack, the transform, the
  hit reaction and the HUD are looked at ten thousand times. They get polished
  before the game gets wider. A broken run cycle is not a small bug; it is the
  first promise broken.
- **One frame worth framing.** The first 10 seconds, the boss entrance, and the
  sanctuary at rest should each be a screenshot someone would share without
  being asked.
- **Budget is respect.** Each enemy has a tri and texture budget so the storm
  stays smooth. Beauty that drops the frame rate is not beauty yet.

## 4. Rank

Rank makes mastery visible - to yourself and to everyone else.

- **Ladders to climb, each asking something different:**
  - *Ursan Rank* - time spent as the bear, beast-trial clears, transformations.
  - *Rune Rank* - per-rune mastery that changes what the rune can do, not just
    its damage number.
  - *Stormbound Rank* - the world's measure of you: hunts completed, bosses
    felled, sanctuaries restored, secrets found.
- **Rank is worn.** Titles, markings, auras, banner marks, how NPCs speak to
  you, what the storm sends for you. It must be seen in the world, not hidden
  in a menu.
- **Rank is proof, not a grind wall.** A rank should mean "I did the thing and
  got better", never "I waited long enough". Every rank-up is a milestone
  worthy of its own sound and light.
- **Trials for the competitive heart:** short, replayable Storm Trials (timed
  hunts, survival waves, boss rushes) with local bests and leaderboards. They
  give veterans a reason to return and newcomers a goal to chase.

## 5. Feels like home

Home is the reason the storm matters. A game that feels like home makes the
player want to return to it, protect it, and decorate it with their time.

- **The sanctuary is the warm room in a cold house.** The hearth is the only
  warm color on screen. Sound, smoke, light and music all pull toward it.
- **Ritual.** Coming home should feel like a ritual: a walk up the path, a
  kindle, a breath, a restock, a look at what changed.
- **Ownership.** The place visibly changes because of what the player did.
  Kindled braziers, restored stones, trophies from hunts, spirits that now
  linger nearby.
- **People and creatures who remember.** NPC lines that change with rank and
  progress; a wolf spirit that reacts; enemies who learn your name.
- **Comfort, then contrast.** The player should feel safe enough to lean back -
  and then the storm rolls in again, and leaning forward feels heroic.

## 6. Rome wasn't built in a day

It also wasn't built by accident. It was built by people who laid one stone
and then another until the road reached the sea.

- **The diploma proved we can finish. A game proves we can finish the right
  things.** The prototype is not a detour; it is the foundation wall.
- **Bricks, not leaps.** Every session should move one real brick: a run cycle
  that feels right, a boss that reads, a rune that sings, a HUD that gets out
  of the way. A thousand small promises kept is a game.
- **Keep the build green.** No broken windows. A build that compiles, runs and
  logs cleanly is the floor under the dream.
- **One hook at a time, tested.** Make the first minute great, then the first
  fight, then the first return. Do not build the roof before the hearth.
- **Scope is a promise.** When the vision and the day disagree, cut the
  feature, protect the feeling. A finished small game changes more lives than
  an unfinished large one.
- **Write it down.** `HANDOFF.md` is how tomorrow's builder picks up today's
  brick.
- **Protect the wonder.** Look up from the code sometimes. Look at the
  screenshot. Ask: would I want to play this? Would I want to live here?

### The tests we run before adding anything

- **Tomorrow Test:** does this give a player a reason to return tomorrow?
- **First-Minute Test:** does a stranger understand and feel the hook in 60
  seconds?
- **Hearth Test:** does the sanctuary feel more like home after this?
- **Rank Test:** does this make mastery more visible or more meaningful?
- **Polish Test:** are we adding width while a path the player walks every
  session is still rough?

## 7. From a diploma to a world that craves it

It started as a diploma project. That is not a ceiling; it is an origin story.
Every world people love began as one person's small idea that they refused to
leave unfinished.

We will not get there in one commit, one build, or one all-nighter. We get
there with the same thing that built Rome: patience, craft, and the stubborn
belief that the next brick matters.

**Make it work. Make it beautiful. Make it a place worth coming back to.**

---

*Bainovia - the storm is outside. The hearth is yours. Walk in.*
