using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Central tuning ScriptableObject matching all GDD physics & feel parameters.</summary>
    [CreateAssetMenu(menuName = "Kickback/Player Tuning", fileName = "PlayerTuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("Gravity & Recoil")]
        public float playerGravityScale = 3.0f;
        public float recoilSpeed = 14.0f;
        [Range(0f, 1f)] public float velocityCarryOver = 0.3f;
        public float maxSpeed = 22.0f;
        public float maxFallSpeed = 20.0f;

        [Header("Ammo & Firing")]
        public int shellCapacity = 2;
        public int assistShellCapacity = 3;
        public float fireCooldown = 0.15f;
        public float reloadGroundedDelay = 0.05f;

        [Header("Ground Movement")]
        public float groundWalkSpeed = 3.5f;
        public float groundAcceleration = 40.0f;
        public float groundStopTime = 0.08f;

        [Header("Collider & Ground Check")]
        public Vector2 colliderSize = new Vector2(0.6f, 0.8f);
        public Vector2 groundCheckSize = new Vector2(0.55f, 0.05f);
        public float groundCheckDistance = 0.06f;

        [Header("Forgiveness")]
        public float fireBuffer = 0.10f;
        public float coyoteReload = 0.06f;
        public float cornerNudge = 0.15f;

        [Header("Blast Cone")]
        public float blastConeAngle = 55.0f;
        public float blastConeRange = 2.5f;
        public float crateImpulse = 12.0f;

        [Header("Death & Respawn")]
        public float respawnDelay = 0.50f;
        public float deathFreezeDuration = 0.12f;

        [Header("Assist")]
        public float assistGameSpeed = 0.80f;
    }
}
