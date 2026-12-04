using Fortuna.Core.Engine;

namespace Fortuna.Core.Turns
{
    /// <summary>В начале хода снова доступен Replace.</summary>
    public sealed class ResetReplaceHook : ITurnStartHook
    {
        public void OnTurnStart(GameContext context, PlayerId player) =>
            context.State.GetPlayer(player).ReplacesUsedThisTurn = 0;
    }
}
