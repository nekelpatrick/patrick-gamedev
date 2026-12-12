using UnityEngine;

namespace Prototype
{
    public class Bolt : MonoBehaviour
    {
        private const float Speed = 14f;

        private Hostile _target;
        private int _generation;
        private float _damage;
        private float _life = 1.5f;

        public void Init(Hostile target, float damage)
        {
            _target = target;
            _generation = target.Generation;
            _damage = damage;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_target == null || _target.IsDead || _target.Generation != _generation || _life <= 0f)
            {
                Destroy(gameObject);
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
            Destroy(gameObject);
        }
    }
}
