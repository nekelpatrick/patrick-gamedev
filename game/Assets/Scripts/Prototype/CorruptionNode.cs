using UnityEngine;

namespace Prototype
{
    public class CorruptionNode : Hostile
    {
        private const float StartRadius = 1f;
        private const float PulseSpeed = 5f;

        private Transform _patch;
        private SpriteRenderer _core;
        private GameObject _tendril;
        private CorruptionNode _parent;
        private Vector2 _position;
        private Vector2 _linkEnd;
        private bool _linked;
        private float _patchRadius;
        private float _maxRadius;
        private float _growth;
        private float _emitInterval;
        private float _seedInterval;
        private float _emitTimer;
        private float _seedTimer;

        public Vector2 Position => _position;
        public Vector2 LinkEnd => _linkEnd;
        public bool Linked => _linked;
        public float PatchRadius => _patchRadius;

        public void Init(GameController game, float health, float radius, Transform patch, SpriteRenderer core, GameObject tendril, CorruptionNode parent, float maxRadius, float growth, float emitInterval, float seedInterval)
        {
            InitHostile(game, health, radius);
            _patch = patch;
            _core = core;
            _tendril = tendril;
            _parent = parent;
            _linked = tendril != null;
            _position = transform.position;
            _linkEnd = _linked ? parent.Position : _position;
            _maxRadius = maxRadius;
            _growth = growth;
            _emitInterval = emitInterval;
            _seedInterval = seedInterval;
            _emitTimer = emitInterval;
            _seedTimer = seedInterval;
            SetPatchRadius(StartRadius);
        }

        protected override void OnKilled()
        {
            _game.OnNodeKilled(this);
        }

        private void Update()
        {
            if (IsDead || _game.IsPaused)
            {
                return;
            }
            _core.color = Color.Lerp(Theme.NodeDimColor, Theme.NodeColor, 0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed));
            if (_linked && (_parent == null || _parent.IsDead))
            {
                _linked = false;
                _tendril.SetActive(false);
            }
            _emitTimer -= Time.deltaTime;
            if (_emitTimer <= 0f)
            {
                _emitTimer = _emitInterval;
                _game.EmitFromNode(this);
            }
            if (_patchRadius < _maxRadius)
            {
                SetPatchRadius(Mathf.Min(_maxRadius, _patchRadius + _growth * Time.deltaTime));
                return;
            }
            _seedTimer -= Time.deltaTime;
            if (_seedTimer > 0f)
            {
                return;
            }
            _seedTimer = _seedInterval;
            _game.SeedFromNode(this);
        }

        private void SetPatchRadius(float radius)
        {
            _patchRadius = radius;
            var diameter = radius * 2f;
            _patch.localScale = new Vector3(diameter, diameter, 1f);
        }
    }
}
