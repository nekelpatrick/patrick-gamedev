using UnityEngine;

namespace Prototype
{
    public class NightEnemy : MonoBehaviour
    {
        private const float FlashSeconds = 0.08f;
        private const float KnockDamping = 9f;
        private const float TellRimSeconds = 0.06f;
        private const float TellPopScale = 1.25f;
        private const float TellHoldScale = 1.1f;
        private const float TellSettleSeconds = 0.12f;

        private NightController _night;
        private SpriteRenderer _body;
        private SpriteRenderer _rim;
        private Transform _bodyTransform;
        private float _health;
        private float _windup;
        private float _cooldown;
        private float _stun;
        private float _flash;
        private bool _staggered;
        private Vector2 _knock;
        private float _height;
        private float _lift;
        private int _airHits;

        public bool IsDead => _health <= 0f;
        public bool IsStaggered => _staggered && _stun > 0f;
        public bool IsStunned => _stun > 0f;
        public bool IsWindingUp => _windup > 0f;
        public float Health => _health;
        public Vector2 Position => transform.position;
        public bool IsAirborne => _height > 0f || _lift > 0f;
        public float Height => _height;
        public int AirHits => _airHits;
        public bool TellShown => _rim != null && _rim.enabled;
        public float BodyScale => _bodyTransform.localScale.x;
        public Color BodyColor => _body.color;

        public void Build(NightController night, SpriteRenderer body, SpriteRenderer rim)
        {
            _night = night;
            _body = body;
            _bodyTransform = body.transform;
            _rim = rim;
            _rim.enabled = false;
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
            _height = 0f;
            _lift = 0f;
            _airHits = 0;
            _body.color = Theme.EnemyColor;
            _bodyTransform.localPosition = Vector3.zero;
            EndTell();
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
            EndTell();
            if (IsAirborne)
            {
                _airHits++;
                _lift = Mathf.Max(_lift, _night.JuggleLift);
                _knock += push * _night.AirPushScale;
            }
            else
            {
                _stun = Mathf.Max(_stun, stunSeconds);
                _staggered = stagger || (_staggered && _stun > 0f);
                _knock += push;
            }
            _flash = FlashSeconds;
            _body.color = Color.white;
            if (IsDead)
            {
                _night.OnEnemyKilled();
            }
        }

        public void Launch(float damage, float lift)
        {
            if (IsDead)
            {
                return;
            }
            var airborne = IsAirborne;
            TakeBlow(damage, Vector2.zero, 0f, false);
            if (IsDead)
            {
                return;
            }
            if (!airborne)
            {
                _airHits = 0;
            }
            _lift = Mathf.Max(_lift, lift);
            _stun = 0f;
            _staggered = false;
        }

        public void Step(float deltaTime, Vector2 wolf, Vector2 separation)
        {
            Vector2 position = transform.position;
            position += _knock * deltaTime;
            _knock = Vector2.Lerp(_knock, Vector2.zero, 1f - Mathf.Exp(-KnockDamping * deltaTime));
            if (IsAirborne)
            {
                StepAir(deltaTime);
                transform.position = position;
                Recolor(deltaTime);
                return;
            }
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
                    EndTell();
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
                _night.OnEnemyWindup();
            }
            else if (distance > _night.EnemyStrikeRange * 0.8f)
            {
                position += toWolf / Mathf.Max(distance, 0.0001f) * (_night.EnemySpeed * deltaTime);
            }
            transform.position = position + separation * deltaTime;
            Recolor(deltaTime);
        }

        private void StepAir(float deltaTime)
        {
            _lift -= _night.LaunchGravity * deltaTime;
            _height += _lift * deltaTime;
            if (_height <= 0f && _lift <= 0f)
            {
                _height = 0f;
                _lift = 0f;
                _airHits = 0;
                _stun = _night.LandingStunSeconds;
                _staggered = false;
            }
            _bodyTransform.localPosition = new Vector3(0f, _height, 0f);
        }

        private void Recolor(float deltaTime)
        {
            if (_windup > 0f)
            {
                DrawTell();
            }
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
            _body.color = _windup > 0f ? Theme.EmberEyeColor : Theme.EnemyColor;
        }

        private void DrawTell()
        {
            var elapsed = _night.EnemyWindupSeconds - _windup;
            _rim.enabled = elapsed < TellRimSeconds;
            var scale = elapsed < TellRimSeconds
                ? TellPopScale
                : Mathf.Lerp(TellPopScale, TellHoldScale, (elapsed - TellRimSeconds) / TellSettleSeconds);
            _bodyTransform.localScale = new Vector3(scale, scale, 1f);
        }

        private void EndTell()
        {
            _rim.enabled = false;
            _bodyTransform.localScale = Vector3.one;
        }
    }
}
