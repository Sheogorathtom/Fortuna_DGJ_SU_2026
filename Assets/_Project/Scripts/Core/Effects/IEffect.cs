using Fortuna.Core.Engine;

namespace Fortuna.Core.Effects
{
    /// <summary>
    /// Что делает карта. Новый эффект — один класс с этим интерфейсом.
    /// Эффект только меняет HP/состояние через общие правила (DamageRules, HealRules);
    /// смерти и победу потом обрабатывает StateChecks.
    /// </summary>
    public interface IEffect
    {
        void Apply(EffectContext context);
    }

    /// <summary>Кто, откуда и на кого применяет эффект.</summary>
    public sealed class EffectContext
    {
        public GameContext Game { get; }
        public PlayerId Caster { get; }

        /// <summary>Юнит-источник (призванный хилер) или UnitId.None для способностей.</summary>
        public UnitId SourceId { get; }

        /// <summary>Выбранная цель; null, если цели нет или её пропустили.</summary>
        public Unit Target { get; }

        public EffectContext(GameContext game, PlayerId caster, UnitId sourceId, Unit target)
        {
            Game = game;
            Caster = caster;
            SourceId = sourceId;
            Target = target;
        }
    }
}
