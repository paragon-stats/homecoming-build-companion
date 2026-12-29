# End-game content

The enemies in each kind of end-game content: how often they hit, and what damage they deal from each attack position.
Each kind of content is a content profile, and an end-game number for a build is measured against a named profile.
The profiles are the same for every archetype; [team targets](team-targets/README.md) turn them into values for one.

Enemy values were read from `data/canonical/` on 2026-12-28. The shares are calculated from them, with the assumptions and [limits](#limits) below.

## Content profiles

| Profile | Star level | Enemy files under `data/canonical/entities/` | Enemies with a readable attack |
| --- | --- | --- | --- |
| Imperious Task Force, four stars | 4 | Groups `Romans` and `Romans_Beasts` with a hard-mode condition, the hard-mode Nictus of the Romulus fights, `5thcolumn_vandal_itf_hm` | 23 |
| Lady Grey Task Force, four stars | 4 | Group `Rikti` with a hard-mode condition, or `_hm` in the file name | 35 |
| BAF and Lambda trials | None | `praetorianidfendgame_*`, `praetorianwarworksendgame_*`, `siege_siege_new`, `nightstar_nightstar_updated`, `marauder_marauder` | 53 |
| Labyrinth | None assumed | `miscellaneous_labyrinth_*` | 129 |

- A hard-mode condition is an entry under `conditions` in the enemy's file that requires `Challenge?(HardMode)`. It changes the enemy's powers, and for some enemies the class.
- The `romans_*_endgame` files are not in the profile. They belong to a separate group, the Incarnate Cimeroran Traitors of Sister Valeria's missions.
- The default Lady Grey Task Force is very different from the four-star one. The default versions of both task forces have no profile here.
- A "Master of" run uses the profile of its own content.

## Star level buffs

Every enemy gets these at each star level, from `data/canonical/powers/challenge_empowerment/`:

| Buff | 2 stars | 3 stars | 4 stars |
| --- | --- | --- | --- |
| Chance to hit | +10% | +20% | +25% |
| Defense | +15% | +20% | +25% |
| Damage | +20% | +30% | +40% |
| Smashing and lethal resistance | +10% | +15% | +20% |
| Resistance to everything else | +10% | +20% | +30% |

At four stars all enemies also resist confuse, and bosses and elite bosses have magnitude 10 knockdown protection. Arch-villains do not get it.

The beta patch notes of 2022-08-20 give +30% chance to hit and +30% defense at four stars.
Game data ranks above patch notes in the [order of sources](survivability-planning.md#sources-in-order-of-authority), so this page uses 25%.

## Chance to hit

The base value comes from the enemy's class under `data/canonical/archetypes/`.
The last column is the defense at which the enemy's chance to hit reaches the 5% floor.
Accuracy then multiplies the result, as [survivability planning](survivability-planning.md#chance-to-be-hit) explains.

| Profile | Base chance to hit | With the star level buff | Defense where it bottoms out |
| --- | --- | --- | --- |
| Imperious Task Force, four stars | 50% for Romans up to elite boss, 63.75% for arch-villains and most Nictus | 75% to 88.75% | 70% to 83.75% |
| Lady Grey Task Force, four stars | 50% for most, 63.75% for elite bosses and arch-villains | 75% to 88.75% | 70% to 83.75% |
| BAF and Lambda trials | 63.75% for most | No star level | 58.75% |
| Labyrinth | 63.75% to 65% | No star level assumed | 58.75% to 60% |

The table leaves out enemy Tactics. At four stars some leaders give every enemy within 60 feet another +25% chance to hit, and up to four of these stack.
Near one leader, the four-star enemies bottom out 25 points higher, at 95% defense or more.
The leaders are the Legatus, the Captor, Romulus, the Vandal and an elite Dark Dwarf on the Imperious Task Force, and the Chief Soldier, the Magus and the Yeti on the Lady Grey.
Source: `data/canonical/powers/challenge_empowerment/tactics_hm4/`.

## Defense each attack is checked against

Percent of damage checked against each defense, before anyone holds the enemies' attention. Enemies that hit harder count for more.

| Profile | Melee | Ranged | Area | No position | Hits automatically |
| --- | --- | --- | --- | --- | --- |
| Imperious Task Force, four stars | 56 | 23 | 20 | - | - |
| Lady Grey Task Force, four stars | 41 | 26 | 17 | 16 | - |
| BAF and Lambda trials | 36 | 31 | 33 | - | - |
| Labyrinth | 57 | 8 | 28 | - | 8 |

The power's `attack_types` set the defense, not its shape. An attack that hits a group can be checked against melee defense:

- On the four-star Imperious Task Force, 41% of the damage from area attacks is checked against melee defense. Push Back, a cone that most Romans use, is one of them.
- On the BAF and Lambda trials it is 12%, and on the other two profiles under 2%.

What reaches one character depends on its role, so each [team targets](team-targets/README.md) entry gives its own shares.

## Damage types by defense checked

Percent of the damage in each row. A dash marks a type under 2%. Damage with no listed type is left out, so a row can add up to less than 100.

| Profile | Defense | Smashing | Lethal | Fire | Cold | Energy | Negative | Toxic | Psionic |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Imperious Task Force, four stars | Melee | 28 | 32 | - | - | 2 | 36 | - | - |
| Imperious Task Force, four stars | Ranged | 2 | 31 | - | - | - | 61 | - | - |
| Imperious Task Force, four stars | Area | 2 | 47 | 3 | - | - | 44 | - | - |
| Lady Grey Task Force, four stars | Melee | 23 | 20 | 2 | - | 37 | - | 15 | - |
| Lady Grey Task Force, four stars | Ranged | - | - | 4 | 6 | 50 | 4 | 2 | 34 |
| Lady Grey Task Force, four stars | Area | 7 | 22 | 6 | 5 | 49 | 2 | 4 | 5 |
| Lady Grey Task Force, four stars | No position | 17 | - | - | - | - | - | - | 83 |
| BAF and Lambda trials | Melee | 36 | 6 | - | - | 29 | - | - | 29 |
| BAF and Lambda trials | Ranged | 3 | 2 | 3 | - | 76 | - | - | 15 |
| BAF and Lambda trials | Area | 10 | 7 | 3 | - | 77 | - | 2 | - |
| Labyrinth | Melee | 5 | 3 | - | - | 2 | 85 | - | 4 |
| Labyrinth | Ranged | 11 | 3 | 6 | 3 | 14 | 50 | 6 | 7 |
| Labyrinth | Area | 5 | 5 | - | - | 4 | 81 | 2 | - |

All positions together:

| Profile | Smashing | Lethal | Fire | Cold | Energy | Negative | Toxic | Psionic |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Imperious Task Force, four stars | 17 | 34 | - | - | - | 44 | - | - |
| Lady Grey Task Force, four stars | 13 | 12 | 3 | 2 | 37 | 2 | 7 | 23 |
| BAF and Lambda trials | 17 | 5 | 2 | - | 60 | - | - | 15 |
| Labyrinth | 8 | 3 | - | - | 3 | 77 | 4 | 3 |

## Hazards that totals do not answer

A character avoids these by moving. No defense or resistance target covers them.

- **Neural Nullifier**, on the four-star Lady Grey Task Force: a radius of 8 or 12 feet. It takes 75% defense and 150% resistance, and terrorizes.
  Sources: `data/canonical/powers/rikti/rikti_hm_lgtf/` and the patch record of 2024-03-26.
- **Ultra-Condensed Gas, Leaking Anti-Matter and the laboratory gas**: toxic, psionic and energy damage.

## How the figures were measured

- Each enemy's damaging click powers were read at level 54 and counted as used each time they recharge.
- An enemy is weighted by its rank's share of a large-team spawn, and an attack by the damage it deals.
- The defense checked is the position named in the power's `attack_types`.

## Limits

- The shares came from scripts that are not in the repository. Issue #312 replaces them with a tool that is.
- Enemy pets, damage patches and damage auras were not read.
- One spawn make-up is assumed for all four profiles.
- A few enemies that hit very hard shift the shares. When every enemy counts equally, 55% of trial attacks are checked against ranged defense and 25% against melee.
- No combat log is confirmed as four-star, so nothing here has been checked against play.

## Related

- [Team targets](team-targets/README.md): what each archetype needs against these enemies.
- [Survivability planning](survivability-planning.md): the hit formula and the general planning figures.
