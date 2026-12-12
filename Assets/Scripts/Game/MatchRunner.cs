using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Game
{
    public sealed class MatchRunner : MonoBehaviour
    {
        MatchSimulation _simulation;
        float _tickRate = 30f;
        double _accumulator;

        public void Initialize(MatchSimulation simulation, float tickRate)
        {
            _simulation = simulation;
            _tickRate = Mathf.Max(1f, tickRate);
        }

        void Update()
        {
            if (_simulation == null)
                return;

            _accumulator += Time.deltaTime;
            double step = 1.0 / _tickRate;
            int guard = 0;

            while (_accumulator >= step && guard < 16)
            {
                _simulation.Tick((float)step);
                _accumulator -= step;
                guard++;
            }

            if (guard >= 16)
                _accumulator = 0.0;
        }
    }
}
