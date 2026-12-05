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
                // Колонка вдоль Z — слева от доски, между её краем и краем стола.
                var position = config.IncubatorOrigin + Vector3.forward * (i * config.IncubatorSpacing);
                var intact = Object.Instantiate(config.IncubatorModel, table);
                intact.transform.localPosition = position;
                intact.name = $"Incubator {i + 1}";
                ApplyTexture(intact, config.IncubatorTexture);
                GameObject broken = null;
                if (config.IncubatorBrokenModel != null)
                {
                    broken = Object.Instantiate(config.IncubatorBrokenModel, table);
                    broken.transform.localPosition = position;
                    broken.name = $"Incubator {i + 1} broken";
                    ApplyTexture(broken, config.IncubatorTexture);
                    broken.SetActive(false);
                }
                _slots.Add((intact, broken));
            }
        }

        /// <summary>Натягивает текстуру на корпус; стекло (Glass) не трогаем.</summary>
        private static void ApplyTexture(GameObject model, Texture2D texture)
        {
            if (texture == null) return;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null || materials[m].name.Contains("Glass")) continue;
                    materials[m] = Util.MaterialFactory.LitTextured(texture);
                }
                renderer.sharedMaterials = materials;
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
