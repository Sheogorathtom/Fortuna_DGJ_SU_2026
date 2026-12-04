using System.Collections.Generic;

namespace Fortuna.Core.Shapes
{
    /// <summary>
    /// Форма области: по клетке-якорю и варианту возвращает клетки, к которым применяются эффекты карты.
    /// Форма ничего не знает об эффектах, эффект — о форме. Новая форма = один класс с этим интерфейсом.
    /// </summary>
    public interface IAreaShape
    {
        /// <summary>Сколько вариантов у формы (диагональ — 2, остальные — 1). Вариант выбирает игрок.</summary>
        int VariantCount { get; }

        /// <summary>Нужна ли клетка-якорь (у «всего поля» не нужна).</summary>
        bool UsesAnchor { get; }

        /// <summary>Клетки области внутри доски, без повторов. Порядок детерминирован.</summary>
        List<GridPos> GetCells(Board board, GridPos anchor, int variant);
    }
}
