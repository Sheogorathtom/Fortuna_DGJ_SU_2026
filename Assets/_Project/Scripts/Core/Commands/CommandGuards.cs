using Fortuna.Core.Engine;

namespace Fortuna.Core.Commands
{
    /// <summary>Общие проверки, которые повторяются почти во всех командах.</summary>
    internal static class CommandGuards
    {
        public static ValidationResult IsIssuersTurn(GameContext context, PlayerId issuer)
        {
            var state = context.State;
            if (state.IsOver) return ValidationResult.Fail(RuleViolation.GameOver);
            if (state.TurnNumber == 0) return ValidationResult.Fail(RuleViolation.GameNotStarted);
            if (state.CurrentPlayer != issuer)
                return ValidationResult.Fail(RuleViolation.NotYourTurn, $"It is {state.CurrentPlayer}'s turn.");
            return ValidationResult.Ok;
        }

        public static ValidationResult OwnsUnit(GameContext context, PlayerId issuer, UnitId unitId, out Unit unit)
        {
            if (!context.State.TryGetUnit(unitId, out unit))
                return ValidationResult.Fail(RuleViolation.UnitNotFound, $"{unitId} does not exist.");
            if (unit.Owner != issuer)
                return ValidationResult.Fail(RuleViolation.NotYourUnit, $"{unitId} belongs to {unit.Owner}.");
            return ValidationResult.Ok;
        }
    }
}
