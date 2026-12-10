<p align="center">
  <img src="Docs/images/banners/title.png" alt="Kickback" width="720">
</p>

<h1 align="center">Kickback: How to Play</h1>

<p align="center"><b>You can't jump. You can only shoot.</b><br>
Every shot from Pip's cannon kicks him the <i>other</i> way. Use that recoil to climb, fly and dodge through 30 levels.</p>

<p align="center">
  <img src="Docs/images/icons/spr_pip_idle_01.png" height="64" alt="Pip">
  &nbsp;&nbsp;<img src="Docs/images/icons/spr_cannon.png" height="40" alt="Cannon">
</p>

> A printable version of this guide (25 pages) is in [`Docs/Kickback_New_Player_Guide.pdf`](Docs/Kickback_New_Player_Guide.pdf).

---

## Contents

1. [Quick start](#1-quick-start)
2. [Controls](#2-controls)
3. [The core logic: how the kick works](#3-the-core-logic-how-the-kick-works)
4. [Reading the screen](#4-reading-the-screen)
5. [Hazards and helpers](#5-hazards-and-helpers)
6. [Menus, stars and unlocks](#6-menus-stars-and-unlocks)
7. [Level-by-level hurdles (all 30 levels)](#7-level-by-level-hurdles)
8. [Gauntlet mode](#8-gauntlet-mode)
9. [Settings and assists](#9-settings-and-assists)
10. [Troubleshooting](#10-troubleshooting)

---

## 1. Quick start

1. Open the game and press any key on the title screen.
2. Choose **Play**, then **Level 01 · First Kick**.
3. Move the mouse **below** Pip and **left-click**. The kick pops Pip up.
4. Land on the ledge, walk with **A / D** into the round **exit hatch**. Level cleared!

<p align="center"><img src="Docs/images/recoil.png" alt="Aim away from where you want to go" width="760"></p>

**The one rule:** *aim away from where you want to go.* Aim down to go up. Aim down-left to fly up-right.

---

## 2. Controls

| Action | Mouse + keyboard | Gamepad |
|---|---|---|
| Aim the cannon | Move the mouse | Right stick |
| Fire (kick) | Left mouse button | RT or RB |
| Walk (on the ground only) | A / D | Left stick |
| Restart the level | R | Y |
| Pause | Esc | Start |
| Menus | WASD / arrows + Enter, Esc to go back | D-pad + A, B to go back |

Controls can be rebound in **Settings → Controls**.

---

## 3. The core logic: how the kick works

### Recoil
Every shot sets Pip's velocity to:

```
new velocity = 0.3 × current velocity  +  14 × (direction opposite to your aim)
```

* The kick always goes the **opposite** way from the barrel.
* 30 % of your current speed is kept, so **shots stack**: a second shot fired while you are still rising sends you much higher than one shot.
* Top speed is capped at 22 tiles/s, and Pip falls at most 20 tiles/s (gravity is 3× normal, so falls are quick).
* Walking (3.5 tiles/s) only works **on the ground**. In the air your only steering is your next shot.

<p align="center"><img src="Docs/images/stacking.png" alt="One shot, two stacked shots, shots plus orb" width="760"></p>

| Move | Rough height |
|---|---|
| One shot straight down | about 3 tiles |
| Two shots, second one fired near the top of the first hop | about 6.5 tiles |
| Two shots + an ammo orb in mid-air | 8 tiles or more |

### Shells and reloading

<img src="Docs/images/icons/ui_icon_shell_full.png" height="28"> <img src="Docs/images/icons/ui_icon_shell_full.png" height="28"> &nbsp;→&nbsp; <img src="Docs/images/icons/ui_icon_shell_full.png" height="28"> <img src="Docs/images/icons/ui_icon_shell_empty.png" height="28"> &nbsp;→&nbsp; <img src="Docs/images/icons/ui_icon_shell_empty.png" height="28"> <img src="Docs/images/icons/ui_icon_shell_empty.png" height="28">

* Pip carries **2 shells** (3 with the *Third Shell* assist).
* Shells **refill only when you land** on normal ground. Oil and bounce pads do **not** reload you.
* There is a short **0.15 s cooldown** between shots.
* **Forgiving timing** is built in:
  * *Coyote time*: for 0.06 s after walking off a ledge you still count as standing on it.
  * *Fire buffer*: click up to 0.1 s **before** landing and the shot fires the moment you touch down.

### The blast

The muzzle blast is a short cone (**55° wide, about 2.5 tiles long**) in front of the barrel. Anything inside it is hit:

| It hits… | What happens |
|---|---|
| <img src="Docs/images/icons/spr_glass_pane.png" height="36"> Glass | Shatters, opening the way |
| <img src="Docs/images/icons/spr_crate.png" height="36"> Crates | Get shoved away from you; use them as steps |
| <img src="Docs/images/icons/spr_bolt_enemy.png" height="20"> Enemy bolts | Knocked back and turned harmless <img src="Docs/images/icons/spr_bolt_reflected.png" height="20">; they can hit targets |

Point-blank works too: you can be touching the glass or crate when you fire.

### Wrecks and checkpoints
Touching anything red and jagged, or falling off the bottom of the level, **wrecks** Pip. He is rebuilt at the last <img src="Docs/images/icons/spr_checkpoint_up.png" height="24"> checkpoint you touched (or the start) in about half a second. The timer keeps running.

---

## 4. Reading the screen

<p align="center"><img src="Docs/images/hud.png" alt="Game screen with numbered HUD" width="860"></p>

| # | Element | What it tells you |
|---|---|---|
| 1 | **Shells** | Top left. Full icons are ready to fire; empty ones are spent. They shake if you fire while empty. |
| 2 | **Wrecks** | Top centre. How many times you've been wrecked this attempt (lives in Gauntlet mode). |
| 3 | **Timer** | Top right. Your clear time; it decides your stars. |
| 4 | **Level banner** | Slides in at the start with the level number and name. |
| 5 | **Pip and the cannon** | The barrel points where you aim. The kick goes the other way. |
| 6 | **Exit hatch** | Touch it to finish the level. |

**Colour code (never a guess):**
🟥 red-orange and jagged = **danger** · 🟦 teal and round = **helpful** · 🟨 gold = **goal / reward** · grey metal or brown wood = **neutral, solid**.

---

## 5. Hazards and helpers

| | Piece | Type | First seen | How it works / how to deal with it |
|---|---|---|---|---|
| <img src="Docs/images/icons/tile_w1_platform.png" width="56"> | One-way platform | Prop | World 1 | Fly up through it from below, land on top. Great resting steps. |
| <img src="Docs/images/icons/spr_spikes.png" width="48"> | Spikes | Danger | L04 | Instant wreck. Can be on floors and ceilings. |
| <img src="Docs/images/icons/spr_crate.png" width="40"> | Crate | Prop | L06 | Blast it to shove it. Stand on it as a step. |
| <img src="Docs/images/icons/spr_glass_pane.png" width="24"> | Glass pane | Prop | L07 | Blocks the way until your blast shatters it. |
| <img src="Docs/images/icons/spr_checkpoint_up.png" width="32"> | Checkpoint | Help | L10 | Touch it: wrecks now respawn you here. |
| <img src="Docs/images/icons/spr_conveyor_01.png" width="48"> | Conveyor belt | Prop | L11 | Carries you while you stand on it. Kick off it rather than walking against it. |
| <img src="Docs/images/icons/spr_ammo_orb.png" width="40"> | Ammo orb | Help | L12 | Gives back 1 shell in mid-air. Comes back about 3 s after you take it. Touching it uses it up even if you are full. |
| <img src="Docs/images/icons/spr_vent.png" width="48"> | Steam vent | Help | L14 | Blows you upward while you are in the column: free height. |
| <img src="Docs/images/icons/spr_moving_platform.png" width="56"> | Moving platform | Prop | L15 | Carries you along. Ride it, then kick off when it lines up. |
| <img src="Docs/images/icons/spr_crusher_head.png" width="40"> | Crusher | Danger | L16 | Slams down on a timer, shakes just before it drops. Go right after it lifts. |
| <img src="Docs/images/icons/spr_lava_top.png" width="56"> | Rising lava | Danger | L18 | Climbs steadily from the start. Keep moving up. |
| <img src="Docs/images/icons/vfx_wind_streak.png" width="56"> | Wind zone | Prop | L21 | Pushes you sideways while you are in it. Aim to correct the drift. |
| <img src="Docs/images/icons/spr_bounce_pad_idle.png" width="40"> | Bounce pad | Help | L22 | Launches you on touch for free, but does **not** reload shells. |
| <img src="Docs/images/icons/tile_w3_oil.png" width="56"> | Oil floor | Danger-ish | L23 | Safe to stand on, but **never reloads** your shells. |
| <img src="Docs/images/icons/spr_turret_head.png" width="40"> | Turret | Danger | L24 | Fires bolts at you. Blast an incoming bolt to reflect it. |
| <img src="Docs/images/icons/spr_bolt_target_off.png" width="36"> | Bolt target | Prop | L25 | Hit it with a **reflected** bolt to open its linked gate. |
| <img src="Docs/images/icons/spr_shutter_gate.png" width="20"> | Shutter gate | Prop | L25 | Either opened by a target, or opens and closes on a timer (L26). |
| <img src="Docs/images/icons/spr_exit_hatch_open.png" width="44"> | Exit hatch | Goal | Every level | Touch it to clear the level. |

---

## 6. Menus, stars and unlocks

| Screen | What you can do |
|---|---|
| **Title** | Press any key or button. |
| **Main menu** | Play, Gauntlet (locked until L30 is cleared), Settings, Credits, Quit. |
| **Level select** | Pick a world tab, then a level. Tiles show best time and stars; locked tiles show which level to clear first. Top right: total stars out of 90. |
| **Pause** | Resume, Restart, Settings, Level Select, Main Menu. |
| **Level clear** | Your time, your best (*NEW BEST!*), your stars → Next Level, Retry or Levels. |

Progress saves automatically.

### Stars
<img src="Docs/images/icons/ui_icon_star_full.png" height="22"> **1 star**: clear the level &nbsp;·&nbsp;
<img src="Docs/images/icons/ui_icon_star_full.png" height="22"><img src="Docs/images/icons/ui_icon_star_full.png" height="22"> **2 stars**: beat the silver time &nbsp;·&nbsp;
<img src="Docs/images/icons/ui_icon_star_full.png" height="22"><img src="Docs/images/icons/ui_icon_star_full.png" height="22"><img src="Docs/images/icons/ui_icon_star_full.png" height="22"> **3 stars**: beat the gold time

Silver time = gold time × 1.6. Wrecks don't cost stars, only time. 90 stars in total.

### Unlocks
| Unlock | How |
|---|---|
| Next level | Clear the one before it. |
| World 2: Foundry | Clear Level 10 *Junk Tower*. |
| World 3: Skyworks | Clear Level 20 *Furnace Core*. |
| Gauntlet mode | Clear Level 30 *Lightning Rod*. |
| Gold cannon (cosmetic) | Collect 60 stars. |
| Full credits | Collect all 90 stars. |

---

## 7. Level-by-level hurdles

**Map markers:** 🟢 **S** start · 🔵 **C1, C2…** checkpoints in order · 🟣 **T** bolt target · 🟡 **E** exit hatch · teal ring = ammo orb · red arrow = rising lava.
Distances are in tiles (Pip is about one tile tall). Times are gold / silver.

> All 30 levels have been played through to the exit by the real player character in an automated test, so every level is beatable with the standard 2 shells.

---

### 🌆 World 1: Scrapyard
<img src="Docs/images/banners/world1.png" width="720" alt="World 1 Scrapyard">

Learn the kick: hops, double shots, sideways launches, crates and glass. *Unlocked from the start.*

#### L01 · First Kick (gold 10 s / silver 16 s)
<img src="Docs/images/levels/L01.png" width="720">

* **Hurdle:** a 3-tile ledge between you and the exit.
* **How:** aim straight down, fire once, land on the ledge, walk into the hatch. The sign says *AIM DOWN. FIRE.*

#### L02 · Double Tap (gold 10 s / silver 16 s)
<img src="Docs/images/levels/L02.png" width="720">

* **Hurdle:** a 5-tile wall. One shot only reaches about 3 tiles.
* **How:** fire down, then fire again near the top of the hop. Shots stack. A wooden plank left of the wall is a safe halfway rest.

#### L03 · Over the Gap (gold 12 s / silver 19.2 s)
<img src="Docs/images/levels/L03.png" width="720">

* **Hurdle:** a 7-tile pit. Falling in wrecks you.
* **How:** aim down and **behind** you (down-left) to launch up and right. A plank floats over the middle if you come up short.

#### L04 · Land to Reload (gold 15 s / silver 24 s)
<img src="Docs/images/levels/L04.png" width="720">

* **Hurdles:** an 18-tile spike pit; three stepping stones, each a little higher than the last.
* **How:** hop one stone at a time and **land** on each one to reload. Never try to cross with 2 shells.

#### L05 · Spike Alley (gold 15 s / silver 24 s)
<img src="Docs/images/levels/L05.png" width="720">

* **Hurdles:** spikes on the floor **and** on the ceiling for 17 tiles; one safe block in the middle.
* **How:** low, flat hops (aim slightly below horizontal, behind you). Big vertical shots hit the ceiling spikes. Reload on the middle block.

#### L06 · Crate Shove (gold 20 s / silver 32 s)
<img src="Docs/images/levels/L06.png" width="720">

* **Hurdles:** a 3-tile wall in front of the exit; three loose crates on the floor.
* **How:** stand close, point **at** a crate and fire to push it against the wall, then use it as a step. (A clean single hop also works if you're precise.)

#### L07 · Glass Ceiling (gold 20 s / silver 32 s)
<img src="Docs/images/levels/L07.png" width="720">

* **Hurdles:** a low slab with **glass panes** blocking both ends of the passage under it, then 3 spikes right after it.
* **How:** walk up to the glass and blast it from close range. Go under the slab, break the far pane, then hop over the spikes to the exit ledge.

#### L08 · The Chimney (gold 20 s / silver 32 s)
<img src="Docs/images/levels/L08.png" width="720">

* **Hurdles:** a 15-tile vertical shaft; spikes on part of the floor; the exit is over the right wall at the top.
* **How:** three planks zig-zag up the shaft. Climb plank to plank, landing to reload each time, then kick right over the top of the wall. The camera shows the route first.

#### L09 · Long Haul (gold 30 s / silver 48 s)
<img src="Docs/images/levels/L09.png" width="720">

* **Hurdles:** a 27-tile spike pit; four islands at different heights; a **glass pane** hanging in the path after the first island.
* **How:** go island by island and reload on each. Blast the glass before you jump through it. The plank near the end is a safe extra step.

#### L10 · Junk Tower (gold 60 s / silver 96 s): World 1 finale
<img src="Docs/images/levels/L10.png" width="560">

* **Hurdles:** a tall tower; a crate at the bottom; a glass pane on the first floor; spikes on the left ledge; **2 checkpoints**.
* **How:**
  1. Climb to the first platform and touch **C1** (break the glass if it's in your way).
  2. Go up the left ledge (avoid the spikes at its far end), then right to **C2**.
  3. From C2, hop to the **wooden plank on the right**, then kick up-right onto the exit block. The exit is too high to reach straight from C2.

---

### 🏭 World 2: Foundry
<img src="Docs/images/banners/world2.png" width="720" alt="World 2 Foundry">

Hot metal: conveyor belts, ammo orbs, steam vents, moving platforms, crushers and rising lava. *Unlocks after Level 10.*

#### L11 · Hot Belts (gold 15 s / silver 24 s)
<img src="Docs/images/levels/L11.png" width="720">

* **Hurdles:** a belt pushing you **forward** fast, a block, then a raised belt pushing you **back**; pits between them.
* **How:** let the first belt carry you, fire just before it dumps you off its end. Don't walk against the second belt; kick off it toward the exit.

#### L12 · Spare Shell (gold 15 s / silver 24 s)
<img src="Docs/images/levels/L12.png" width="720">

* **Hurdles:** an 18-tile spike pit with no place to land; two ammo orbs in mid-air.
* **How:** shoot, touch the first orb (shell back), shoot, touch the second orb, shoot again to land on the far side.

#### L13 · Orb Chain (gold 20 s / silver 32 s)
<img src="Docs/images/levels/L13.png" width="720">

* **Hurdles:** a 23-tile spike pit; four orbs about 5 tiles apart; no safe floor at all.
* **How:** rhythm of *shot → orb → shot → orb*. Keep your arcs low and flat so you reach each orb while still moving forward.

#### L14 · Updraft (gold 20 s / silver 32 s)
<img src="Docs/images/levels/L14.png" width="720">

* **Hurdles:** a high platform (8 tiles up) and an even higher exit (13 tiles up).
* **How:** drop into each **steam vent**: it lifts you for free. Save your shells to steer onto the platform at the top of each column.

#### L15 · Piston Ride (gold 25 s / silver 40 s)
<img src="Docs/images/levels/L15.png" width="720">

* **Hurdles:** a pit crossed only by a **sideways-moving** platform, then a **rising** platform up to the exit block.
* **How:** ride each platform (it carries you), wait until it lines up, then kick off it.

#### L16 · Crusher Row (gold 25 s / silver 40 s)
<img src="Docs/images/levels/L16.png" width="720">

* **Hurdles:** four crushers on a flat floor, each on its own timing.
* **How:** watch one full cycle. A crusher shakes just before it slams, then rises slowly. Walk or hop through **right after** it lifts. Go one crusher at a time.

#### L17 · Against the Belt (gold 30 s / silver 48 s)
<img src="Docs/images/levels/L17.png" width="720">

* **Hurdles:** two belts pushing you **backward** hard, the second one raised; pits between; an orb above each belt.
* **How:** don't stand still on a belt. Kick off it, take the orb in mid-air for a third kick, and fire just before you reach the end of the second belt.

#### L18 · Rising Heat (gold 30 s / silver 48 s)
<img src="Docs/images/levels/L18.png" width="560">

* **Hurdles:** **rising lava** from the very start; a zig-zag climb up a shaft; an orb in the middle.
* **How:** don't stop. Ledge → plank → left ledge → grab the orb → right ledge → exit platform on the top right.

#### L19 · Pressure Run (gold 40 s / silver 64 s)
<img src="Docs/images/levels/L19.png" width="720">

* **Hurdles:** a vent up to a long platform with **two crushers** above it, then an open gap with two orbs to the exit.
* **How:** ride the vent up, time the crushers, then shot → orb → shot → orb across the gap.

#### L20 · Furnace Core (gold 60 s / silver 96 s): World 2 finale
<img src="Docs/images/levels/L20.png" width="520">

* **Hurdles:** **rising lava**, a belt at the bottom, a crusher, **2 checkpoints**, a high exit.
* **How:**
  1. Climb to **C1**. The **steam vent beside it** gives you free height.
  2. Get onto the ledge with **C2**.
  3. Hop onto the **wooden plank right of the crusher** (watch its timing), then kick up-left onto the high platform.
  4. Finish with a kick up-right onto the exit ledge.

---

### ⛈️ World 3: Skyworks
<img src="Docs/images/banners/world3.png" width="720" alt="World 3 Skyworks">

Up in the storm: wind, bounce pads, oil, turrets with reflectable bolts, and shutter gates. *Unlocks after Level 20.*

#### L21 · Crosswind (gold 20 s / silver 32 s)
<img src="Docs/images/levels/L21.png" width="720">

* **Hurdles:** a strong wind blowing **left** over the whole gap; two small islands.
* **How:** expect to drift back. Kick harder to the right than looks necessary and land on each island to reload.

#### L22 · Springboard (gold 20 s / silver 32 s)
<img src="Docs/images/levels/L22.png" width="720">

* **Hurdles:** two high platforms (7 and 11 tiles up) reached by **bounce pads**.
* **How:** touch each pad to get launched for free, then use your shells to steer onto the platform. Pads don't reload you.

#### L23 · Oil Slick (gold 25 s / silver 40 s)
<img src="Docs/images/levels/L23.png" width="720">

* **Hurdles:** 17 tiles of **oil floor** that never reloads; one orb in the middle.
* **How:** start with full shells, plan the crossing as shot → orb → shot. Standing on the oil is safe but gives nothing back.

#### L24 · Sentry (gold 25 s / silver 40 s)
<img src="Docs/images/levels/L24.png" width="720">

* **Hurdles:** a **turret** firing at you; 3 spikes between you and it; a small block for cover.
* **How:** blast incoming bolts back. Reflected bolts are harmless to you. Hop over the spikes when the turret has just fired.

#### L25 · Return to Sender (gold 30 s / silver 48 s)
<img src="Docs/images/levels/L25.png" width="720">

* **Hurdles:** a **closed gate** blocks the way to the exit; a round **target (T)** beside it, under the overhang.
* **How:** let the turret fire, then blast the bolt so it flies into the target. The gate opens; walk through.

#### L26 · Shutters (gold 30 s / silver 48 s)
<img src="Docs/images/levels/L26.png" width="720">

* **Hurdles:** three **timed gates** under a low ceiling, each open ~1.8 s and closed ~1.8 s, out of step with each other.
* **How:** wait at each gate for it to open, then walk through quickly. Don't jump: the ceiling is low.

#### L27 · Storm Lanes (gold 35 s / silver 56 s)
<img src="Docs/images/levels/L27.png" width="720">

* **Hurdles:** wind blowing **right** plus three bounce pads; islands at different heights; a high exit platform.
* **How:** pad launches get bent by the wind, so correct with a kick. Long flights drift a lot: land on the middle platform before the final jump.

#### L28 · No Ground (gold 35 s / silver 56 s)
<img src="Docs/images/levels/L28.png" width="720">

* **Hurdles:** 23 tiles of oil, so no reloading anywhere; four orbs.
* **How:** every orb is your next shell. Plan the chain before you leave the start.

#### L29 · Gauntlet Run (gold 45 s / silver 72 s)
<img src="Docs/images/levels/L29.png" width="720">

* **Hurdles:** pad into a left-blowing wind; an oil-covered platform; an orb; a turret; a gate opened by a target (T).
* **How:** one section at a time: pad → oil platform (no reload!) → orb → turret platform. Reflect a bolt into the target to open the gate, then go on to the exit.

#### L30 · Lightning Rod (gold 90 s / silver 144 s): grand finale
<img src="Docs/images/levels/L30.png" width="480">

* **Hurdles:** a tall storm tower with wind pushing **left** the whole way up; oil near C1; a turret; a gate with a target; a bounce pad; **3 checkpoints**.
* **How:**
  1. From **C1** (stand right of the oil so you can reload), hop onto the **first plank**, then kick up-right onto the **C2** ledge.
  2. The turret is on C2's ledge. Reflect a bolt into the **target (T)** to open the gate (optional).
  3. Hop to the **second plank**, then kick up-left onto the **C3** platform.
  4. Walk onto the **bounce pad**, grab the **orb**, land on the **top plank**, then kick right onto the exit platform.

---

## 8. Gauntlet mode

Unlocked by clearing Level 30.

* Play **all 10 levels of a world back to back** with **5 lives** for the whole run.
* Each wreck costs a life (shown at the top of the screen). Clearing a level goes straight into the next; times add up.
* Lose all 5 and you see **GAUNTLET OVER** with levels cleared, total time and your best run. Choose Retry Run or Main Menu.
* Start it from the main menu (World 1) or from level select (**World Gauntlet** for the selected world).

Tip: a slower route you're sure of beats a risky shortcut that may cost a life.

---

## 9. Settings and assists

| Setting | What it does |
|---|---|
| Master / Music / SFX volume | Sound levels |
| Screen shake | How strongly the camera shakes |
| Fullscreen, VSync, Resolution | Display |
| Controls | Click an action to rebind it; *Reset Controls* restores defaults |

| Assist | Effect | Good for |
|---|---|---|
| **Aim Trajectory Preview** | Dotted line showing where the next kick will send Pip | Learning the kick |
| **Game Speed 80 %** | Runs the whole game at 80 % speed | Crushers, lava, bolts |
| <img src="Docs/images/icons/ui_icon_shell_full.png" height="20"> **Third Shell** | Carry 3 shells instead of 2 | More room for mistakes |

Assists never lock anything away.

---

## 10. Troubleshooting

| Problem | Answer |
|---|---|
| I clicked but nothing happened. | You're out of shells (top-left icons). Land on normal ground to reload; oil never reloads. |
| Pip went the wrong way! | The kick goes **opposite** to where you aim. To go up, aim down. |
| I can't steer in the air. | Correct: walking works only on the ground. Your next shot is your steering. |
| I keep missing a ledge by a little. | Use a two-shot move: fire the second shell near the top of the first hop. |
| The crate won't move. | Get within about 2.5 tiles and point the cannon **at** it. |
| I keep dying at the same crusher. | Watch one full cycle. Go right after it lifts. |
| A bolt keeps hitting me. | Aim at the incoming bolt and fire. The blast reflects it. |
| I want a perfect run. | Press **R** to restart instantly. |

<p align="center"><b>Have fun, and remember: aim away from where you want to go.</b></p>
