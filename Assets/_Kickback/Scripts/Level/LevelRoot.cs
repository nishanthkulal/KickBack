using Kickback.Hazards;
using UnityEngine;

namespace Kickback.Level
{
    /// <summary>Per-level scene anchor holding spawn, checkpoints, kill line, exit hatch, and optional hint arrow.</summary>
    public class LevelRoot : MonoBehaviour
    {
        [SerializeField] private LevelDefinition levelDefinition;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float killLineHeight = -12f;
        [SerializeField] private ExitHatch exitHatch;
        [SerializeField] private Checkpoint[] checkpoints;
        [SerializeField] private bool panRouteOnFirstPlay;
        [SerializeField] private Transform panTargetPoint;
        [SerializeField] private GameObject fiveDeathHintArrow;

        public LevelDefinition Definition => levelDefinition;
        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : Vector2.zero;
        public float KillLineHeight => killLineHeight;
        public ExitHatch ExitHatch => exitHatch;
        public Checkpoint[] Checkpoints => checkpoints;
        public bool PanRouteOnFirstPlay => panRouteOnFirstPlay;
        public Transform PanTargetPoint => panTargetPoint;

        public void Configure(
            LevelDefinition def,
            Transform spawn,
            float killY,
            ExitHatch hatch,
            Checkpoint[] cps = null,
            bool panFirstPlay = false,
            Transform panTarget = null,
            GameObject hintArrow = null)
        {
            levelDefinition = def;
            spawnPoint = spawn;
            killLineHeight = killY;
            exitHatch = hatch;
            checkpoints = cps;
            panRouteOnFirstPlay = panFirstPlay;
            panTargetPoint = panTarget;
            fiveDeathHintArrow = hintArrow;
        }

        public void SetHintArrowVisible(bool visible)
        {
            if (fiveDeathHintArrow != null)
            {
                fiveDeathHintArrow.SetActive(visible);
            }
        }
    }
}
