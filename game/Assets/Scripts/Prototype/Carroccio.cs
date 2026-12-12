using UnityEngine;

namespace Prototype
{
    public class Carroccio : MonoBehaviour
    {
        private const float HurtFlashSeconds = 0.12f;
        private const float HitCooldown = 0.25f;

        private GameController _game;
        private SpriteRenderer _renderer;
        private Color _color;
        private float _health;
        private float _maxHealth;
        private float _flash;
        private float _hitReadyAt;

        public float Health => _health;
        public float MaxHealth => _maxHealth;
        public bool IsDead => _health <= 0f;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _color = _renderer.color;
        }

        public void Init(GameController game, float maxHealth)
        {
            _game = game;
            _maxHealth = maxHealth;
            _health = maxHealth;
            _hitReadyAt = 0f;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || Time.time < _hitReadyAt)
            {
                return;
            }
            _hitReadyAt = Time.time + HitCooldown;
            _health -= amount;
            _flash = HurtFlashSeconds;
            _renderer.color = Theme.HurtColor;
            _game.OnCarroccioHit(amount);
            if (_health <= 0f)
            {
                _game.OnCarroccioFell();
            }
        }

        public void Mend(float amount)
        {
            if (IsDead)
            {
                return;
            }
            _health = Mathf.Min(_maxHealth, _health + amount);
        }

        public void Step(float deltaTime, Vector2 target, float speed, float keep)
        {
            if (_flash > 0f)
            {
                _flash -= deltaTime;
                if (_flash <= 0f)
                {
                    _renderer.color = _color;
                }
            }
            if (IsDead)
            {
                return;
            }
            Vector2 position = transform.position;
            var toTarget = target - position;
            var distance = toTarget.magnitude;
            if (distance <= keep)
            {
                return;
            }
            var step = Mathf.Min(speed * deltaTime, distance - keep);
            transform.position = position + toTarget * (step / distance);
        }
    }
}
