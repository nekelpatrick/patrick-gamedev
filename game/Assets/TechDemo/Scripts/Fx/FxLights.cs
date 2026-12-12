using UnityEngine;

namespace TechDemo
{
    internal sealed class FxLights
    {
        private const float Attack = 0.03f;

        private readonly Light[] _lights;
        private readonly float[] _age;
        private readonly float[] _duration;
        private readonly float[] _intensity;
        private readonly float[] _seed;
        private readonly bool[] _burn;
        private readonly bool[] _active;
        private int _cursor;

        public FxLights(Transform parent, int count)
        {
            count = Mathf.Max(1, count);
            _lights = new Light[count];
            _age = new float[count];
            _duration = new float[count];
            _intensity = new float[count];
            _seed = new float[count];
            _burn = new bool[count];
            _active = new bool[count];
            for (var i = 0; i < count; i++)
            {
                var host = new GameObject("Fx Light");
                host.transform.SetParent(parent, false);
                var light = host.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
                light.intensity = 0f;
                light.enabled = false;
                _lights[i] = light;
                _seed[i] = i * 7.31f;
            }
        }

        public void Flash(Vector3 position, Color color, float intensity, float range, float duration)
        {
            Start(position, color, intensity, range, duration, false);
        }

        public void Burn(Vector3 position, Color color, float intensity, float range, float duration)
        {
            Start(position, color, intensity, range, duration, true);
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < _lights.Length; i++)
            {
                if (!_active[i])
                {
                    continue;
                }

                _age[i] += deltaTime;
                var age = _age[i];
                var duration = _duration[i];
                var light = _lights[i];
                if (age >= duration)
                {
                    _active[i] = false;
                    light.enabled = false;
                    continue;
                }

                var attack = Mathf.Clamp01(age / Attack);
                float level;
                if (_burn[i])
                {
                    var fadeOut = Mathf.Clamp01((duration - age) / Mathf.Min(0.6f, duration * 0.4f));
                    var flicker = 0.72f + 0.28f * Mathf.PerlinNoise(_seed[i], age * 9f);
                    level = attack * fadeOut * flicker;
                }
                else
                {
                    var t = age / duration;
                    level = attack * (1f - t) * (1f - t);
                }

                light.intensity = _intensity[i] * level;
            }
        }

        private void Start(Vector3 position, Color color, float intensity, float range, float duration, bool burn)
        {
            var index = Free();
            var light = _lights[index];
            light.transform.position = position;
            light.color = color;
            light.range = range;
            light.intensity = 0f;
            light.enabled = true;
            _age[index] = 0f;
            _duration[index] = Mathf.Max(0.05f, duration);
            _intensity[index] = intensity;
            _burn[index] = burn;
            _active[index] = true;
            _seed[index] += 3.17f;
        }

        private int Free()
        {
            for (var n = 0; n < _lights.Length; n++)
            {
                var index = (_cursor + n) % _lights.Length;
                if (!_active[index])
                {
                    _cursor = (index + 1) % _lights.Length;
                    return index;
                }
            }

            var oldest = 0;
            var best = -1f;
            for (var i = 0; i < _lights.Length; i++)
            {
                var progress = _age[i] / _duration[i];
                if (progress > best)
                {
                    best = progress;
                    oldest = i;
                }
            }

            return oldest;
        }
    }
}
