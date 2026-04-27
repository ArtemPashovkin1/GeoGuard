using System;
using System.Collections.Generic;

namespace GeoGuard.Core
{
    /// <summary>
    /// Система событий (Event Bus) для связи между компонентами игры.
    /// Позволяет отправлять и получать события без прямых ссылок между классами.
    /// </summary>
    public class EventBus
    {
        // Хранит списки подписчиков для каждого типа события
        private readonly Dictionary<Type, List<Action<object>>> _listeners = new();

        // Подписка на событие типа T
        public void Subscribe<T>(Action<T> listener)
        {
            var type = typeof(T);
            if (!_listeners.ContainsKey(type)) _listeners[type] = new List<Action<object>>();
            _listeners[type].Add(data => listener((T)data));
        }

        // Публикация события
        public void Publish<T>(T data)
        {
            if (_listeners.TryGetValue(typeof(T), out var listeners))
            {
                foreach (var listener in listeners) listener(data);
            }
        }

        // Отписка от события
        public void Unsubscribe<T>(Action<T> listener)
        {
            if (_listeners.TryGetValue(typeof(T), out var listeners))
            {
                listeners.RemoveAll(a => a.Method == ((Action<object>)(data => listener((T)data))).Method);
            }
        }
    }
}