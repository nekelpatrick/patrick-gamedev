using UnityEngine;

namespace Slice
{
    public sealed class Mouth : MonoBehaviour
    {
        [SerializeField] private SliceTuning _tuning;
        [SerializeField] private Light _glow;
        [SerializeField] private float _glowIntensity = 5f;
        [SerializeField] private float _hurtGlow = 9f;
        [SerializeField] private float _spawnRing = 2.7f;
        [SerializeField] private float _spawnSpread = 75f;

        private float _health;
        private float _nextSpawn;
        private float _hurtUntil;
        private bool _closed;
        private float _closedAt;
        private bool _openingDone;

        public bool IsOpen => !_closed;
        public float Radius => _tuning.MouthRadius;
        public Vector3 Position => transform.position;
        public float HealthFraction => Mathf.Clamp01(_health / _tuning.MouthHealth);

        private void Awake()
        {
            _health = _tuning.MouthHealth;
            _nextSpawn = Time.time + 2.5f;
        }

        private void Update()
        {
            var now = Time.time;
            if (_closed)
            {
                _glow.intensity = Mathf.MoveTowards(_glow.intensity, 0f, _glowIntensity * Time.deltaTime);
                return;
            }
            var game = SliceGame.Instance;
            if (!_openingDone)
            {
                _openingDone = true;
                for (var i = 0; i < _tuning.OpeningBurst; i++)
                {
                    var angle = (i + 0.5f) / _tuning.OpeningBurst * Mathf.PI - Mathf.PI;
                    var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (Radius + 3.5f + i % 2);
                    game.TrySpawnSkeleton(Position + offset, Quaternion.LookRotation(-Vector3.forward), 0f);
                }
            }
            if (now >= _nextSpawn && game.State == SliceState.Playing)
            {
                var interval = Mathf.Lerp(_tuning.SpawnIntervalLate, _tuning.SpawnInterval, HealthFraction);
                _nextSpawn = now + interval;
                var away = Position - game.Hero.Position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                var turn = Quaternion.Euler(0f, Random.Range(-_spawnSpread, _spawnSpread), 0f);
                var spot = Position + turn * away.normalized * _spawnRing;
                var face = game.Hero.Position - spot;
                face.y = 0f;
                game.TrySpawnSkeleton(spot, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity, _tuning.SpawnRiseTime);
            }
            var pulse = 0.72f + 0.28f * Mathf.Sin(now * 2.6f);
            _glow.intensity = now < _hurtUntil ? _hurtGlow : _glowIntensity * pulse * (0.6f + 0.4f * HealthFraction);
        }

        public void TakeHit(float damage)
        {
            if (_closed)
            {
                return;
            }
            _health -= damage;
            _hurtUntil = Time.time + 0.08f;
            if (_health <= 0f)
            {
                _health = 0f;
                _closed = true;
                _closedAt = Time.time;
                SliceGame.Instance.OnMouthClosed();
            }
        }
    }
}