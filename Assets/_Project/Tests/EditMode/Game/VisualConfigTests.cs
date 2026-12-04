using System.Linq;
using Fortuna.Core;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Game.Config;
using Fortuna.Game.Data;
using NUnit.Framework;
using UnityEditor;

namespace Fortuna.Game.Tests
{
    /// <summary>У каждого юнита матча (включая генерала и призываемых миньонов) есть модели обеих сторон.</summary>
    public class VisualConfigTests
    {
        [Test]
        public void EveryUnit_HasModelsForBothSides()
        {
            var visual = AssetDatabase.LoadAssetAtPath<VisualConfig>("Assets/_Project/Data/VisualConfig.asset");
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>("Assets/_Project/Data/MatchConfig.asset");
            var rules = config.ToMatchRules();

            var ids = rules.Battle.Cards.All.Where(c => c.Kind == CardKind.Unit).Select(c => c.Id)
                .Concat(rules.Battle.Cards.All.SelectMany(c => c.Effects).OfType<SummonEffect>().Select(s => s.Stats.DefinitionId))
                .Append(rules.Battle.GeneralStats.DefinitionId)
                .Distinct();

            foreach (var id in ids)
            {
                var unit = visual.FindUnit(id);
                Assert.IsNotNull(unit, $"Нет записи VisualConfig для «{id}».");
                Assert.IsNotNull(unit.LeftModel, $"{id}: нет модели игрока.");
                Assert.IsNotNull(unit.RightModel, $"{id}: нет модели бота.");
                Assert.AreNotEqual(visual.GetModel(id, PlayerId.Left), visual.GetModel(id, PlayerId.Right), $"{id}: стороны должны различаться моделями.");
            }
        }
    }
}
