using Fortuna.Game.Config;
using Fortuna.Game.Presentation;
using NUnit.Framework;
using UnityEditor;

namespace Fortuna.Game.Tests
{
    /// <summary>Итерация 2, §2.3: карта подлетает, держится заданное время, клик пропускает показ.</summary>
    public class CardShowcaseTests
    {
        private static void Run(CardShowcaseTimer timer, float seconds, float step = 0.05f)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += step) timer.Tick(step, false);
        }

        [Test]
        public void FlyIn_Hold_FlyOut_ThenDone()
        {
            var timer = new CardShowcaseTimer(0.3f, 1.5f);

            Run(timer, 0.35f);
            Assert.AreEqual(ShowcasePhase.Hold, timer.Phase);
            Assert.AreEqual(1f, timer.Presence, 1e-4f);

            Run(timer, 1.35f);
            Assert.AreEqual(ShowcasePhase.Hold, timer.Phase, "Держится всё время удержания.");

            Run(timer, 0.15f);
            Assert.AreEqual(ShowcasePhase.FlyOut, timer.Phase);

            Run(timer, 0.35f);
            Assert.IsTrue(timer.IsDone);
            Assert.AreEqual(0f, timer.Presence);
        }

        [Test]
        public void Skip_DuringHold_StartsFlyOutAtOnce()
        {
            var timer = new CardShowcaseTimer(0.3f, 2f);
            Run(timer, 0.5f);

            timer.Tick(0.016f, skip: true);

            Assert.AreEqual(ShowcasePhase.FlyOut, timer.Phase);
            Run(timer, 0.35f);
            Assert.IsTrue(timer.IsDone, "После пропуска остаётся только короткий уход.");
        }

        [Test]
        public void Skip_DuringFlyIn_LeavesFromCurrentPosition()
        {
            var timer = new CardShowcaseTimer(0.4f, 2f);
            timer.Tick(0.1f, false);
            float presence = timer.Presence;

            timer.Tick(0f, skip: true);

            Assert.AreEqual(ShowcasePhase.FlyOut, timer.Phase);
            Assert.AreEqual(presence, timer.Presence, 1e-4f, "Без рывка.");
            Run(timer, 0.15f);
            Assert.IsTrue(timer.IsDone);
        }

        [Test]
        public void ZeroHold_OnlyFlyInAndOut()
        {
            var timer = new CardShowcaseTimer(0.2f, 0f);
            Run(timer, 0.5f);
            Assert.IsTrue(timer.IsDone);
        }

        [Test]
        public void ProjectConfig_HoldIsOneToTwoSeconds()
        {
            var visual = AssetDatabase.LoadAssetAtPath<VisualConfig>("Assets/_Project/Data/VisualConfig.asset");
            Assert.That(visual.CardShowcaseSeconds, Is.InRange(1f, 2f), "§2.3: карта держится 1–2 секунды.");
        }
    }
}
