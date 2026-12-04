using Fortuna.Core.Engine;

namespace Fortuna.Core.Commands
{
    /// <summary>
    /// Единственный способ изменить игру. Игрок (через UI) и бот создают одни и те же команды.
    /// Движок всегда вызывает Validate перед Execute; Execute может считать, что проверка пройдена.
    /// </summary>
    public interface ICommand
    {
        PlayerId Issuer { get; }

        /// <summary>Только читает состояние. Никаких изменений.</summary>
        ValidationResult Validate(GameContext context);

        /// <summary>Меняет состояние и пишет события в context.Emit.</summary>
        void Execute(GameContext context);
    }
}
