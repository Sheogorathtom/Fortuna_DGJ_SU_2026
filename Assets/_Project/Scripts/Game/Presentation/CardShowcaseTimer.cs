namespace Fortuna.Game.Presentation
{
    public enum ShowcasePhase { FlyIn, Hold, FlyOut, Done }

    /// <summary>
    /// Ход показа карты крупным планом (итерация 2, §2.3) без Unity: подлёт → удержание → уход.
    /// Пропуск (клик/клавиша) на подлёте или удержании сразу переводит к уходу. Тестируется отдельно.
    /// </summary>
    public sealed class CardShowcaseTimer
    {
        private readonly float _fly;
        private readonly float _hold;
        private float _time;

        public ShowcasePhase Phase { get; private set; } = ShowcasePhase.FlyIn;
        public bool IsDone => Phase == ShowcasePhase.Done;

        /// <summary>Насколько карта «у камеры»: 0 — в руке, 1 — крупным планом.</summary>
        public float Presence { get; private set; }

        public CardShowcaseTimer(float flySeconds, float holdSeconds)
        {
            _fly = flySeconds > 0f ? flySeconds : 0.0001f;
            _hold = holdSeconds > 0f ? holdSeconds : 0f;
        }

        public void Tick(float deltaTime, bool skip)
        {
            if (IsDone) return;
            if (skip && Phase != ShowcasePhase.FlyOut)
            {
                // Уход начинается с текущего положения карты — без рывка.
                Phase = ShowcasePhase.FlyOut;
                _time = (1f - Presence) * _fly;
            }

            _time += deltaTime;
            switch (Phase)
            {
                case ShowcasePhase.FlyIn:
                    Presence = Clamp01(_time / _fly);
                    if (_time >= _fly) Next(ShowcasePhase.Hold, _time - _fly);
                    if (Phase == ShowcasePhase.Hold && _time >= _hold) Next(ShowcasePhase.FlyOut, _time - _hold);
                    break;
                case ShowcasePhase.Hold:
                    Presence = 1f;
                    if (_time >= _hold) Next(ShowcasePhase.FlyOut, _time - _hold);
                    break;
            }

            if (Phase == ShowcasePhase.FlyOut)
            {
                Presence = Clamp01(1f - _time / _fly);
                if (_time >= _fly) { Phase = ShowcasePhase.Done; Presence = 0f; }
            }
        }

        private void Next(ShowcasePhase phase, float carry)
        {
            Phase = phase;
            _time = carry;
            if (phase == ShowcasePhase.Hold) Presence = 1f;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
