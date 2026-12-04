using System;
using System.Collections;
using System.Collections.Generic;
using Fortuna.Core.Events;
using UnityEngine;

namespace Fortuna.Game.Presentation
{
    /// <summary>
    /// Очередь событий ядра. Проигрывает их строго по одному: каждое событие ждёт,
    /// пока закончатся анимации предыдущего. Так ход бота виден по шагам, а не мгновенно.
    /// На один тип события можно подписать несколько обработчиков (юниты, HUD, звук…).
    /// </summary>
    public sealed class EventPlayer : MonoBehaviour
    {
        private readonly Queue<IGameEvent> _queue = new Queue<IGameEvent>();
        private readonly Dictionary<Type, List<Func<IGameEvent, IEnumerator>>> _handlers =
            new Dictionary<Type, List<Func<IGameEvent, IEnumerator>>>();
        private bool _running;

        /// <summary>Идут анимации или есть непроигранные события — ввод в это время блокируется.</summary>
        public bool IsBusy => _running || _queue.Count > 0;

        /// <summary>Очередь опустела.</summary>
        public event Action Idle;

        /// <summary>Закончилась обработка очередного события (или группы одновременных).</summary>
        public event Action ItemCompleted;

        /// <summary>Подписать обработчик-корутину на тип события.</summary>
        /// <param name="first">Поставить перед уже подписанными (обработчики одного события идут по очереди).</param>
        public void On<T>(Func<T, IEnumerator> handler, bool first = false) where T : IGameEvent
        {
            if (!_handlers.TryGetValue(typeof(T), out var list))
                _handlers[typeof(T)] = list = new List<Func<IGameEvent, IEnumerator>>();
            Func<IGameEvent, IEnumerator> wrapped = e => handler((T)e);
            if (first) list.Insert(0, wrapped);
            else list.Add(wrapped);
        }

        /// <summary>Подписать мгновенный обработчик (без ожидания).</summary>
        public void On<T>(Action<T> handler, bool first = false) where T : IGameEvent =>
            On<T>(e => { handler(e); return null; }, first);

        public void Enqueue(IEnumerable<IGameEvent> events)
        {
            foreach (var gameEvent in events) _queue.Enqueue(gameEvent);
            if (!_running && _queue.Count > 0) StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            _running = true;
            while (_queue.Count > 0)
            {
                var gameEvent = _queue.Dequeue();

                // Урон и смерти подряд (область, размен ударами) проигрываются одновременно — только показ.
                if (IsSimultaneous(gameEvent))
                {
                    var group = new List<IGameEvent> { gameEvent };
                    while (_queue.Count > 0 && _queue.Peek().GetType() == gameEvent.GetType()) group.Add(_queue.Dequeue());
                    if (group.Count > 1)
                    {
                        var routines = new List<Coroutine>();
                        foreach (var item in group) routines.Add(StartCoroutine(RunHandlers(item)));
                        foreach (var routine in routines) yield return routine;
                        ItemCompleted?.Invoke();
                        continue;
                    }
                }

                yield return StartCoroutine(RunHandlers(gameEvent));
                ItemCompleted?.Invoke();
            }
            _running = false;
            Idle?.Invoke();
        }

        private static bool IsSimultaneous(IGameEvent e) => e is UnitDamaged || e is UnitDied;

        private IEnumerator RunHandlers(IGameEvent gameEvent)
        {
            if (!_handlers.TryGetValue(gameEvent.GetType(), out var list)) yield break;
            foreach (var handler in list)
            {
                var routine = handler(gameEvent);
                if (routine != null) yield return StartCoroutine(routine);
            }
        }
    }
}
