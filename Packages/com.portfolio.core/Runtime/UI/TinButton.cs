using System.Collections;
using Portfolio.Core.Audio;
using Portfolio.Core.Juice;
using Portfolio.Core.Scenes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Portfolio.Core.UI
{
    /// <summary>Chunky tin-sign button handling hover, press, gamepad outline pulse, disabled lock, and click SFX.</summary>
    [RequireComponent(typeof(Button))]
    public class TinButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private SfxCue clickCue;
        [SerializeField] private Image targetImage;
        [SerializeField] private Outline selectionOutline;
        [SerializeField] private GameObject lockOverlay;

        private Button _button;
        private CanvasGroup _canvasGroup;
        private Color _baseColor = Color.white;
        private Coroutine _scaleRoutine;
        private bool _isSelected;
        private bool _isHovered;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (targetImage != null) _baseColor = targetImage.color;
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _button.onClick.AddListener(HandleClick);
            ApplyInteractableVisual();
        }

        private void OnEnable()
        {
            transform.localScale = Vector3.one;
            ApplyInteractableVisual();
        }

        private void Update()
        {
            if (_isSelected && selectionOutline != null && selectionOutline.enabled)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 7f);
                Color c = theme != null ? theme.kickOrange : new Color32(0xFF, 0x7A, 0x2F, 0xFF);
                c.a = pulse;
                selectionOutline.effectColor = c;
            }
        }

        public void Configure(UiTheme uiTheme, SfxCue uiClickCue, Image bgImage = null, Outline outline = null, GameObject lockObj = null)
        {
            theme = uiTheme;
            clickCue = uiClickCue;
            if (bgImage != null)
            {
                targetImage = bgImage;
                _baseColor = bgImage.color;
            }
            if (outline != null) selectionOutline = outline;
            if (lockObj != null) lockOverlay = lockObj;
            ApplyInteractableVisual();
        }

        public void SetInteractable(bool interactable)
        {
            if (_button == null) _button = GetComponent<Button>();
            _button.interactable = interactable;
            ApplyInteractableVisual();
        }

        private void ApplyInteractableVisual()
        {
            if (_button == null) return;
            bool interactable = _button.interactable;
            if (_canvasGroup != null) _canvasGroup.alpha = interactable ? 1f : 0.5f;
            if (lockOverlay != null) lockOverlay.SetActive(!interactable);
        }

        private void HandleClick()
        {
            if (clickCue != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(clickCue);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_button.interactable) return;
            _isHovered = true;
            float s = theme != null ? theme.hoverScale : 1.05f;
            float d = theme != null ? theme.hoverDuration : 0.08f;
            ScaleTo(Vector3.one * s, d);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            float d = theme != null ? theme.hoverDuration : 0.08f;
            ScaleTo(Vector3.one, d);
            if (targetImage != null) targetImage.color = _baseColor;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_button.interactable) return;
            float s = theme != null ? theme.pressScale : 0.95f;
            ScaleTo(Vector3.one * s, 0.05f);
            if (targetImage != null) targetImage.color = _baseColor * 0.85f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_button.interactable) return;
            float s = _isHovered ? (theme != null ? theme.hoverScale : 1.05f) : 1f;
            ScaleTo(Vector3.one * s, 0.06f);
            if (targetImage != null) targetImage.color = _baseColor;
        }

        public void OnSelect(BaseEventData eventData)
        {
            _isSelected = true;
            if (selectionOutline != null)
            {
                selectionOutline.enabled = true;
                selectionOutline.effectDistance = new Vector2(2f, -2f);
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            if (selectionOutline != null) selectionOutline.enabled = false;
        }

        private void ScaleTo(Vector3 target, float duration)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(Tween.ScaleTo(transform, target, duration, true));
        }
    }
}
