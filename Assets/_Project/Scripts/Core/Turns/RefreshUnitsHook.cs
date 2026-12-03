using Fortuna.Core.Engine;

namespace Fortuna.Core.Turns
{
    /// <summary>
    /// В начале хода юниты владельца снова могут ходить и атаковать,
    /// а призванные в прошлом ходу перестают быть «только что призванными».
    /// </summary>
    public sealed class RefreshUnitsHook : ITurnStartHook
    {
        public void OnTurnStart(GameContext context, PlayerId player)
        {
            foreach (var unit in context.State.Units)
                if (unit.Owner == player) unit.RefreshForNewTurn();
        }
    }
}
