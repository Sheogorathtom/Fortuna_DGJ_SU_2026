using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Interaction
{
    /// <summary>Исход действия для одного юнита: урон, лечение, итоговое HP, гибель.</summary>
    public sealed class UnitOutcome
    {
        public UnitId UnitId { get; }
        public PlayerId Owner { get; }
        /// <summary>Где юнит стоит (для атакующего — клетка подхода, если он идёт).</summary>
        public GridPos Position { get; internal set; }
        public int Damage { get; internal set; }
        public int Heal { get; internal set; }
        public int HpAfter { get; internal set; }
        public bool Dies { get; internal set; }
        /// <summary>Это атакующий: его урон — ответный удар.</summary>
        public bool IsCounter { get; internal set; }

        internal UnitOutcome(UnitId id, PlayerId owner, GridPos position)
        {
            UnitId = id;
            Owner = owner;
            Position = position;
        }
    }

    /// <summary>Что случится, если выполнить команды (FIXES_v2 §7.1). Числа считает настоящая логика на копии состояния.</summary>
    public sealed class ActionPreview
    {
        public static readonly ActionPreview None = new ActionPreview(null, new UnitOutcome[0]);

        /// <summary>Клетка, куда юнит подойдёт перед ударом (null — бьёт с места или это не атака).</summary>
        public GridPos? Approach { get; }
        public IReadOnlyList<UnitOutcome> Outcomes { get; }
        public bool IsNone => Outcomes.Count == 0 && !Approach.HasValue;

        internal ActionPreview(GridPos? approach, IReadOnlyList<UnitOutcome> outcomes)
        {
            Approach = approach;
            Outcomes = outcomes;
        }
    }

    public static class PreviewRules
    {
        /// <summary>
        /// Выполняет команды на копии движка и собирает исход. Если какая-то команда отклонена — пустой предпросмотр.
        /// Оригинал не меняется. attacker — юнит, чьи урон считается ответным (UnitId.None — нет такого).
        /// </summary>
        public static ActionPreview Simulate(GameEngine engine, IReadOnlyList<ICommand> commands, UnitId attacker = default)
        {
            if (commands == null || commands.Count == 0) return ActionPreview.None;

            var sim = engine.CloneForSimulation();
            var outcomes = new Dictionary<UnitId, UnitOutcome>();
            GridPos? approach = null;

            foreach (var command in commands)
            {
                var before = sim.State.Units.ToDictionary(u => u.Id, u => (u.Position, u.Owner));
                var result = sim.Execute(command);
                if (!result.IsAccepted) return ActionPreview.None;

                foreach (var e in result.Events)
                {
                    switch (e)
                    {
                        case UnitMoved moved when moved.UnitId == attacker:
                            approach = moved.To;
                            break;
                        case UnitDamaged damaged:
                            Get(outcomes, before, damaged.UnitId).Damage += damaged.Amount;
                            Get(outcomes, before, damaged.UnitId).HpAfter = damaged.HpAfter;
                            break;
                        case UnitHealed healed when healed.Amount > 0:
                            Get(outcomes, before, healed.UnitId).Heal += healed.Amount;
                            Get(outcomes, before, healed.UnitId).HpAfter = healed.HpAfter;
                            break;
                        case UnitDied died:
                            Get(outcomes, before, died.UnitId).Dies = true;
                            break;
                    }
                }
            }

            if (!attacker.IsNone && outcomes.TryGetValue(attacker, out var self))
            {
                self.IsCounter = true;
                if (approach.HasValue) self.Position = approach.Value;
            }
            return new ActionPreview(approach, outcomes.Values.OrderBy(o => o.UnitId).ToList());
        }

        private static UnitOutcome Get(Dictionary<UnitId, UnitOutcome> map, Dictionary<UnitId, (GridPos Pos, PlayerId Owner)> before, UnitId id)
        {
            if (map.TryGetValue(id, out var outcome)) return outcome;
            var info = before.TryGetValue(id, out var known) ? known : default;
            outcome = new UnitOutcome(id, info.Owner, info.Pos);
            map[id] = outcome;
            return outcome;
        }
    }
}
