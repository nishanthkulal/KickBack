using System;
using UnityEngine;

namespace Portfolio.Core.Events
{
    /// <summary>ScriptableObject event channel carrying a float payload.</summary>
    [CreateAssetMenu(menuName = "Portfolio/Events/Float Event Channel", fileName = "Ev_Float")]
    public class FloatEventChannel : ScriptableObject
    {
        public event Action<float> Raised;

        public void Raise(float value) => Raised?.Invoke(value);
    }
}
