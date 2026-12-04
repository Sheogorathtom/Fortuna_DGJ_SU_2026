using System.Collections.Generic;
using Fortuna.Core.Events;

namespace Fortuna.Core.Match
{
    /// <summary>Перки между раундами (FIXES_v2 §7.3). Проигравший раунд выбирает один из случайных; действует следующий раунд.</summary>
    public enum PerkId
    {
        /// <summary>+N монет на аукцион.</summary>
        Treasury,
        /// <summary>+N маны на старте.</summary>
        Rush,
        /// <summary>Генерал +N HP (к максимуму и текущему).</summary>
        Fortress,
        /// <summary>Видеть тайные лоты.</summary>
        Scouting,
        /// <summary>Выбрать, кто ходит первым (в бою и открывающий первый лот).</summary>
        Initiative,
        /// <summary>Первая способность в бою дешевле на N.</summary>
        Knack,
    }

    /// <summary>Перк, действующий в текущем раунде (и в его переигровках после ничьей).</summary>
    public sealed class ActivePerk
    {
        public PlayerId Owner { get; }
        public PerkId Perk { get; }
        /// <summary>Для Инициативы: кто ходит первым.</summary>
        public PlayerId? FirstPlayer { get; }

        public ActivePerk(PlayerId owner, PerkId perk, PlayerId? firstPlayer)
        {
            Owner = owner;
            Perk = perk;
            FirstPlayer = firstPlayer;
        }
    }

    public static class PerkRules
    {
        public static readonly PerkId[] All =
        {
            PerkId.Treasury, PerkId.Rush, PerkId.Fortress, PerkId.Scouting, PerkId.Initiative, PerkId.Knack,
        };

        /// <summary>Какие перки вообще могут выпасть: Разведка бессмысленна без тайных лотов.</summary>
        public static List<PerkId> Pool(ExperimentalRules rules)
        {
            var pool = new List<PerkId>(All);
            if (!rules.SecretLots || rules.SecretLotCount <= 0) pool.Remove(PerkId.Scouting);
            return pool;
        }

        /// <summary>Случайные N разных перков из пула (зерно матча).</summary>
        public static List<PerkId> Roll(ExperimentalRules rules, GameRandom random)
        {
            var pool = Pool(rules);
            random.Shuffle(pool);
            int count = System.Math.Min(rules.PerkChoices, pool.Count);
            return pool.GetRange(0, count);
        }
    }

    /// <summary>Проигравшему раунд предложены перки: ждём выбора.</summary>
    public sealed class PerkOffered : IGameEvent
    {
        public PlayerId Player { get; }
        public IReadOnlyList<PerkId> Options { get; }

        public PerkOffered(PlayerId player, IReadOnlyList<PerkId> options)
        {
            Player = player;
            Options = options;
        }

        public override string ToString() => $"PerkOffered {Player}: {string.Join(", ", Options)}";
    }

    public sealed class PerkChosen : IGameEvent
    {
        public PlayerId Player { get; }
        public PerkId Perk { get; }
        public PlayerId? FirstPlayer { get; }

        public PerkChosen(PlayerId player, PerkId perk, PlayerId? firstPlayer)
        {
            Player = player;
            Perk = perk;
            FirstPlayer = firstPlayer;
        }

        public override string ToString() => $"PerkChosen {Player}: {Perk}" + (FirstPlayer.HasValue ? $" (first {FirstPlayer})" : "");
    }
}
