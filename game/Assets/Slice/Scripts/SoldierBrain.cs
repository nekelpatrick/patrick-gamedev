using UnityEngine;

namespace Slice
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Unit))]
    public sealed class SoldierBrain : MonoBehaviour
    {
        [SerializeField] private int _formationIndex;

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
                _thinkAt = now + tuning.SoldierThink + Random.value * tuning.SoldierThinkJitter;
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
            if (hero.IsDead || !tuning.HasFormation)
            {
                return;
            }
            var slot = anchor + tuning.FormationSlot(_formationIndex) - me;
            slot.y = 0f;
            var distance = slot.magnitude;
            if (distance > tuning.SoldierSlotTolerance)
            {
                _unit.SetMove(slot / distance, 1f);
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