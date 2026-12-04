using System;
using System.Collections.Generic;
using Fortuna.Core.Commands;
using Fortuna.Core.Events;

namespace Fortuna.Core.Engine
{
    /// <summary>Итог выполнения команды: либо отказ с причиной, либо список событий для View.</summary>
    public sealed class CommandResult
    {
        public ValidationResult Validation { get; }
        public IReadOnlyList<IGameEvent> Events { get; }
        public bool IsAccepted => Validation.IsValid;

        private CommandResult(ValidationResult validation, IReadOnlyList<IGameEvent> events)
        {
            Validation = validation;
            Events = events;
        }

        internal static CommandResult Accepted(IReadOnlyList<IGameEvent> events) =>
            new CommandResult(ValidationResult.Ok, events);

        internal static CommandResult Rejected(ValidationResult validation) =>
            new CommandResult(validation, Array.Empty<IGameEvent>());

        public override string ToString() => IsAccepted ? $"Accepted ({Events.Count} events)" : $"Rejected: {Validation}";
    }
}
