# Arachnos Soldier team targets

What an Arachnos Soldier needs on an end-game team of eight. [Team targets](README.md) explains the parts of an entry.

**State: approved as starting values** by the maintainer on 2026-12-28. No four-star play has tested them yet.
One legal build is known to meet all of them together. It is not among the sample builds.

## Crab Spider, damage from melee range

### Role

Area and single-target damage, plus defense, chance to hit and damage buffs for the whole team.
The Soldier's damage scale is 1.0 for both melee and ranged attacks, so ranged attacks lose nothing when used from melee range.

### What the team supplies

| Supplied | By |
| --- | --- |
| Holding the enemies' attention | A Tanker, through Gauntlet. Characters that deal more damage draw attention before the Soldier does |
| At least 5% defense and 5% resistance at all times, more just after each use | Barrier, used in turns. One Barrier Core Epiphany still gives 5% at the end of its 120 seconds |
| Healing, and lower enemy defense and resistance | Support characters |

That a Tanker holds the enemies' attention is the maintainer's account of team play, not a measurement.

### What reaches this character

Mostly splash from the attacks aimed at the Tanker: 65% from attacks that hit an area, 20% from single-target attacks at range and 15% from single-target attacks up close.
These shares are a planning estimate, not a measurement.

Not all splash is checked against area defense. On the four-star Imperious Task Force, 41% of the damage from area attacks is
[checked against melee defense](../end-game-content.md#defense-each-attack-is-checked-against).

### Targets

Totals as Mids shows them, without teammates' buffs. The profiles are in [end-game content](../end-game-content.md).

| Target | Value | Why | Set by |
| --- | --- | --- | --- |
| Area defense | 59% or more | Most of the splash is checked against it, and most trial enemies bottom out at 58.75%. On the four-star task forces every point past that still helps | BAF and Lambda trials |
| Melee and ranged defense | 45% or more | Covers melee-checked splash and the attacks the Tanker does not hold. More still helps, but costs area defense or resistance | Planning estimate |
| Smashing and lethal resistance | 80% | Barrier adds the 5% that reaches the Soldier's cap of 85% | The Soldier's cap |
| Energy and negative resistance | 70% or more | Together, 39% to 80% of the damage in every profile | Planning estimate |
| Toxic resistance | 70% or more | 15% of melee-checked damage on the four-star Lady Grey, and at most 7% of all damage in any profile | Planning estimate |
| Psionic resistance | 45% or more | 23% of the damage on the four-star Lady Grey and 15% on the trials | Planning estimate |
| Chance to hit an enemy four levels higher | 95% | The most the game allows. Four-star enemies have 25% more defense | The game's limit |
| Attacking without a pause | 75 seconds or more | Long enough to defeat a large spawn without help | Planning estimate |

The resistance cap is `attrib_resistance_max` in `data/canonical/archetypes/arachnos_soldier.json`.

### What is not a target

- **Fire and cold resistance.** Each is at most 3% of the damage in any profile. What set bonuses bring is enough.
- **Smashing and lethal resistance past 80%.** Barrier covers the rest.
- **Hasten without a gap.** Attacks already fill the time.
