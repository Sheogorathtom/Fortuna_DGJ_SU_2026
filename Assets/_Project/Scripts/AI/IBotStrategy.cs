using Fortuna.Core;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;

namespace Fortuna.AI
{
    /// <summary>
    /// Стратегия бота. Получает настоящий движок только для чтения: пробовать ходы — на CloneForSimulation().
    /// Возвращает ОДНУ следующую команду; конец хода — EndTurnCommand. Так ход бота проигрывается по шагам,
    /// а View показывает каждое действие отдельно. Новая сложность бота = новая реализация этого интерфейса.
    /// </summary>
    public interface IBotStrategy
    {
        ICommand ChooseAction(GameEngine engine, PlayerId side);
    }
}
