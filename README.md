# Fortuna

**A game for your soul.** A single-player card game against the Devil: win cards at an auction, then fight with them on a 5x9 tactical board. Win two rounds out of three and your soul is saved.

Built with **Unity 6 (6000.3.16f1)**, URP, the Input System and TextMeshPro.

## The game

A match is up to three rounds. Each round is an **auction** followed by a **battle**. Before every round cards, coins, HP and the board are reset.

### Auction
- Each side has 20 coins. 14 cards are sold, 7 for each side. Unspent coins are lost.
- The current lot is open, the deck is hidden. The opener bids at least 1, then the sides raise or pass. The last bidder takes the card and pays.
- Modes: *free* (any mix) and *restricted* (3 units + 4 abilities each), set in `MatchConfig`.
- Special cases (a full hand, no coins left, and so on) are described on the in-game **Rules** screen and in `GDD.md`.

### Battle
- Board: 5 rows x 9 columns. The generals (25 HP, attack 2, move 3) start in the middle row at opposite edges.
- Mana: 2 for the first player, 3 for the second, +1 per own turn, maximum 6, nothing carries over.
- Your 7 bought cards are your deck; you hold 4 random ones. A played card goes back to the deck and the hand is refilled next turn.
- Each turn, in any order: summon, cast abilities, move, attack. One move and one attack per unit; no moving after an attack.
- Attacks hit the 8 neighbouring cells and the defender strikes back at the same time (a stunned defender does not).
- You win a round by bringing the enemy general to 0 HP.

### Cards
| Units | Abilities |
| --- | --- |
| Minion, Healer, Mage (summons minions) | Fireball, Heal, Stun in several shapes (point, column, row, diagonal, 3x3, whole board), Attack buffs |

The full card list with the current numbers is on the in-game Rules screen (**Rules** button in the main menu).

## Rule profiles

All FIXES_v2 mechanics are switchable in `MatchConfig` (`Profile`). The numbers (coins, mana, HP, perk sizes, and so on) are shared by all profiles and live in the Inspector.

| Profile | What it is |
| --- | --- |
| **Classic2** (default, the main profile and the one used for builds) | Classic as the base plus the mechanics we picked from Experimental |
| Classic | All new mechanics off, the original rules |
| Experimental | All new mechanics on, including Storm and Shrink |
| Custom | Every checkbox on its own |

**Classic2 adds on top of Classic:**
- Mage: fewer minions (3), minions act from the next turn, the Mage card returns to the deck only when that Mage dies.
- Auction: your bid on a lot starts from your last bid (`KeepMyLast`); one secret lot per auction (only its type is visible).
- Perks: the loser of a round picks one of 3 random perks for the next round (Treasury, Rush, Fortress, Initiative, Knack).
- Battle: overheal, a unit that kills by attack takes the dead unit's cell, generals are immune to stun, the sum of attack buffs is capped.
- Interface: damage preview, one-click attack, card zoom in hand, the Cards button (your 7 cards and the Devil's 7), game feel (numbers, shake, sound).

Not in Classic2: Storm, Shrink, round growth, the Mage "cross only" summon.

## Controls

| Where | Input |
| --- | --- |
| Menu | Play / Rules / Quit; Enter or Space starts |
| Intro | Space next line, Esc skip |
| Auction | `+1 +2 +5` (keys 1, 2, 5), Reset (Backspace), Place (Enter), Pass (P) |
| Battle | Left mouse select / act, right mouse or Esc cancel, Q rotate a diagonal ability, **Next** ends the turn, **Speed** 1x/2x/3x, **Cards** shows all cards |
| Battle | **Enter** auto-play (random legal moves for you, to just watch); Enter again to stop |
| Anywhere | F9 retro filter on / off |

## Getting started

1. Install **Unity 6000.3.16f1** (Unity Hub).
2. Open the project folder, then open `Assets/_Project/Scenes/Match.unity` and press Play. `Match` is the main scene (auction, then battle, on one scene). `Auction.unity` and `Battle.unity` run one phase on their own for debugging.
3. Tests: *Window > General > Test Runner > EditMode > Run All*.

### Building the game (.exe)
- *File > Build Profiles*, platform **Windows**. `Match.unity` must be the first scene in the list.
- The build uses the profile set in `Assets/_Project/Data/MatchConfig.asset`. Keep `Profile` on **Classic2**.
- Match logs are written to `Application.persistentDataPath/MatchLogs` in a build (to `MatchLogs/` in the project folder in the editor).

## Architecture

Game logic is plain C# without `UnityEngine`. Unity only shows the state and takes input.

```
UI / Bot --> ICommand --> Rules.Validate --> Execute(State) --> List<IGameEvent> --> View (animation queue)
MatchState --> AuctionState --> GameState (battle)
```

- State changes only through commands. `Execute` returns events; the view reads events and never changes state.
- An effect (damage, heal, stun, summon, buff) is separate from an area shape (point, row, column, diagonal, 3x3, whole board). A new card is data; a new effect or shape is one class.
- `GameState.Clone()` and `AuctionState.Clone()` are deep: the bot simulates on a copy.
- Randomness comes only from a seeded `GameRandom`, so tests are deterministic.
- The bot plays with the same commands as the player (`IBotStrategy` for battle, a separate bid evaluator for the auction).

| Assembly | Folder | Contents |
| --- | --- | --- |
| `Fortuna.Core` | `Assets/_Project/Scripts/Core` | match, auction, battle model, commands, rules, effects, shapes, events, cards |
| `Fortuna.AI` | `Assets/_Project/Scripts/AI` | bot strategy, position and bid evaluation |
| `Fortuna.Game` | `Assets/_Project/Scripts/Game` | view, input, UI, ScriptableObject configs |
| `Fortuna.Core.Tests`, `Fortuna.Game.Tests` | `Assets/_Project/Tests/EditMode` | EditMode tests |

Numbers are not in code: `MatchConfig` (coins, mana, limits, mode, profile), `CardDefinition` assets (cost, attack, HP, effect, shape), the ability pool and `VisualConfig` / `SoundConfig` (look and sound).

## Repository layout

```
GDD.md                 game design document (rules, in Russian)
CLAUDE.md              working notes and rule clarifications for the AI-assisted workflow
FIXES_v2*.md           the FIXES_v2 mechanics and the decisions on them (in Russian)
docs/CHANGES.md        what matches the GDD and what changed
Assets/_Project/       the game: Data, Scenes, Scripts, Tests, Art
Assets/Assets/         third-party and imported art packs
```

`docs/references/` and `Assets/Screenshots/` are local only and are not committed.

## Credits
- Models, tiles and UI sprites from the **Kenney** packs in `Assets/Assets` (CC0). The other packs there (cards, characters, board textures, walls and incubators) are not Kenney's: add their authors and licenses here before publishing.
- Game design and code: the Fortuna team.
