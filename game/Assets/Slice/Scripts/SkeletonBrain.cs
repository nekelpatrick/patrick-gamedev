using UnityEngine;

namespace Slice
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Unit))]
    public sealed class SkeletonBrain : MonoBehaviour
    {
        [SerializeField] private float _thinkInterval = 0.35f;

        private Unit _unit;
        private Unit _target;
        private float _thinkAt;

        private void Awake()
        {
            _unit = GetComponent<Unit>();
        }

        private void Update()
        {
            var game = SliceGame.Instance;
            if (game == null || _unit.IsDead || !_unit.CanAct)
            {
                return;
            }
            var now = Time.time;
            if (now >= _thinkAt || _target == null || _target.IsDead)
            {
                _thinkAt = now + _thinkInterval + Random.value * 0.15f;
                _target = game.NearestEnemy(_unit, game.Tuning.SkeletonAggro);
            }
            if (_target == null)
            {
                return;
            }
            var d = _target.Position - _unit.Position;
            d.y = 0f;
            var distance = d.magnitude;
            if (distance > _unit.Stats.Range * 0.85f)
            {
                _unit.SetMove(d / distance, 1f);
            }
            else
            {
                _unit.TryAttack(d);
            }
        }
    }
}