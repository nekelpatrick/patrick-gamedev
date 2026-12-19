using UnityEngine;

namespace Slice
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Unit))]
    public sealed class SoldierBrain : MonoBehaviour
    {
        [SerializeField] private Vector3 _slot = new Vector3(0f, 0f, -2f);
        [SerializeField] private float _thinkInterval = 0.25f;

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
            if (game == null || _unit.IsDead)
            {
                return;
            }
            var tuning = game.Tuning;
            var hero = game.Hero;
            var me = _unit.Position;
            var now = Time.time;
            if (now >= _thinkAt)
            {
                _thinkAt = now + _thinkInterval + Random.value * 0.1f;
                _target = game.NearestEnemy(_unit, tuning.SoldierAggro);
            }
            if (_target != null && _target.IsDead)
            {
                _target = null;
            }
            var anchor = hero.IsDead ? me : hero.Position;
            var fromHero = me - anchor;
            fromHero.y = 0f;
            if (fromHero.sqrMagnitude > tuning.SoldierLeash * tuning.SoldierLeash)
            {
                _target = null;
            }
            if (_target != null)
            {
                Engage(_target.Position, _unit.Stats.Range * 0.8f);
                return;
            }
            if (hero.IsDead)
            {
                return;
            }
            var slot = anchor + _slot - me;
            slot.y = 0f;
            var distance = slot.magnitude;
            if (distance > 0.8f)
            {
                _unit.SetMove(slot / distance, distance > 3.5f ? 1f : 0.5f);
            }
        }

        private void Engage(Vector3 point, float reach)
        {
            var d = point - _unit.Position;
            d.y = 0f;
            var distance = d.magnitude;
            if (distance > reach)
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