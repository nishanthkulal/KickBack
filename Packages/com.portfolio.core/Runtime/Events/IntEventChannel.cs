using System;
using UnityEngine;

namespace Portfolio.Core.Events
{
    /// <summary>ScriptableObject event channel carrying an integer payload.</summary>
    [CreateAssetMenu(menuName = "Portfolio/Events/Int Event Channel", fileName = "Ev_Int")]
    public class IntEventChannel : ScriptableObject
    {
        public event Action<int> Raised;

        public void Raise(int value) => Raised?.Invoke(value);
    }
}
