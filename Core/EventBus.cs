using System;
using System.Collections.Generic;

namespace GeoGuard.Core
{
    /// <summary>
    /// Система событий (Event Bus).
    /// Используется для связи между объектами без жестких ссылок.
    /// Например, когда враг умирает, он отправляет событие, а Экономика его ловит и начисляет золото.
    /// </summary>
    public class EventBus
    {
        private readonly Dictionary<Type, List<Action<object>>> _listeners = new();

        // Подписка на событие определенного типа
        public void Subscribe<T>(Action<T> listener)
        {
            var type = typeof(T);
            if (!_listeners.ContainsKey(type)) _listeners[type] = new List<Action<object>>();
            _listeners[type].Add(data => listener((T)data));
        }

        // Публикация (отправка) события всем подписчикам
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