using System.Linq;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;

namespace Fortuna.Core.Turns
{
    /// <summary>В конце хода у юнитов владельца стан уменьшается на один ход; снятый стан — событие для View.</summary>
    public sealed class StunExpiryHook : ITurnEndHook
    {
        public void OnTurnEnd(GameContext context, PlayerId player)
        {
            foreach (var unit in context.State.Units.Where(u => u.Owner == player && u.IsStunned).ToList())
            {
                unit.StunnedTurns--;
                if (!unit.IsStunned) context.Emit(new UnitStunEnded(unit.Id));
            }
        }
    }
}
