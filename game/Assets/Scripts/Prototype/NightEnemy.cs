using UnityEngine;

namespace Prototype
{
    public class NightEnemy : MonoBehaviour
    {
        private const float FlashSeconds = 0.08f;
        private const float KnockDamping = 9f;

        private NightController _night;
        private SpriteRenderer _body;
        private Transform _bodyTransform;
        private float _health;
        private float _windup;
        private float _cooldown;
        private float _stun;
        private float _flash;
        private bool _staggered;
        private Vector2 _knock;

        public bool IsDead => _health <= 0f;
        public bool IsStaggered => _staggered && _stun > 0f;
        public bool IsStunned => _stun > 0f;
        public bool IsWindingUp => _windup > 0f;
        public float Health => _health;
        public Vector2 Position => transform.position;

        public void Build(NightController night, SpriteRenderer body)
        {
            _night = night;
            _body = body;
            _bodyTransform = body.transform;
        }

        public void Spawn(Vector2 position, float health)
        {
            transform.position = position;
            _health = health;
            _windup = 0f;
            _cooldown = 0.5f;
            _stun = 0f;
            _flash = 0f;
            _staggered = false;
            _knock = Vector2.zero;
            _body.color = Theme.EnemyColor;
            _bodyTransform.localPosition = Vector3.zero;
            gameObject.SetActive(true);
        }

        public void TakeBlow(float damage, Vector2 push, float stunSeconds, bool stagger)
        {
            if (IsDead)
            {
                return;
            }
            _health -= damage;
            _windup = 0f;
            _stun = Mathf.Max(_stun, stunSeconds);
            _staggered = stagger || (_staggered && _stun > 0f);
            _knock += push;
            _flash = FlashSeconds;
            _body.color = Color.white;
            if (IsDead)
            {
                _night.OnEnemyKilled();
            }
        }

        public void Step(float deltaTime, Vector2 wolf, Vector2 separation)
        {
            Vector2 position = transform.position;
            position += _knock * deltaTime;
            _knock = Vector2.Lerp(_knock, Vector2.zero, 1f - Mathf.Exp(-KnockDamping * deltaTime));
            if (_stun > 0f)
            {
                _stun -= deltaTime;
                _bodyTransform.localPosition = _staggered ? new Vector3(Mathf.Sin(_stun * 60f) * 0.06f, 0f, 0f) : Vector3.zero;
                if (_stun <= 0f)
                {
                    _staggered = false;
                    _bodyTransform.localPosition = Vector3.zero;
                }
                transform.position = position + separation * deltaTime;
                Recolor(deltaTime);
                return;
            }
            _cooldown -= deltaTime;
            var toWolf = wolf - position;
            var distance = toWolf.magnitude;
            if (_windup > 0f)
            {
                _windup -= deltaTime;
                if (_windup <= 0f)
                {
                    _cooldown = _night.EnemyStrikeCooldown;
                    if (distance <= _night.EnemyStrikeReach)
                    {
                        _night.OnEnemyStrike();
                    }
                }
            }
            else if (distance <= _night.EnemyStrikeRange && _cooldown <= 0f)
            {
                _windup = _night.EnemyWindupSeconds;
            }
            else if (distance > _night.EnemyStrikeRange * 0.8f)
            {
                position += toWolf / Mathf.Max(distance, 0.0001f) * (_night.EnemySpeed * deltaTime);
            }
            transform.position = position + separation * deltaTime;
            Recolor(deltaTime);
        }

        private void Recolor(float deltaTime)
        {
            if (_flash > 0f)
            {
                _flash -= deltaTime;
                if (_flash > 0f)
                {
                    return;
                }
            }
            if (_staggered && _stun > 0f)
            {
                _body.color = Theme.StaggerColor;
                return;
            }
            _body.color = _windup > 0f
                ? Color.Lerp(Theme.EnemyColor, Theme.WindupColor, 1f - _windup / _night.EnemyWindupSeconds)
                : Theme.EnemyColor;
        }
    }
}
