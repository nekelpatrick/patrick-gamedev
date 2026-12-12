using UnityEngine;

namespace Prototype
{
    public abstract class Hostile : MonoBehaviour
    {
        protected GameController _game;

        private float _health;
        private float _radius;

        public bool IsDead => _health <= 0f;
        public float Radius => _radius;
        public int Generation { get; private set; }

        public void TakeDamage(float amount)
        {
            if (IsDead)
            {
                return;
            }
            _health -= amount;
            _game.ReportHit(transform.position, amount);
            OnDamaged(amount);
            if (_health <= 0f)
            {
                OnKilled();
            }
        }

        public void Purge()
        {
            if (IsDead)
            {
                return;
            }
            _health = 0f;
            OnKilled();
        }

        public void Vanish()
        {
            _health = 0f;
        }

        protected void InitHostile(GameController game, float health, float radius)
        {
            _game = game;
            _health = health;
            _radius = radius;
            Generation++;
        }

        protected virtual void OnDamaged(float amount)
        {
        }

        protected abstract void OnKilled();
    }
}
