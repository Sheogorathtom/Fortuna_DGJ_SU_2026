using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Единая точка нанесения урона: атака, ответный удар, а позже Удар, Взрыв и пустая колода.
    /// Смерть здесь НЕ обрабатывается — это делает StateChecks после всего действия,
    /// поэтому одновременный урон (атака + ответ, Взрыв по всем) работает естественно.
    /// </summary>
    public static class DamageRules
    {
        public static void Deal(GameContext context, Unit target, int amount, UnitId sourceId)
        {
            if (amount <= 0 || !target.IsAlive) return;

            target.TakeDamage(amount);
            context.Emit(new UnitDamaged(target.Id, sourceId, amount, target.Hp));
        }
    }
}
