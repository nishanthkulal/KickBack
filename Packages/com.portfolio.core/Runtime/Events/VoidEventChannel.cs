using System;
using UnityEngine;

namespace Portfolio.Core.Events
{
    /// <summary>ScriptableObject event channel carrying no payload.</summary>
    [CreateAssetMenu(menuName = "Portfolio/Events/Void Event Channel", fileName = "Ev_Void")]
    public class VoidEventChannel : ScriptableObject
    {
        public event Action Raised;

        public void Raise() => Raised?.Invoke();
    }
}
