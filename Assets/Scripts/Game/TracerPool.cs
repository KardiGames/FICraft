using UnityEngine;
using UnityEngine.Rendering;

namespace FICraft.Game
{
    public sealed class TracerPool : MonoBehaviour
    {
        const float Lifetime = 0.07f;

        LineRenderer[] _lines;
        float[] _timers;
        int _next;

        public void Initialize(int capacity)
        {
            _lines = new LineRenderer[capacity];
            _timers = new float[capacity];

            Material material = PrimitiveFactory.CreateUnlitMaterial(new Color(1f, 0.85f, 0.30f));

            for (int i = 0; i < capacity; i++)
            {
                var tracer = new GameObject("Tracer");
                tracer.transform.SetParent(transform, false);

                var line = tracer.AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.startWidth = 0.05f;
                line.endWidth = 0.02f;
                line.material = material;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;

                _lines[i] = line;
            }
        }

        public void Show(Vector2 from, Vector2 to)
        {
            if (_lines == null || _lines.Length == 0)
                return;

            LineRenderer line = _lines[_next];
            _timers[_next] = Lifetime;
            _next = (_next + 1) % _lines.Length;

            line.SetPosition(0, new Vector3(from.x, 0.25f, from.y));
            line.SetPosition(1, new Vector3(to.x, 0.25f, to.y));
            line.enabled = true;
        }

        void Update()
        {
            if (_lines == null)
                return;

            for (int i = 0; i < _lines.Length; i++)
            {
                if (!_lines[i].enabled)
                    continue;

                _timers[i] -= Time.deltaTime;
                if (_timers[i] <= 0f)
                    _lines[i].enabled = false;
            }
        }
    }
}
