# Game design ideas behind a good build

A good build is a set of meaningful choices for one role and one kind of content. It is not the build with the largest totals.
This page explains why, using ideas from game designers, sports statistics and City of Heroes players.
It is for players deciding on a build and for AI assistants advising them.

The counts of what players pick come from 203 Arachnos Soldier builds, read in December 2026. They cover Soldiers only.
The builds are a private collection of public posts, and the counting scripts are not in the repository.
The ideas apply to every archetype, but the counts have not been repeated for another one.

## A good choice gives something up

Sid Meier says "Good decisions are situational." The [report of that 2012 talk](https://gamedeveloper.com/design/gdc-2012-sid-meier-on-how-to-see-games-as-sets-of-interesting-decisions)
adds that interesting decisions involve a trade-off, and that a choice is probably not interesting if players always pick the same option.

A Bane Spider who fights with the mace has this decision when the attack chain has a gap.
Poisonous Ray hits one enemy at range and lowers its defense. Frag Grenade hits a group and knocks it back. Either can fill the gap, and the pick is then gone for anything else.

**For a build:** name what each optional pick gave up. If nothing competed for it, the pick was not a decision and needs no debate.

## Every pick and slot is spent from a budget

Ian Schreiber compares unlike things by putting "everything in terms of the resource cost".
He counts any drawback or limitation as a cost ([cost curves](https://gamebalanceconcepts.wordpress.com/2010/07/21/level-3-transitive-mechanics-and-cost-curves/)).

A build's budget is [24 power picks and 67 added slots](style-guides/build-rules/hard-limits.md), and some powers cost more than they show.
Weave needs two of Boxing, Kick and Tough first, so its defense costs three picks.
Vengeance shows the reverse: 24 of the 26 Soldier builds with it hold the recharge piece of Luck of the Gambler there, and 22 of those hold nothing else in it.
Most of what that pick buys is a place for the bonus.

**For a build:** judge a power by its whole price and its real purpose. A pick made for its slots can be sound, and the build should say so.

## A power's value depends on what it faces

Schreiber also describes games where options counter each other. No option has a fixed worth there, because
"each choice wins sometimes and loses sometimes" ([intransitive mechanics](https://gamebalanceconcepts.wordpress.com/2010/09/01/level-9-intransitive-mechanics/)).
In City of Heroes the content plays the part of the opponent.

Psionic resistance shows it. On the four-star Lady Grey Task Force, 23% of the damage is psionic.
On the four-star Imperious Task Force it is under 2% ([end-game content](end-game-content.md#damage-types-by-defense-checked)).
The same slots protect the character in one and do almost nothing in the other.

**For a build:** ask which content comes first, then judge the powers. "Is this power good?" has no answer until the content is named.

## Enough survival, then something else

One Homecoming player, Yomo Kimyata, writes about damage: "Unless you are having a DPS contest, as long as you have enough you are sound as a pound"
([damage thread](https://forums.homecomingservers.com/topic/33831-what-is-good-dps-in-coh)).
Defense has a clearer "enough", because an enemy's chance to hit stops falling at a floor. Defense past that point helps only against debuffs.
Where the floor sits [depends on the enemy](survivability-planning.md#the-planning-figures): 45% defense for ordinary enemies, and 70% or more at four stars.

Players disagree about how much is enough at four stars:

- **Less of your own.** arcane writes: "Don't build for high defenses in a hard mode build… that's the opposite of the current meta."
  EnjoyTheJourney gives a reason: when a team can keep Barrier up constantly, slotting for defense "isn't necessary (or even necessarily helpful)"
  ([hard mode thread](https://forums.homecomingservers.com/topic/44626-hard-mode/)).
- **More of it.** Linea tells tanks: "That full offense proc build will get you squished like a grape in 4-star"
  ([Imperious Task Force thread](https://forums.homecomingservers.com/topic/37179-itf-hard-mode-recommendations/)).

One reading fits both: the first thread is about Dominators, and Linea addresses the character who holds the enemies' attention. The role sets the amount.

**For a build:** set the survival goal from the role and the content, meet it, then spend the rest on damage or the team.
[Team targets](team-targets/README.md) does this per role, and also lists what is not a target. No four-star play has tested its first values.

## Popular does not mean strong

Riot Games reads pick rate as a sign of strength in League of Legends only at the highest levels of play.
Below that, it does "not consider pick rate a strong indicator of power" ([balance framework](https://www.leagueoflegends.com/en-us/news/dev/dev-champion-balance-framework/)).

The Soldier counts sort powers by how many authors on the same path take them. A path is a style of play, such as the melee mace Bane Spider.
**Core** powers are taken by at least 75% of authors.
On the melee mace path, Shatter is core and Poisonous Ray is not. Even so, one of the authors fills the gap in the chain with Poisonous Ray.

**For a build:** start from the core, since the authors agree on it, and question a build that drops a core power.
A low count is no reason to refuse a pick. The count says how common a power is, not whether it is strong or why anyone took it.

## A build should work for the person playing it

ArenaNet wants Guild Wars 2 to have "builds for every profession that require less mastery to be effective",
while high mastery is still rewarded ([balance philosophy, copy of the forum post](https://devtrackers.gg/guild-wars-2/p/c19406d2-guild-wars-2-balance-philosophy)).

In City of Heroes, part of a build runs itself. Weave is a toggle and needs no attention once it is on.
Build Up is a click, and it pays only when the player presses it before the attacks that matter.
Two builds with the same totals can therefore ask for very different amounts of work, because Mids counts a click [as always on](survivability-planning.md#effects-the-mids-totals-leave-out).

**For a build:** ask how many attacks and clicks the player is comfortable with, and treat the answer as a limit.
A chain the player cannot keep up is worth less than a simpler one they can.

## Compare with the standard choice, not with nothing

Baseball's Wins Above Replacement adds up a player's contributions and compares them with a substitute who is easy to find.
FanGraphs, which publishes it, warns against treating it as "precise to the decimal point" ([Wins Above Replacement](https://library.fangraphs.com/misc/war/)).

The maintainer applies the same idea here: a build that tries to do too much may do no single thing well enough to be worth more than a more standard archetype.
A Crab Spider that splits its slots between summons, healing and attacks is compared with a Mastermind, a Defender and a Blaster.
What it brings that they do not is its [team role](team-targets/arachnos-soldier.md#role): area damage together with defense, chance to hit and damage buffs for everyone.

**For a build:** ask what the team gains from this character that a standard one would not bring. This is a question for judgment; nothing in the product computes it.

## One number hides the trade-offs

Raidbots, a World of Warcraft simulator, calls stat weights "a simple, coarse approximation at one very specific moment", because most stats multiply each other
([stat weights](https://support.raidbots.com/article/66-beware-of-stat-weights)). It recommends simulating the gear directly instead.

Defense and resistance multiply in the same way, so [the worth of one more point changes](survivability-planning.md#a-worked-comparison) with the build and the enemy.
The [pylon test](attack-chains.md#tools-and-resources) has a similar limit. It times one target, so it does not show what the build does to a crowd or for a team.

**For a build:** read a single figure as an answer to one question, and say which question. How this product should grade builds is still open in the [PRD](PRD.md#open-questions) (F-39).

## The build sets the options; the player plays them

By the maintainer's ruling, the only options in play are the powers in the build.
Playing is then positioning, recognizing patterns and filling the role the build was chosen for, with up to seven other players.

A Crab Spider with both ranged attacks and melee arms opens from a distance, then closes in and uses whichever attack is ready and in reach.
Against a group the area attacks come first. Against the last enemy standing, single-target attacks and debuffs take over. The build supplied those answers, and the player chose among them.

**For a build:** check that it has an answer for each situation its role will meet. Whether it is fun is the player's call; no build file or pick count can measure that.

## Related

- [Build types and goals](build-types-and-goals.md): the common goals and what each one optimizes for.
- [Team targets](team-targets/README.md): the values a role needs on an end-game team.
