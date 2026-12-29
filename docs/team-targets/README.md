# Team targets

Team targets are the values an end-game build needs for its character to do well on a team.
Each archetype gets one page, and every page has the same parts, so a player or an AI assistant checks any build the same way.

## Pages

| Archetype | Entries | State |
| --- | --- | --- |
| [Arachnos Soldier](arachnos-soldier.md) | Crab Spider, damage from melee range | Approved as starting values |

The other archetypes have no page yet. An epic archetype needs an entry for each branch or form:

- Arachnos Soldier: Crab Spider and Bane Spider
- Arachnos Widow: Night Widow and Fortunata
- Peacebringer and Warshade: each form

## Parts of an entry

| Part | What it says |
| --- | --- |
| Role | What the character does for the team |
| What the team supplies | Each thing the character does not have to bring, and who brings it |
| What reaches this character | The share of attacks from melee, range and area |
| Targets | Each value, the reason for it, and the [content profile](../end-game-content.md#content-profiles) that sets it |
| What is not a target | Values that look useful but do not help this role |

An entry holds no slotting.

## Rules for a value

- It comes from a content profile or a cap in the game data, never from one build's totals. A value that has neither source is marked as a planning estimate.
- At least one legal build meets all of an entry's values together and keeps the damage its role needs.
- It leaves out teammates' buffs, so it compares directly with the totals Mids shows.
- The maintainer approves it. Until then its state is "proposed".

No command or MCP tool checks a build against its targets yet. Feature F-42 in the [PRD](../PRD.md#feature-inventory) says what that check reports.

## Related

- [Game design ideas behind a good build](../game-design.md): why a role needs enough of a value, not the most of it.
