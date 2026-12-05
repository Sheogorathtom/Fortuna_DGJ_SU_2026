using System.Linq;
using System.Text;
using Fortuna.Core.Auction;
using Fortuna.Core.Cards;
using Fortuna.Core.Match;

namespace Fortuna.Game.UI
{
    /// <summary>
    /// Тексты экрана правил (английский, только ASCII: в шрифте игры нет кириллицы и многих знаков).
    /// Числа и включённые механики берутся из MatchRules (то есть из MatchConfig), карты — из каталога боя,
    /// поэтому экран всегда совпадает с тем, как игра настроена сейчас.
    /// </summary>
    public static class RulesText
    {
        private const string Accent = "#E8B34A";

        public static readonly string[] TabNames = { "Controls", "Mechanics", "Cards", "Story" };

        public static string For(int tab, MatchRules rules)
        {
            switch (tab)
            {
                case 0: return Controls(rules);
                case 1: return Mechanics(rules);
                case 2: return Cards(rules);
                default: return Story();
            }
        }

        private static void Head(StringBuilder sb, string title) => sb.Append("\n<size=120%><b><color=").Append(Accent).Append('>').Append(title).Append("</color></b></size>\n");

        private static void Item(StringBuilder sb, string key, string text) => sb.Append("<b>").Append(key).Append("</b> - ").Append(text).Append('\n');

        // ---------- Controls ----------

        public static string Controls(MatchRules rules)
        {
            var ex = rules.Experimental;
            var sb = new StringBuilder();
            Head(sb, "Menu and intro");
            Item(sb, "Play / Rules / Quit", "buttons in the main menu. Enter or Space also starts the game.");
            Item(sb, "Space", "next line of the Devil's speech (the first press finishes the line).");
            Item(sb, "Esc", "skip the intro.");

            Head(sb, "Auction");
            Item(sb, "+1 / +2 / +5  (keys 1, 2, 5)", "add that many coins to your bid.");
            Item(sb, "Reset  (Backspace)", "clear what you have added.");
            Item(sb, "Place  (Enter)", "send the bid. It must be higher than the current bid and not more than your coins, otherwise a window explains why.");
            Item(sb, "Pass  (P)", "give the lot up; the last bidder takes it.");
            Item(sb, "Enter / Esc", "close the explanation window.");

            Head(sb, "Battle");
            Item(sb, "Left mouse", "select your unit or a card, then click a highlighted cell to move, summon, attack or cast. Click the selected unit again to deselect.");
            Item(sb, "Right mouse / Esc", "cancel the selection.");
            Item(sb, "Q  or  Rotate (Q) button", "switch the variant of a diagonal ability.");
            Item(sb, "Next button", "end your turn.");
            Item(sb, "Speed button", "animation speed 1x / 2x / 3x. Click the screen to skip the current animation.");
            Item(sb, "Hover a unit", "shows its stats and the cells it can reach: white for your units, red for enemies.");
            if (ex.CardZoom) Item(sb, "Hover a card in your hand", "enlarges the card and shows a short description of what it does.");
            if (ex.DamagePreview) Item(sb, "Hover an enemy you can hit", "previews the damage and the counter-attack.");
            if (ex.OneClickAttack) Item(sb, "Click an enemy unit", "your selected unit walks next to it and attacks in one click.");
            if (ex.OpponentDeckButton) Item(sb, "Cards button", "shows your 7 cards and the Devil's 7 cards. Which of them lands in your hand is random.");
            Item(sb, "Enter", "auto-play: the game makes random legal moves for you so you can just watch. Press Enter again to stop.");
            Item(sb, "Click or any key", "skips the big card that is shown when a card is played.");

            Head(sb, "Anywhere");
            Item(sb, "F9", "turn the retro screen filter on and off.");
            return sb.ToString();
        }

        // ---------- Mechanics ----------

        public static string Mechanics(MatchRules rules)
        {
            var ex = rules.Experimental;
            var a = rules.Auction;
            var b = rules.Battle;
            var general = b.GeneralStats;
            var sb = new StringBuilder();

            Head(sb, "Match");
            sb.Append($"Win {rules.WinsNeeded} rounds to win the match. A round is an auction followed by a battle. Before every round cards, coins, HP and the board are reset.\n");
            sb.Append("Who opens the first lot and moves first: you in round 1, the Devil in round 2, you in round 3.\n");
            sb.Append("If both generals fall at the same moment the round is a draw: it is replayed with a new auction and the same first player.\n");

            Head(sb, "Auction");
            sb.Append($"Each side has {a.StartingCoins} coins. {a.DeckSize} cards are sold and each side ends up with exactly {a.CardsPerPlayer}. Unspent coins are lost after the auction.\n");
            if (a.Mode == AuctionMode.Free) sb.Append("Free mode: any mix of units and abilities.\n");
            else sb.Append($"Restricted mode: units are sold first, then abilities. Each side takes exactly {a.UnitsPerPlayer} units and {a.AbilitiesPerPlayer} abilities.\n");
            sb.Append($"The current lot is open to both sides. The opener bids at least {a.MinOpeningBid}. Then the sides take turns to raise or pass. When one passes, the last bidder takes the card and pays.\n");
            sb.Append(ex.BidMode == BidMode.KeepMyLast
                ? "Your bid on the same lot starts from your last bid; on a new lot it starts from 0.\n"
                : "Your own bid starts from 0 on each of your turns. +1 / +2 / +5 build it up.\n");
            if (ex.SecretLots && ex.SecretLotCount > 0)
                sb.Append($"Secret lots: {ex.SecretLotCount} lot(s) per auction lie face down. You only see the type (unit or ability); the card is shown to both sides after the sale.\n");
            sb.Append("Special cases: a side that already has all its cards gives the rest to the other side for free. A side with no coins can only receive cards for free: the other side takes each lot free or passes, and a passed lot goes to the penniless side. If nobody has coins, cards are dealt free in turns. If you cannot afford a raise, you can only pass.\n");

            Head(sb, "Battle: board and mana");
            sb.Append($"The board is {b.BoardWidth} columns by {b.BoardHeight} rows. The generals start in the middle row at opposite edges: {general.MaxHp} HP, attack {general.Attack}, move up to {general.MoveRange} cells.\n");
            sb.Append($"Mana: the first player starts with {b.FirstPlayerStartingMana}, the second with {b.SecondPlayerStartingMana}. It grows by {b.ManaGrowthPerTurn} on each of your turns up to {b.MaxMana}. Unspent mana does not carry over.\n");
            sb.Append($"Hand: you hold {b.HandSize} cards drawn at random from your 7. A played card goes straight back into the deck and your hand is refilled at the start of your next turn.");
            if (ex.ReturnUnitCardOnDeath) sb.Append(" Exception: the Mage card stays out of the deck until that Mage dies.");
            sb.Append('\n');

            Head(sb, "Battle: your turn");
            sb.Append("In any order: summon, cast abilities, move, attack. Press Next to pass the turn.\n");
            sb.Append("Summon: put a unit on a free cell among the 8 around your general or any of your units. It acts from your next turn.\n");
            sb.Append($"Move: generals up to {general.MoveRange} cells, other units up to 2. A diagonal step costs 2. You can walk through your own units, never through enemies. One move and one attack per turn, and no moving after attacking.\n");
            sb.Append("Attack: hit any of the 8 neighbouring cells. The defender hits back at the same time, even if it dies. A stunned defender does not hit back.\n");
            sb.Append("Stun: a stunned unit cannot move or attack on its next turn.");
            if (ex.StunSparesGenerals) sb.Append(" Generals are immune to stun.");
            sb.Append('\n');
            sb.Append(ex.Overheal
                ? $"Healing can lift a unit up to {ex.OverhealCap} HP above its maximum. A general never goes above its maximum.\n"
                : "Healing never lifts HP above the maximum.\n");
            if (ex.OccupyKilledCell) sb.Append("A unit that kills an enemy by attacking and survives steps into the dead unit's cell.\n");
            if (ex.BuffAttackLimit) sb.Append($"The attack buffs on one unit add up to at most +{ex.BuffAttackCap}.\n");
            sb.Append("Attack buffs target one unit of either side, not a general, and last until the end of the battle.\n");
            sb.Append("You win the round when the enemy general's HP drops to 0. Losing other units does not decide the round.\n");
            if (b.TurnLimit > 0) sb.Append($"Turn limit: after {b.TurnLimit} turns the general with more HP wins; equal HP is a draw.\n");

            if (ex.Storm)
                sb.Append($"\nStorm: from battle round {ex.StormStartRound}, at the end of every round both generals take damage: {ex.StormFirstDamage} first, then +{ex.StormDamageStep} more each round.\n");
            if (ex.Shrink)
                sb.Append($"Shrinking board: at the end of battle rounds {ex.ShrinkRound1} and {ex.ShrinkRound2} the two outer columns vanish (up to {ex.ShrinkCount} times).\n");

            if (ex.Perks)
            {
                Head(sb, "Perks");
                sb.Append($"After a lost round the loser picks 1 of {ex.PerkChoices} random perks for the next round. A perk lasts one round (a replayed draw included). There are no perks in round 1.\n");
                foreach (var perk in PerkRules.Pool(ex))
                    sb.Append("<b>").Append(PerkPanel.NameOf(perk)).Append("</b> - ").Append(PerkPanel.DescriptionOf(perk, ex)).Append('\n');
            }
            return sb.ToString();
        }

        // ---------- Cards ----------

        public static string Cards(MatchRules rules)
        {
            var ex = rules.Experimental;
            var cards = rules.Battle.Cards.All
                .OrderBy(c => c.Kind).ThenBy(c => c.ManaCost).ThenBy(c => c.DisplayName)
                .ToList();
            var sb = new StringBuilder();

            var units = cards.Where(c => c.Kind == CardKind.Unit).ToList();
            var spells = cards.Where(c => c.Kind != CardKind.Unit).ToList();
            Head(sb, "Units");
            sb.Append("The general is not a card. Units are summoned next to your general or your units.\n\n");
            foreach (var card in units) AppendCard(sb, card, ex);
            Head(sb, "Abilities");
            sb.Append("Abilities hit every unit in the area, yours and the enemy's, generals included. The target cell can be any cell of the board. A line goes from edge to edge.\n\n");
            foreach (var card in spells) AppendCard(sb, card, ex);
            return sb.ToString();
        }

        private static void AppendCard(StringBuilder sb, CardData card, ExperimentalRules ex)
        {
            sb.Append("<b>").Append(card.DisplayName).Append("</b>   ").Append(card.ManaCost).Append(" mana");
            if (card.Kind == CardKind.Unit) sb.Append("   ATK ").Append(card.UnitStats.Attack).Append("   HP ").Append(card.UnitStats.MaxHp);
            sb.Append('\n').Append("<size=85%>").Append(CardText.Brief(card, ex)).Append("</size>\n\n");
        }

        // ---------- Story ----------

        public static string Story()
        {
            var sb = new StringBuilder();
            Head(sb, "A game for your soul");
            sb.Append("You wandered the dark for a long time, traveler, and now the Devil has caught you. He could kill you on the spot, but that is dull. So he offers a game instead.\n\n");
            sb.Append("Win, and you walk out alive. Lose, and you become his.\n\n");
            sb.Append("He has split your soul into three parts and sealed each in its own vessel. That is your three rounds: win at least two of them and your soul is saved.\n\n");
            sb.Append("But every round you lose cracks a vessel. When it bursts, that part of your soul spills out and becomes one of his servants: a faceless imp with empty eyes. The Devil could use more hands.\n\n");
            sb.Append("Each round starts with an auction: twenty coins, fourteen cards, seven for each of you. Then comes the battle of the generals on the board. The side whose general still stands wins the round.\n");
            return sb.ToString();
        }
    }
}
