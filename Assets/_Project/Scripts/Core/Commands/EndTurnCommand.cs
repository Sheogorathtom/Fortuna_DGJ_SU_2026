using Fortuna.Core.Engine;

namespace Fortuna.Core.Commands
{
    /// <summary>Кнопка «Дальше»: завершить ход и передать его противнику.</summary>
    public sealed class EndTurnCommand : ICommand
    {
        public PlayerId Issuer { get; }

        public EndTurnCommand(PlayerId issuer) => Issuer = issuer;

        public ValidationResult Validate(GameContext context) => CommandGuards.IsIssuersTurn(context, Issuer);

        public void Execute(GameContext context) => context.Turns.EndTurn(context);
    }
}
