using System;
using Portfolio.Core.Audio;
using Portfolio.Core.Events;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Opens linked gates when hit by a reflected teal bolt.</summary>
    public class BoltTarget : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel targetActivatedChannel;
        [SerializeField] private Gate[] linkedGates;
        [SerializeField] private Sprite offSprite;
        [SerializeField] private Sprite onSprite;
        [SerializeField] private SfxCue sfxActivate;

        private SpriteRenderer _sr;
        private bool _activated;

        public event Action Activated;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        public void Configure(Gate[] gates, Sprite offSpr, Sprite onSpr, SfxCue cue = null, VoidEventChannel ev = null)
        {
            linkedGates = gates;
            offSprite = offSpr;
            onSprite = onSpr;
            sfxActivate = cue;
            targetActivatedChannel = ev;
        }

        public void Activate()
        {
            if (_activated) return;
            _activated = true;
            if (_sr != null && onSprite != null) _sr.sprite = onSprite;
            if (sfxActivate != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(sfxActivate);
            }
            if (linkedGates != null)
            {
                foreach (var g in linkedGates)
                {
                    if (g != null) g.Open();
                }
            }
            Activated?.Invoke();
            if (targetActivatedChannel != null) targetActivatedChannel.Raise();
        }

        public void ResetTarget()
        {
            _activated = false;
            if (_sr != null && offSprite != null) _sr.sprite = offSprite;
        }
    }
}
