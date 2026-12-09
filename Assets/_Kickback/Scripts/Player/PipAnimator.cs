using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Swaps Pip's body sprite frames (idle 2fps, walk 10fps, rise, fall, land, celebrate).</summary>
    public class PipAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private RecoilMotor motor;
        [SerializeField] private GroundSensor groundSensor;
        [SerializeField] private PlayerInputReader inputReader;

        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite riseSprite;
        [SerializeField] private Sprite fallSprite;
        [SerializeField] private Sprite landSprite;
        [SerializeField] private Sprite celebrateSprite;

        private float _animTimer;
        private float _landHoldTimer;
        private bool _celebrating;

        public void Configure(
            SpriteRenderer sr,
            RecoilMotor m,
            GroundSensor g,
            PlayerInputReader reader,
            Sprite[] idle,
            Sprite[] walk,
            Sprite rise,
            Sprite fall,
            Sprite land,
            Sprite celebrate)
        {
            bodyRenderer = sr;
            motor = m;
            groundSensor = g;
            inputReader = reader;
            idleFrames = idle;
            walkFrames = walk;
            riseSprite = rise;
            fallSprite = fall;
            landSprite = land;
            celebrateSprite = celebrate;
        }

        private void OnEnable()
        {
            if (groundSensor != null) groundSensor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (groundSensor != null) groundSensor.Landed -= OnLanded;
        }

        public void SetCelebrating(bool celebrating)
        {
            _celebrating = celebrating;
        }

        private void OnLanded(float impactSpeed)
        {
            if (impactSpeed > 6f)
            {
                _landHoldTimer = 0.12f;
            }
        }

        private void Update()
        {
            if (bodyRenderer == null) return;
            if (_celebrating && celebrateSprite != null)
            {
                bodyRenderer.sprite = celebrateSprite;
                return;
            }

            if (_landHoldTimer > 0f)
            {
                _landHoldTimer -= Time.deltaTime;
                if (landSprite != null)
                {
                    bodyRenderer.sprite = landSprite;
                    return;
                }
            }

            bool grounded = groundSensor != null && groundSensor.IsGrounded;
            Vector2 vel = motor != null ? motor.Velocity : Vector2.zero;

            if (!grounded)
            {
                if (vel.y >= 0.25f && riseSprite != null)
                {
                    bodyRenderer.sprite = riseSprite;
                }
                else if (fallSprite != null)
                {
                    bodyRenderer.sprite = fallSprite;
                }
                return;
            }

            float walk = inputReader != null ? Mathf.Abs(inputReader.WalkAxis) : 0f;
            _animTimer += Time.deltaTime;

            if (walk > 0.1f && walkFrames != null && walkFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(_animTimer * 10f) % walkFrames.Length;
                bodyRenderer.sprite = walkFrames[idx];
            }
            else if (idleFrames != null && idleFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(_animTimer * 2f) % idleFrames.Length;
                bodyRenderer.sprite = idleFrames[idx];
            }
        }
    }
}
