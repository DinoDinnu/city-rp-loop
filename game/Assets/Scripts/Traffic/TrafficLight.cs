using UnityEngine;

namespace MobileRP.Traffic
{
    /// <summary>
    /// Traffic light controller at an intersection.
    /// Cycles through phases: NS green / EW red, then NS red / EW green.
    /// Exposes current state for AI cars to obey.
    /// </summary>
    public sealed class TrafficLight : MonoBehaviour
    {
        public enum Phase { NSGreen, EWGreen }

        [Header("Timing")]
        [Tooltip("Seconds for NS green phase.")]
        public float nsGreenDuration = 15f;
        [Tooltip("Seconds for EW green phase.")]
        public float ewGreenDuration = 15f;
        [Tooltip("Yellow transition duration (seconds).")]
        public float yellowDuration = 3f;

        [Header("Visuals (optional)")]
        public Renderer nsLightRenderer;
        public Renderer ewLightRenderer;
        public Material greenMat;
        public Material redMat;
        public Material yellowMat;

        private Phase _phase = Phase.NSGreen;
        private float _phaseTimer;
        private bool _isYellow;

        public Phase CurrentPhase => _phase;
        public bool IsYellow => _isYellow;
        public bool IsNSGreen => _phase == Phase.NSGreen && !_isYellow;
        public bool IsEWGreen => _phase == Phase.EWGreen && !_isYellow;

        private void Start()
        {
            _phaseTimer = nsGreenDuration;
            UpdateVisuals();
        }

        private void Update()
        {
            _phaseTimer -= Time.deltaTime;
            if (_phaseTimer <= 0f)
            {
                AdvancePhase();
            }
        }

        private void AdvancePhase()
        {
            if (_isYellow)
            {
                // Yellow -> switch to other green
                _isYellow = false;
                _phase = (_phase == Phase.NSGreen) ? Phase.EWGreen : Phase.NSGreen;
                _phaseTimer = (_phase == Phase.NSGreen) ? nsGreenDuration : ewGreenDuration;
            }
            else
            {
                // Green -> yellow
                _isYellow = true;
                _phaseTimer = yellowDuration;
            }
            UpdateVisuals();
        }

        private static readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void UpdateVisuals()
        {
            if (nsLightRenderer == null || ewLightRenderer == null) return;

            Color nsColor, ewColor;
            if (_isYellow)
            {
                nsColor = ewColor = yellowMat != null ? yellowMat.color : Color.yellow;
            }
            else if (_phase == Phase.NSGreen)
            {
                nsColor = greenMat != null ? greenMat.color : Color.green;
                ewColor = redMat != null ? redMat.color : Color.red;
            }
            else
            {
                nsColor = redMat != null ? redMat.color : Color.red;
                ewColor = greenMat != null ? greenMat.color : Color.green;
            }

            _mpb.SetColor(BaseColorId, nsColor);
            nsLightRenderer.SetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, ewColor);
            ewLightRenderer.SetPropertyBlock(_mpb);
        }

        /// <summary>Check if a car moving along the given direction (normalized) has green.
        /// dir: (1,0) = +X (east), (-1,0) = -X (west), (0,1) = +Z (north), (0,-1) = -Z (south).</summary>
        public bool HasGreen(Vector2 dir)
        {
            if (_isYellow) return false; // treat yellow as stop for AI
            bool movingNS = Mathf.Abs(dir.y) > Mathf.Abs(dir.x);
            return movingNS ? IsNSGreen : IsEWGreen;
        }

        /// <summary>Set initial phase from RoadNetwork stub (0 = NS green, 1 = EW green).</summary>
        public void SetInitialPhase(int phaseIndex)
        {
            _phase = (phaseIndex == 0) ? Phase.NSGreen : Phase.EWGreen;
            _phaseTimer = (_phase == Phase.NSGreen) ? nsGreenDuration : ewGreenDuration;
            _isYellow = false;
            UpdateVisuals();
        }
    }
}