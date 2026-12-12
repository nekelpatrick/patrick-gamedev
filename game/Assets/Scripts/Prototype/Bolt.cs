using UnityEngine;

namespace Prototype
{
    public class Bolt : MonoBehaviour
    {
        private const float Speed = 14f;
        private const float Lifetime = 1.5f;

        private GameController _game;
        private Hostile _target;
        private int _generation;
        private float _damage;
        private float _life;

        public void Init(GameController game, Hostile target, float damage)
        {
            _game = game;
            _target = target;
            _generation = target.Generation;
            _damage = damage;
            _life = Lifetime;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_target == null || _target.IsDead || _target.Generation != _generation || _life <= 0f)
            {
                _game.ReleaseBolt(this);
                return;
            }
            Vector2 position = transform.position;
            Vector2 targetPosition = _target.transform.position;
            position = Vector2.MoveTowards(position, targetPosition, Speed * Time.deltaTime);
            transform.position = position;
            if ((targetPosition - position).sqrMagnitude > 0.04f)
            {
                return;
            }
            _target.TakeDamage(_damage);
            _game.ReleaseBolt(this);
        }
    }
}
