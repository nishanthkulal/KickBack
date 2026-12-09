using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Implemented by objects inside the air cannon blast cone (crates, glass panes, enemy bolts).</summary>
    public interface IBlastable
    {
        void OnBlast(Vector2 direction, float force);
    }

    /// <summary>Marker interface for hazards and kill zones that wreck Pip on contact.</summary>
    public interface IKillsPlayer
    {
    }
}
