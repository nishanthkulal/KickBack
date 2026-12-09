using System.Collections;
using Kickback.Save;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Converts mouse or right-stick input into a unit aim vector, rotates the cannon, and flips Pip.</summary>
    public class AimController : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private Transform cannonPivot;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer cannonRenderer;
        [SerializeField] private Sprite normalCannonSprite;
        [SerializeField] private Sprite goldCannonSprite;
        [SerializeField] private float stickDeadZone = 0.2f;

        private Camera _mainCam;
        private Vector2 _aimDirection = Vector2.right;
        private float _kickOffset;
        private Coroutine _kickRoutine;

        public Vector2 AimDirection => _aimDirection;
        public Vector2 MuzzleWorldPosition => muzzlePoint != null ? (Vector2)muzzlePoint.position : (Vector2)transform.position;

        private void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            _mainCam = Camera.main;
            RefreshCannonSkin();
        }

        public void Configure(
            PlayerInputReader reader,
            Transform pivot,
            Transform muzzle,
            SpriteRenderer bodySr,
            SpriteRenderer cannonSr,
            Sprite normalCannon,
            Sprite goldCannon)
        {
            inputReader = reader;
            cannonPivot = pivot;
            muzzlePoint = muzzle;
            bodyRenderer = bodySr;
            cannonRenderer = cannonSr;
            normalCannonSprite = normalCannon;
            goldCannonSprite = goldCannon;
            RefreshCannonSkin();
        }

        public void RefreshCannonSkin()
        {
            if (cannonRenderer == null) return;
            bool goldUnlocked = ServiceLocator.TryGet<ProgressService>(out var progress) && progress.TotalStars >= 60;
            Sprite chosen = goldUnlocked && goldCannonSprite != null ? goldCannonSprite : normalCannonSprite;
            if (chosen != null) cannonRenderer.sprite = chosen;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (_mainCam == null) _mainCam = Camera.main;
            if (inputReader == null) return;

            if (inputReader.UsingGamepad)
            {
                Vector2 stick = inputReader.StickAim;
                if (stick.magnitude >= stickDeadZone)
                {
                    _aimDirection = stick.normalized;
                }
            }
            else if (_mainCam != null)
            {
                Vector3 pivotPos = cannonPivot != null ? cannonPivot.position : transform.position;
                Vector3 screen = inputReader.PointerScreenPosition;
                screen.z = Mathf.Abs(_mainCam.transform.position.z - pivotPos.z);
                Vector3 world = _mainCam.ScreenToWorldPoint(screen);
                Vector2 delta = (Vector2)(world - pivotPos);
                if (delta.sqrMagnitude > 0.0004f)
                {
                    _aimDirection = delta.normalized;
                }
            }

            ApplyVisualAim();
        }

        public void TriggerKickback()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_kickRoutine != null) StopCoroutine(_kickRoutine);
            _kickRoutine = StartCoroutine(KickRoutine());
        }

        private IEnumerator KickRoutine()
        {
            _kickOffset = -0.10f;
            float t = 0f;
            const float dur = 0.09f;
            while (t < dur)
            {
                t += Time.deltaTime;
                _kickOffset = Mathf.Lerp(-0.10f, 0f, t / dur);
                yield return null;
            }
            _kickOffset = 0f;
            _kickRoutine = null;
        }

        private void ApplyVisualAim()
        {
            bool facingRight = _aimDirection.x >= 0f;
            if (bodyRenderer != null)
            {
                bodyRenderer.flipX = !facingRight;
            }

            if (cannonPivot != null)
            {
                float angle = Mathf.Atan2(_aimDirection.y, _aimDirection.x) * Mathf.Rad2Deg;
                cannonPivot.rotation = Quaternion.Euler(0f, 0f, angle);

                if (cannonRenderer != null)
                {
                    cannonRenderer.flipY = !facingRight;
                    cannonRenderer.transform.localPosition = new Vector3(0.18f + _kickOffset, 0f, 0f);
                }
            }
        }
    }
}
