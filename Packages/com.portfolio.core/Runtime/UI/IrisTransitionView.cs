using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Portfolio.Core.UI
{
    /// <summary>Circular iris wipe overlay centered on a normalized viewport coordinate (0..1).</summary>
    public class IrisTransitionView : MonoBehaviour
    {
        [SerializeField] private RawImage overlayImage;
        [SerializeField] private Material irisMaterialTemplate;
        [SerializeField] private Color irisColor = new Color32(0x1E, 0x24, 0x30, 0xFF);

        private Material _runtimeMaterial;
        private bool _hasIrisShader;
        private static readonly int CenterProp = Shader.PropertyToID("_Center");
        private static readonly int RadiusProp = Shader.PropertyToID("_Radius");
        private static readonly int AspectProp = Shader.PropertyToID("_Aspect");
        private static readonly int ColorProp = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (overlayImage != null)
            {
                EnsureMaterial();
                SetRadius(1.5f);
                overlayImage.raycastTarget = false;
                overlayImage.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_runtimeMaterial != null)
            {
                Destroy(_runtimeMaterial);
                _runtimeMaterial = null;
            }
        }

        private void EnsureMaterial()
        {
            if (_runtimeMaterial == null)
            {
                if (irisMaterialTemplate != null && irisMaterialTemplate.shader != null &&
                    irisMaterialTemplate.shader.name == "UI/KickbackIrisWipe")
                {
                    _runtimeMaterial = new Material(irisMaterialTemplate);
                    _hasIrisShader = true;
                }
                else
                {
                    Shader shader = Shader.Find("UI/KickbackIrisWipe");
                    if (shader != null)
                    {
                        _runtimeMaterial = new Material(shader);
                        _hasIrisShader = true;
                    }
                    else
                    {
                        _hasIrisShader = false;
                    }
                }
            }

            if (overlayImage != null)
            {
                overlayImage.texture = Texture2D.whiteTexture;
                if (_hasIrisShader && _runtimeMaterial != null)
                {
                    overlayImage.material = _runtimeMaterial;
                    overlayImage.color = Color.white;
                }
                else
                {
                    overlayImage.material = null;
                    overlayImage.color = new Color(irisColor.r, irisColor.g, irisColor.b, 0f);
                }
            }
        }

        public void SetOverlayImage(RawImage img, Material matTemplate = null)
        {
            overlayImage = img;
            if (matTemplate != null)
            {
                irisMaterialTemplate = matTemplate;
                if (_runtimeMaterial != null)
                {
                    Destroy(_runtimeMaterial);
                    _runtimeMaterial = null;
                }
            }
            EnsureMaterial();
            SetRadius(1.5f);
            if (overlayImage != null)
            {
                overlayImage.raycastTarget = false;
                overlayImage.gameObject.SetActive(false);
            }
        }

        public IEnumerator CloseRoutine(Vector2 viewportCenter, float duration = 0.35f)
        {
            EnsureMaterial();
            if (overlayImage != null)
            {
                overlayImage.gameObject.SetActive(true);
                overlayImage.raycastTarget = true;
            }
            SetCenter(viewportCenter);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.001f, duration));
                if (_hasIrisShader)
                {
                    SetRadius(Mathf.Lerp(1.35f, 0f, u * u));
                }
                else if (overlayImage != null)
                {
                    overlayImage.color = new Color(irisColor.r, irisColor.g, irisColor.b, u);
                }
                yield return null;
            }
            if (_hasIrisShader) SetRadius(0f);
            else if (overlayImage != null) overlayImage.color = irisColor;
        }

        public IEnumerator OpenRoutine(Vector2 viewportCenter, float duration = 0.35f)
        {
            EnsureMaterial();
            if (overlayImage != null)
            {
                overlayImage.gameObject.SetActive(true);
            }
            SetCenter(viewportCenter);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.001f, duration));
                float ease = 1f - (1f - u) * (1f - u);
                if (_hasIrisShader)
                {
                    SetRadius(Mathf.Lerp(0f, 1.35f, ease));
                }
                else if (overlayImage != null)
                {
                    overlayImage.color = new Color(irisColor.r, irisColor.g, irisColor.b, 1f - ease);
                }
                yield return null;
            }
            SetRadius(1.5f);
            if (overlayImage != null)
            {
                overlayImage.raycastTarget = false;
                overlayImage.gameObject.SetActive(false);
            }
        }

        private void SetCenter(Vector2 center)
        {
            if (!_hasIrisShader || _runtimeMaterial == null) return;
            _runtimeMaterial.SetVector(CenterProp, new Vector4(center.x, center.y, 0f, 0f));
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            _runtimeMaterial.SetFloat(AspectProp, aspect);
            _runtimeMaterial.SetColor(ColorProp, irisColor);
        }

        private void SetRadius(float r)
        {
            if (_hasIrisShader && _runtimeMaterial != null)
            {
                _runtimeMaterial.SetFloat(RadiusProp, r);
            }
        }
    }
}
