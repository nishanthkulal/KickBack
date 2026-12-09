using System.Collections;
using Kickback.Player;
using Portfolio.Core.Audio;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Launches Pip upward/along pad direction without reloading shells.</summary>
    public class BouncePad : MonoBehaviour
    {
        [SerializeField] private Vector2 launchVelocity = new Vector2(0f, 18f);
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite squashedSprite;
        [SerializeField] private SfxCue sfxBounce;

        private SpriteRenderer _sr;
        private Coroutine _animRoutine;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        public void Configure(Vector2 velocity, Sprite idle, Sprite squashed, SfxCue cue = null)
        {
            launchVelocity = velocity;
            idleSprite = idle;
            squashedSprite = squashed;
            sfxBounce = cue;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var motor = other.GetComponent<RecoilMotor>() ?? other.GetComponentInParent<RecoilMotor>();
            if (motor == null) return;

            Vector2 dir = transform.up * launchVelocity.y + transform.right * launchVelocity.x;
            motor.SetVelocity(dir);

            if (sfxBounce != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(sfxBounce);
            }
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(SquashRoutine());
        }

        private IEnumerator SquashRoutine()
        {
            if (_sr != null && squashedSprite != null) _sr.sprite = squashedSprite;
            yield return new WaitForSeconds(0.14f);
            if (_sr != null && idleSprite != null) _sr.sprite = idleSprite;
            _animRoutine = null;
        }
    }
}
