using System;
using System.Collections.Generic;

namespace Fortuna.Core.Engine
{
    /// <summary>
    /// Входные данные одного боя: кто ходит первым (задаёт раунд матча) и руки сторон (id карт из аукциона).
    /// Бой не знает об аукционе — только о том, с чем стороны в него вошли.
    /// </summary>
    public sealed class BattleSetup
    {
        public PlayerId FirstPlayer { get; }
        public IReadOnlyList<string> LeftHand { get; }
        public IReadOnlyList<string> RightHand { get; }

        public BattleSetup(PlayerId firstPlayer, IReadOnlyList<string> leftHand, IReadOnlyList<string> rightHand)
        {
            FirstPlayer = firstPlayer;
            LeftHand = leftHand ?? throw new ArgumentNullException(nameof(leftHand));
            RightHand = rightHand ?? throw new ArgumentNullException(nameof(rightHand));
        }

        public IReadOnlyList<string> HandOf(PlayerId player) => player == PlayerId.Left ? LeftHand : RightHand;
    }
}
