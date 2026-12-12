using UnityEngine;

namespace Prototype
{
    public class Enemy : Hostile
    {
        private const float HitCooldown = 0.5f;
        private const float ReachBeyondBody = 0.35f;
        private const float Stiffness = 0.8f;
        private const float MaxCorrection = 0.25f;
        private const float ArmyReach = 9f;
        private const float FlashSeconds = 0.07f;
        private const float HitKnockSpeed = 4f;
        private const float KnockDecay = 10f;
        private const float HoldShimmer = 30f;
        private const float RefuseFlashSeconds = 0.25f;

        private SpriteRenderer _renderer;
        private Sprite _litSprite;
        private Color _color;
        private Vector2 _position;
        private Vector2 _knock;
        private Vector2 _lastTarget;
        private float _speed;
        private float _damage;
        private float _reach;
        private float _hitTimer;
        private float _spacing;
        private float _mass;
        private float _flash;
        private float _hold;
        private float _refuseTimer;
        private int _takenKind = -1;
        private bool _verdictDue;
        private bool _ember;

        public Vector2 Position => _position;
        public Vector2 Target => _lastTarget;
        public float Spacing => _spacing;
        public int HashIndex { get; set; } = -1;
        public bool IsTaken => _takenKind >= 0;
        public RecruitKind TakenKind => (RecruitKind)Mathf.Max(0, _takenKind);
        public bool VerdictDue => _verdictDue;
        public bool CanStartDelivery => IsTaken && !IsDead && _hold <= 0f && !_verdictDue && _refuseTimer <= 0f;
        private Color RestColor => _ember ? Color.white : _color;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        public void Spawn(GameController game, Vector2 position, Color color, float scale, float health, float speed, float damage, int takenKind = -1)
        {
            _takenKind = takenKind;
            _hold = 0f;
            _refuseTimer = 0f;
            _verdictDue = false;
            var radius = scale * 0.5f;
            InitHostile(game, health, radius);
            _position = position;
            _lastTarget = position;
            _knock = Vector2.zero;
            transform.position = position;
            transform.localScale = new Vector3(scale, scale, 1f);
            if (_ember)
            {
                _ember = false;
                _renderer.sprite = _litSprite;
            }
            _color = color;
            _renderer.color = color;
            _flash = 0f;
            _speed = speed;
            _damage = damage;
            _reach = radius + ReachBeyondBody;
            _hitTimer = 0f;
            _spacing = scale;
            _mass = scale * scale;
            HashIndex = -1;
        }

        public void Knock(Vector2 direction, float speed)
        {
            _knock += direction * (speed / _mass);
        }

        public void Hold(float seconds)
        {
            _hold = seconds;
            _knock = Vector2.zero;
        }

        public void Refuse(float seconds)
        {
            _verdictDue = false;
            _refuseTimer = seconds;
            _flash = RefuseFlashSeconds;
            _renderer.color = Theme.HurtColor;
        }

        public void SetLit(bool lit, Sprite emberSprite)
        {
            var ember = !lit && !IsTaken;
            if (ember == _ember)
            {
                return;
            }
            _ember = ember;
            if (ember)
            {
                _litSprite = _renderer.sprite;
                _renderer.sprite = emberSprite;
            }
            else
            {
                _renderer.sprite = _litSprite;
            }
            if (_flash <= 0f)
            {
                _renderer.color = RestColor;
            }
        }

        public void Step(float deltaTime, Vector2 target, Vector2 correction, bool corrupted)
        {
            _lastTarget = target;
            if (_refuseTimer > 0f)
            {
                _refuseTimer -= deltaTime;
            }
            if (_hold > 0f || _verdictDue)
            {
                TickHold(deltaTime);
                return;
            }
            var speed = corrupted ? _speed * _game.CorruptedSpeedMultiplier : _speed;
            var toTarget = target - _position;
            var distanceSqr = toTarget.sqrMagnitude;
            if (distanceSqr > _reach * _reach)
            {
                _position += toTarget * (speed * deltaTime / Mathf.Sqrt(distanceSqr));
            }
            if (_knock.sqrMagnitude > 0.0001f)
            {
                _position += _knock * deltaTime;
                _knock *= Mathf.Exp(-KnockDecay * deltaTime);
            }
            _position += Vector2.ClampMagnitude(correction * Stiffness, MaxCorrection);
            transform.position = _position;
            if (_flash > 0f)
            {
                _flash -= deltaTime;
                if (_flash <= 0f)
                {
                    _renderer.color = RestColor;
                }
            }
            _hitTimer -= deltaTime;
            if (_hitTimer > 0f || distanceSqr > ArmyReach * ArmyReach)
            {
                return;
            }
            if (_game.TryHitUnitAt(_position, _reach, _damage))
            {
                _hitTimer = HitCooldown;
            }
        }

        private void TickHold(float deltaTime)
        {
            if (_verdictDue)
            {
                return;
            }
            _hold -= deltaTime;
            _renderer.color = Color.Lerp(_color, Theme.SparkColor, 0.5f + 0.5f * Mathf.Sin(_hold * HoldShimmer));
            if (_hold > 0f)
            {
                return;
            }
            _hold = 0f;
            _verdictDue = true;
            _renderer.color = _color;
        }

        protected override void OnDamaged(float amount)
        {
            _flash = FlashSeconds;
            _renderer.color = _ember ? Theme.HurtColor : Color.white;
            var away = _position - _lastTarget;
            var distance = away.magnitude;
            if (distance > 0.0001f)
            {
                Knock(away / distance, HitKnockSpeed);
            }
        }

        protected override void OnKilled()
        {
            _game.OnEnemyKilled(this);
        }
    }
}
