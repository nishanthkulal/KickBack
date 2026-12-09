using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Cycles 4 pre-shifted conveyor sprites matching SurfaceEffector2D speed and direction.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ConveyorVisual : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private SurfaceEffector2D effector;
        [SerializeField] private float fps = 12f;

        private SpriteRenderer _sr;
        private float _timer;
        private int _index;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (effector == null) effector = GetComponent<SurfaceEffector2D>();
        }

        public void Configure(Sprite[] beltFrames, SurfaceEffector2D eff)
        {
            frames = beltFrames;
            effector = eff;
        }

        private void Update()
        {
            if (_sr == null || frames == null || frames.Length == 0) return;
            float dir = effector != null && effector.speed < 0f ? -1f : 1f;
            _timer += Time.deltaTime * fps;
            if (_timer >= 1f)
            {
                _timer -= 1f;
                _index = (_index + (dir > 0 ? 1 : frames.Length - 1)) % frames.Length;
                _sr.sprite = frames[_index];
            }
        }
    }
}
