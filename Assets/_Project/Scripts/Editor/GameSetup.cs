using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Shapes;
using Fortuna.Game;
using Fortuna.Game.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CardKind = Fortuna.Core.Cards.CardKind;

namespace Fortuna.EditorTools
{
    /// <summary>
    /// Tools → Game → Setup (FIXES_v2 §8): создаёт только недостающее — карты, пул способностей, MatchConfig,
    /// VisualConfig и пустые ссылки в сцене Match. Существующие ассеты и числа не трогает.
    /// Сброс чисел к значениям по умолчанию — отдельная команда (Reset…), с подтверждением.
    /// </summary>
    public static class GameSetup
    {
        public const string DataFolder = "Assets/_Project/Data";
        public const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        public sealed class Report
        {
            public readonly List<string> Created = new List<string>();
            public readonly List<string> Linked = new List<string>();
            public bool Changed => Created.Count > 0 || Linked.Count > 0;
            public override string ToString() => Changed
                ? $"Создано: {(Created.Count == 0 ? "—" : string.Join(", ", Created))}. Ссылки: {(Linked.Count == 0 ? "—" : string.Join(", ", Linked))}."
                : "Всё уже на месте, ничего не изменено.";
        }

        [MenuItem("Tools/Game/Setup")]
        public static void SetupMenu()
        {
            var report = Run(DataFolder, MatchScenePath);
            Debug.Log("Game Setup: " + report);
            EditorUtility.DisplayDialog("Game Setup", report.ToString(), "OK");
        }

        [MenuItem("Tools/Game/Reset Numbers To Defaults…")]
        public static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("Сброс чисел",
                    "MatchConfig и все карты в Data/ вернутся к числам по умолчанию. Ваши правки чисел пропадут. Продолжить?",
                    "Сбросить", "Отмена")) return;
            ResetToDefaults(DataFolder);
            Debug.Log("Game Setup: числа сброшены к значениям по умолчанию.");
        }

        /// <summary>Создать недостающее. scenePath == null — сцену не трогать.</summary>
        public static Report Run(string dataFolder, string scenePath)
        {
            var report = new Report();
            EnsureFolder(dataFolder);
            EnsureFolder(dataFolder + "/Cards");

            var cards = EnsureCards(dataFolder, report);
            var pool = EnsurePool(dataFolder, cards, report);
            var config = EnsureMatchConfig(dataFolder, cards, pool, report);
            var visual = EnsureVisualConfig(dataFolder, report);
            AssetDatabase.SaveAssets();

            if (scenePath != null && File.Exists(scenePath)) LinkScene(scenePath, config, visual, report);
            return report;
        }

        /// <summary>Вернуть числа MatchConfig и карт к значениям по умолчанию (ссылки на карты и пул сохраняются).</summary>
        public static void ResetToDefaults(string dataFolder)
        {
            var catalog = DefaultCards.CreateCatalog();
            foreach (var data in catalog.All)
            {
                var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>(CardPath(dataFolder, data.Id));
                if (asset == null) continue;
                Fill(asset, data);
                EditorUtility.SetDirty(asset);
            }

            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(dataFolder + "/MatchConfig.asset");
            if (config != null)
            {
                var units = new List<CardDefinition>(config.Units); // копия: CopySerialized перезаписывает и список
                var pool = config.AbilityPool;
                var assetName = config.name;
                var fresh = ScriptableObject.CreateInstance<MatchConfig>();
                EditorUtility.CopySerialized(fresh, config);
                UnityEngine.Object.DestroyImmediate(fresh);
                config.name = assetName;
                config.Units = units;
                config.AbilityPool = pool;
                EditorUtility.SetDirty(config);
            }
            AssetDatabase.SaveAssets();
        }

        // ---------- Создание ----------

        private static Dictionary<string, CardDefinition> EnsureCards(string dataFolder, Report report)
        {
            var result = new Dictionary<string, CardDefinition>();
            foreach (var data in DefaultCards.CreateCatalog().All)
            {
                var path = CardPath(dataFolder, data.Id);
                var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>(path)
                            ?? FindById(dataFolder + "/Cards", data.Id);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<CardDefinition>();
                    Fill(asset, data);
                    AssetDatabase.CreateAsset(asset, path);
                    report.Created.Add(Path.GetFileName(path));
                }
                result[data.Id] = asset;
            }
            return result;
        }

        private static AbilityPool EnsurePool(string dataFolder, Dictionary<string, CardDefinition> cards, Report report)
        {
            var path = dataFolder + "/AbilityPool.asset";
            var pool = AssetDatabase.LoadAssetAtPath<AbilityPool>(path);
            if (pool == null)
            {
                pool = ScriptableObject.CreateInstance<AbilityPool>();
                AssetDatabase.CreateAsset(pool, path);
                report.Created.Add("AbilityPool.asset");
            }

            // Недостающие способности добавляются; удалённые вами из пула не возвращаются, если пул уже был.
            if (report.Created.Contains("AbilityPool.asset"))
            {
                foreach (var id in CardIds.Abilities) pool.Abilities.Add(cards[id]);
                EditorUtility.SetDirty(pool);
            }
            return pool;
        }

        private static MatchConfig EnsureMatchConfig(string dataFolder, Dictionary<string, CardDefinition> cards, AbilityPool pool, Report report)
        {
            var path = dataFolder + "/MatchConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<MatchConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<MatchConfig>();
                config.Profile = MechanicsProfile.Classic2; // после Setup активен Classic2 (основной профиль)
                AssetDatabase.CreateAsset(config, path);
                report.Created.Add("MatchConfig.asset");
            }

            bool changed = false;
            if (config.Units == null) { config.Units = new List<CardDefinition>(); changed = true; }
            if (config.Units.Count == 0 && report.Created.Contains("MatchConfig.asset"))
            {
                foreach (var id in CardIds.Units) config.Units.Add(cards[id]);
                changed = true;
            }
            if (config.AbilityPool == null) { config.AbilityPool = pool; changed = true; report.Linked.Add("MatchConfig → AbilityPool"); }
            if (changed) EditorUtility.SetDirty(config);
            return config;
        }

        private static Game.Config.VisualConfig EnsureVisualConfig(string dataFolder, Report report)
        {
            var path = dataFolder + "/VisualConfig.asset";
            var visual = AssetDatabase.LoadAssetAtPath<Game.Config.VisualConfig>(path);
            if (visual != null) return visual;
            visual = ScriptableObject.CreateInstance<Game.Config.VisualConfig>();
            AssetDatabase.CreateAsset(visual, path);
            report.Created.Add("VisualConfig.asset");
            return visual;
        }

        private static void LinkScene(string scenePath, MatchConfig config, Game.Config.VisualConfig visual, Report report)
        {
            var open = SceneManager.GetActiveScene().path == scenePath;
            var scene = open ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            bool dirty = false;
            foreach (var controller in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MatchController>(true)))
            {
                var so = new SerializedObject(controller);
                dirty |= LinkIfNull(so, "_config", config, report);
                dirty |= LinkIfNull(so, "_visualConfig", visual, report);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (dirty) EditorSceneManager.SaveScene(scene);
            if (!open) EditorSceneManager.CloseScene(scene, true);
        }

        private static bool LinkIfNull(SerializedObject so, string field, UnityEngine.Object value, Report report)
        {
            var property = so.FindProperty(field);
            if (property == null || property.objectReferenceValue != null) return false;
            property.objectReferenceValue = value;
            report.Linked.Add($"MatchController.{field}");
            return true;
        }

        // ---------- Карта ядра → ассет ----------

        public static void Fill(CardDefinition asset, CardData data)
        {
            asset.Id = data.Id;
            asset.DisplayName = data.DisplayName;
            asset.ManaCost = data.ManaCost;
            asset.Kind = data.Kind;
            if (data.Kind == CardKind.Unit)
            {
                asset.MaxHp = data.UnitStats.MaxHp;
                asset.Attack = data.UnitStats.Attack;
                asset.MoveRange = data.UnitStats.MoveRange;
            }
            asset.Target = data.Target.Kind;
            asset.Shape = ShapeOf(data.Area);
            asset.Effects = data.Effects.Select(EntryOf).ToList();
        }

        private static ShapeKind ShapeOf(IAreaShape area)
        {
            switch (area)
            {
                case null: return ShapeKind.None;
                case PointShape _: return ShapeKind.Point;
                case RowShape _: return ShapeKind.Row;
                case ColumnShape _: return ShapeKind.Column;
                case DiagonalShape _: return ShapeKind.Diagonal;
                case SquareShape _: return ShapeKind.Square3x3;
                case WholeBoardShape _: return ShapeKind.WholeBoard;
                case CrossShape _: return ShapeKind.Cross;
                default: throw new NotSupportedException($"Нет ShapeKind для {area.GetType().Name}.");
            }
        }

        private static EffectEntry EntryOf(IEffect effect)
        {
            switch (effect)
            {
                case DamageEffect d: return new EffectEntry { Kind = EffectKind.Damage, Amount = d.Amount };
                case HealEffect h: return new EffectEntry { Kind = EffectKind.Heal, Amount = h.Amount };
                case StunEffect s: return new EffectEntry { Kind = EffectKind.Stun, Amount = s.Turns };
                case AttackBuffEffect b: return new EffectEntry { Kind = EffectKind.AttackBuff, Amount = b.Amount };
                case SummonEffect m:
                    return new EffectEntry
                    {
                        Kind = EffectKind.Summon, SummonId = m.Stats.DefinitionId, SummonHp = m.Stats.MaxHp,
                        SummonAttack = m.Stats.Attack, SummonMoveRange = m.Stats.MoveRange,
                        SummonActsImmediately = m.ActsImmediately, SummonCount = m.Count,
                    };
                default: throw new NotSupportedException($"Нет EffectKind для {effect.GetType().Name}.");
            }
        }

        // ---------- Утилиты ----------

        private static string CardPath(string dataFolder, string id) => $"{dataFolder}/Cards/{PascalCase(id)}.asset";

        private static string PascalCase(string id) =>
            string.Concat(id.Split('-').Select(p => p.Length == 0 ? p : char.ToUpperInvariant(p[0]) + p.Substring(1)));

        private static CardDefinition FindById(string folder, string id) =>
            AssetDatabase.FindAssets("t:CardDefinition", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(c => c != null && c.Id == id);

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
