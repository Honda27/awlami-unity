using System.Collections.Generic;
using UnityEngine;


public abstract class GameEventT<T> : ScriptableObject
{
    private readonly List<System.Action<T>> _listeners = new();

    public void Raise(T value)
    {
        for (int i = _listeners.Count - 1; i >= 0; i--)
            _listeners[i]?.Invoke(value);
    }

    public void AddListener(System.Action<T> listener) => _listeners.Add(listener);
    public void RemoveListener(System.Action<T> listener) => _listeners.Remove(listener);
}

// ── Concrete types (create assets from these) ────────────────────────────────

// الأنواع الملموسة اتنقلت لملفاتها: IntEvent.cs · FloatEvent.cs · StringEvent.cs · BoolEvent.cs
// (كلاس واحد في الملف = fileID ثابت، والأوبجكتات تقدر تتحمل)
