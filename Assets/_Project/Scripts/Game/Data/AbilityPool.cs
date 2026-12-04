using System.Collections.Generic;
using UnityEngine;

namespace Fortuna.Game.Data
{
    /// <summary>
    /// Пул способностей аукциона (GDD §2): из него в каждый аукцион случайно попадает
    /// MatchConfig.AbilitiesPerAuction разных способностей. Состав пула меняется здесь, без кода.
    /// </summary>
    [CreateAssetMenu(fileName = "AbilityPool", menuName = "Fortuna/Ability Pool")]
    public sealed class AbilityPool : ScriptableObject
    {
        public List<CardDefinition> Abilities = new List<CardDefinition>();
    }
}
