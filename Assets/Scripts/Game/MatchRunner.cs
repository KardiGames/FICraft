using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Game
{
    public sealed class MatchRunner : MonoBehaviour
    {
        MatchSimulation _simulation;
        float _tickRate = 30f;
        double _accumulator;

        public float SpeedMultiplier { get; private set; } = 1f;
        public bool IsPaused { get; set; }

        public void Initialize(MatchSimulation simulation, float tickRate)
        {
            _simulation = simulation;
            _tickRate = Mathf.Max(1f, tickRate);
        }

        public void SetSpeed(float speed)
        {
            SpeedMultiplier = Mathf.Clamp(speed, 0.25f, 8f);
            IsPaused = false;
        }

        public void CycleSpeed()
        {
            if (SpeedMultiplier < 2f)
                SetSpeed(2f);
            else if (SpeedMultiplier < 4f)
                SetSpeed(4f);
            else
                SetSpeed(1f);
        }

        void Update()
        {
            if (_simulation == null || IsPaused)
                return;

            _accumulator += Time.deltaTime * SpeedMultiplier;
            double step = 1.0 / _tickRate;
            int guard = 0;

            while (_accumulator >= step && guard < 32)
            {
                _simulation.Tick((float)step);
                _accumulator -= step;
                guard++;
            }

            if (guard >= 32)
                _accumulator = 0.0;
        }
    }
}
