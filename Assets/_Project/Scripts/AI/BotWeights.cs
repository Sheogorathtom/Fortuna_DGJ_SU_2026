namespace Fortuna.AI
{
    /// <summary>
    /// Веса оценки позиции. Данные, а не код: баланс бота меняется здесь (или из инспектора через Game).
    /// Оценка всегда «за меня минус за противника».
    /// </summary>
    [System.Serializable]
    public sealed class BotWeights
    {
        /// <summary>Победа / поражение — перекрывают всё остальное.</summary>
        public double Win = 100000;
        public double Draw = -20000;

        /// <summary>Очко HP генерала.</summary>
        public double GeneralHp = 3.0;

        /// <summary>Ценность юнита (не генерала) на доске: за ATK, за HP и просто за присутствие.</summary>
        public double UnitAttack = 1.5;
        public double UnitHp = 1.0;
        public double UnitPresence = 2.0;

        /// <summary>Штраф за каждую клетку между моим юнитом и вражеским генералом — тянет миньонов вперёд.</summary>
        public double DistanceToEnemyGeneral = 0.3;

        /// <summary>
        /// То же для своего генерала, но слабее: без колоды и добора бой иначе может застыть,
        /// когда карты кончились и ни одной стороне не выгодно подходить первой.
        /// </summary>
        public double GeneralDistanceToEnemyGeneral = 0.1;

        /// <summary>Штраф за каждый пропускаемый из-за стана ход, на единицу ATK оглушённого.</summary>
        public double StunnedAttackPerTurn = 0.75;

        /// <summary>За каждую единицу ATK, которая может дотянуться до вражеского генерала на следующем ходу.</summary>
        public double ThreatOnGeneral = 0.5;

        /// <summary>Сколько ценности юнита считается потерянным на исчезающей клетке (в раунд сужения — целиком, за раунд до — половина).</summary>
        public double DoomedCell = 1.0;

        /// <summary>Штраф за сдвиг при сужении (режим Shift): юнит выживает, но теряет позицию.</summary>
        public double ShrinkShift = 0.5;

        /// <summary>Доля веса Бури, если удар придётся не после моего хода (соперник ещё успеет ответить).</summary>
        public double StormUncertainty = 0.5;
    }
}
