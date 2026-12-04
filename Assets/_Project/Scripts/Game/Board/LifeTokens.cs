using System.Collections.Generic;
using Fortuna.Game.Config;
using UnityEngine;

namespace Fortuna.Game.Board
{
    /// <summary>
    /// Инкубаторы игрока (жизни = попытки матча): целый заменяется сломанным при проигранном раунде.
    /// Ничья жизни не отнимает. Видны на аукционе и в бою (стоят на столе, не на доске).
    /// </summary>
    public sealed class LifeTokens
    {
        private readonly List<(GameObject intact, GameObject broken)> _slots = new List<(GameObject, GameObject)>();

        public LifeTokens(Transform table, VisualConfig config, int lives)
        {
            if (config.IncubatorModel == null) return;
            for (int i = 0; i < lives; i++)
            {
                var position = config.IncubatorOrigin + Vector3.right * (i * config.IncubatorSpacing);
                var intact = Object.Instantiate(config.IncubatorModel, table);
                intact.transform.localPosition = position;
                intact.name = $"Incubator {i + 1}";
                GameObject broken = null;
                if (config.IncubatorBrokenModel != null)
                {
                    broken = Object.Instantiate(config.IncubatorBrokenModel, table);
                    broken.transform.localPosition = position;
                    broken.name = $"Incubator {i + 1} broken";
                    broken.SetActive(false);
                }
                _slots.Add((intact, broken));
            }
        }

        /// <summary>Сколько жизней потеряно: последние потерянные слоты становятся сломанными.</summary>
        public void SetLost(int lost)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                bool broken = i >= _slots.Count - lost;
                if (_slots[i].intact != null) _slots[i].intact.SetActive(!broken);
                if (_slots[i].broken != null) _slots[i].broken.SetActive(broken);
            }
        }
    }
}
