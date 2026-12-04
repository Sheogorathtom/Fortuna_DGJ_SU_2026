using NUnit.Framework;
using UnityEditor;

namespace Fortuna.Game.Tests
{
    /// <summary>Основная сцена — матч (аукцион → бой на одной сцене); она запускается первой в сборке.</summary>
    public class MatchSceneTests
    {
        private const string MatchScene = "Assets/_Project/Scenes/Match.unity";

        [Test]
        public void MatchScene_IsFirstEnabledSceneInBuild()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.IsNotEmpty(scenes);
            Assert.AreEqual(MatchScene, scenes[0].path);
            Assert.IsTrue(scenes[0].enabled);
        }
    }
}
