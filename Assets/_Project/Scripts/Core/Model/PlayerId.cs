namespace Fortuna.Core
{
    /// <summary>
    /// Сторона доски. Ядро не знает, кто человек, а кто бот: это решает слой Game.
    /// По умолчанию игрок — Left, бот — Right.
    /// </summary>
    public enum PlayerId
    {
        Left = 0,
        Right = 1,
    }

    public static class PlayerIdExtensions
    {
        public static PlayerId Opponent(this PlayerId id) => id == PlayerId.Left ? PlayerId.Right : PlayerId.Left;
    }
}
