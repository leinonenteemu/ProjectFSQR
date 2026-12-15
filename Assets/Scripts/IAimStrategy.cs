using System;
using UnityEngine;

public interface IAimStrategy
{
    event Action<IAimStrategy> BecameActive;
    event Action<IAimStrategy> BecameUnavailable;
    int Priority { get; }
    bool IsAvailable { get; }
    void Enable();
    void Disable();
    bool TryGetAimDirection(Vector2 origin, out Vector2 direction);
}
