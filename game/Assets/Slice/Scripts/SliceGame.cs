using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Slice
{
    [DefaultExecutionOrder(-100)]
    public sealed class SliceGame : MonoBehaviour
    {
        [SerializeField] private SliceTuning _tuning;
        [SerializeField] private Unit _hero;
        [SerializeField] private Mouth _mouth;
        [SerializeField] private Transform _poolRoot;
        [SerializeField] private Transform _unitRoot;
        [SerializeField] private FollowCamera _camera;
        [SerializeField] private SliceHud _hud;
        [SerializeField] private Light _sun;
        [SerializeField] private Light _lantern;
        [SerializeField] private SliceFx _fx;
        [SerializeField] private SliceSound _sound;

        private readonly List<Unit> _order = new List<Unit>(16);
        private readonly List<Unit> _blight = new List<Unit>(48);
        private readonly Stack<Unit> _free = new Stack<Unit>(48);
        private readonly Queue<Unit> _corpses = new Queue<Unit>(64);
        private SliceState _state;
        private float _hitStopUntil;
        private float _dawnStart = -1f;
        private int _kills;
        private Camera _view;

        public static SliceGame Instance { get; private set; }

        public SliceState State => _state;
        public SliceTuning Tuning => _tuning;
        public Unit Hero => _hero;
        public Mouth Mouth => _mouth;
        public int Kills => _kills;
        public int BlightAlive => _blight.Count;
        public int SoldiersAlive => _order.Count - (_hero.IsDead ? 0 : 1);

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            _view = _camera.GetComponent<Camera>();
            var mix = _tuning.BlightMix;
            for (var i = 0; i < _tuning.PoolSize; i++)
            {
                _free.Push(Instantiate(mix[i % mix.Length], _poolRoot));
            }
            var found = FindObjectsByType<Unit>(FindObjectsSortMode.None);
            for (var i = 0; i < found.Length; i++)
            {
                Register(found[i]);
            }
            if (_lantern != null)
            {
                _lantern.color = _tuning.LanternColor;
                _lantern.intensity = _tuning.LanternIntensity;
                _lantern.range = _tuning.LanternRange;
                _lantern.transform.localPosition = Vector3.up * _tuning.LanternHeight;
            }
            ApplyLight(0f);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            Time.timeScale = _hud.CreditsOpen ? 0f : Time.unscaledTime < _hitStopUntil ? _tuning.HitStopScale : 1f;
            if (_dawnStart >= 0f)
            {
                ApplyLight(Mathf.SmoothStep(0f, 1f, (Time.time - _dawnStart) / _tuning.DawnTime));
            }
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            var restart = (keyboard != null && keyboard.rKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (restart)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        public List<Unit> Allies(Faction faction)
        {
            return faction == Faction.Order ? _order : _blight;
        }

        public List<Unit> Enemies(Faction faction)
        {
            return faction == Faction.Order ? _blight : _order;
        }

        public void Register(Unit unit)
        {
            if (unit.IsDead || !unit.gameObject.activeInHierarchy)
            {
                return;
            }
            var list = Allies(unit.Faction);
            if (!list.Contains(unit))
            {
                list.Add(unit);
            }
        }

        public void Unregister(Unit unit)
        {
            _order.Remove(unit);
            _blight.Remove(unit);
        }

        public Unit NearestEnemy(Unit from, float range)
        {
            var enemies = Enemies(from.Faction);
            var p = from.Position;
            var best = range * range;
            Unit found = null;
            for (var i = 0; i < enemies.Count; i++)
            {
                var d = enemies[i].Position - p;
                d.y = 0f;
                var sq = d.sqrMagnitude;
                if (sq < best)
                {
                    best = sq;
                    found = enemies[i];
                }
            }
            return found;
        }

        public bool TrySpawnUndead(Vector3 position, Quaternion rotation, float riseTime)
        {
            if (_state != SliceState.Playing || _blight.Count >= _tuning.MaxAlive)
            {
                return false;
            }
            var unit = _free.Count > 0 ? _free.Pop() : OldestCorpse();
            if (unit == null)
            {
                return false;
            }
            unit.Spawn(_unitRoot, position, rotation, riseTime);
            if (riseTime > 0f && _fx != null)
            {
                _fx.Rise(position);
            }
            if (riseTime > 0f && _sound != null)
            {
                _sound.Rise(position);
            }
            return true;
        }

        public void OnSunk(Unit unit)
        {
            if (unit.Faction != Faction.Blight)
            {
                return;
            }
            _free.Push(unit);
            while (_corpses.Count > 0 && !IsCorpse(_corpses.Peek()))
            {
                _corpses.Dequeue();
            }
        }

        private Unit OldestCorpse()
        {
            while (_corpses.Count > 0)
            {
                var unit = _corpses.Dequeue();
                if (IsCorpse(unit))
                {
                    return unit;
                }
            }
            return null;
        }

        private static bool IsCorpse(Unit unit)
        {
            return unit.IsDead && unit.gameObject.activeSelf;
        }

        public void ResolveMelee(Unit attacker, Vector3 aim)
        {
            var origin = attacker.Position;
            var range = attacker.SwingRange;
            var cosHalf = Mathf.Cos(attacker.SwingArc * 0.5f * Mathf.Deg2Rad);
            var heavy = attacker.SwingHeavy;
            var hits = 0;
            if (_sound != null && attacker.Faction == Faction.Blight)
            {
                _sound.Strike(attacker);
            }
            var enemies = Enemies(attacker.Faction);
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }
                var enemy = enemies[i];
                var target = enemy.Position;
                if (InReach(origin, aim, target, range + 0.4f, cosHalf) && enemy.TakeHit(attacker.SwingDamage, origin, attacker.SwingKnockback, attacker.SwingStagger))
                {
                    hits++;
                    if (_fx != null)
                    {
                        var away = target - origin;
                        away.y = 0f;
                        var direction = away.sqrMagnitude > 0.0001f ? away.normalized : aim;
                        _fx.Hit(target + Vector3.up * _tuning.HitHeight - direction * _tuning.HitInset, direction, enemy.Faction == Faction.Blight ? HitKind.Flesh : HitKind.Armor, heavy);
                    }
                    if (_sound != null)
                    {
                        _sound.Hit(target, attacker, enemy, heavy);
                    }
                }
            }
            if (attacker == _hero && _mouth.IsOpen && InReach(origin, aim, _mouth.Position, range + _mouth.Radius, Mathf.Min(cosHalf, 0.2f)))
            {
                _mouth.TakeHit(attacker.SwingDamage);
                hits++;
                if (_fx != null)
                {
                    var toHero = origin - _mouth.Position;
                    toHero.y = 0f;
                    var outward = toHero.sqrMagnitude > 0.0001f ? toHero.normalized : -aim;
                    _fx.MouthHit(_mouth.Position + outward * (_mouth.Radius * _tuning.MouthHitRadius) + Vector3.up * _tuning.MouthHitHeight, -outward);
                }
                if (_sound != null)
                {
                    _sound.MouthHit(_mouth.Position);
                }
            }
            if (hits > 0 && attacker == _hero)
            {
                _hitStopUntil = Time.unscaledTime + attacker.SwingHitStop;
                _camera.Shake(attacker.SwingShake);
            }
        }

        public void OnDash(Unit unit, Vector3 direction)
        {
            if (_fx != null)
            {
                _fx.Dash(unit.Position, direction);
            }
            if (_sound != null)
            {
                _sound.Dash(unit);
            }
        }

        public void OnSwing(Unit unit)
        {
            if (_sound != null)
            {
                _sound.Swing(unit);
            }
        }

        public static bool InReach(Vector3 origin, Vector3 aim, Vector3 target, float range, float cosHalf)
        {
            var d = target - origin;
            d.y = 0f;
            var sq = d.sqrMagnitude;
            if (sq > range * range)
            {
                return false;
            }
            if (sq < 0.36f)
            {
                return true;
            }
            return Vector3.Dot(aim, d / Mathf.Sqrt(sq)) >= cosHalf;
        }

        public void OnHurt(Unit unit)
        {
            if (unit == _hero)
            {
                _camera.Shake(_tuning.ShakeOnHurt);
                _hitStopUntil = Mathf.Max(_hitStopUntil, Time.unscaledTime + _tuning.HurtHitStop);
            }
        }

        public void OnDeath(Unit unit)
        {
            Unregister(unit);
            if (_fx != null)
            {
                _fx.Death(unit.Position);
            }
            if (_sound != null)
            {
                _sound.Death(unit);
            }
            if (unit.Faction == Faction.Blight)
            {
                _corpses.Enqueue(unit);
                _kills++;
                _hero.Heal(_tuning.HealPerKill);
            }
            if (unit == _hero && _state == SliceState.Playing)
            {
                _state = SliceState.Lost;
                _camera.Shake(_tuning.ShakeOnDeath);
                _hud.ShowLost();
            }
        }

        public void OnMouthClosed()
        {
            if (_state != SliceState.Playing)
            {
                return;
            }
            _state = SliceState.Won;
            for (var i = _blight.Count - 1; i >= 0; i--)
            {
                if (i < _blight.Count)
                {
                    _blight[i].Die();
                }
            }
            _dawnStart = Time.time;
            _camera.Shake(_tuning.ShakeOnWin);
            if (_fx != null)
            {
                _fx.MouthClosed(_mouth.Position, _mouth.Radius);
            }
            if (_sound != null)
            {
                _sound.MouthClosed(_mouth.Position);
            }
            _hud.ShowWon();
        }

        private void ApplyLight(float t)
        {
            var k = _tuning;
            if (_sun != null)
            {
                _sun.color = Color.Lerp(k.NightSunColor, k.DawnSunColor, t);
                _sun.intensity = Mathf.Lerp(k.NightSunIntensity, k.DawnSunIntensity, t);
                _sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(k.NightSunEuler), Quaternion.Euler(k.DawnSunEuler), t);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(k.NightSky, k.DawnSky, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(k.NightEquator, k.DawnEquator, t);
            RenderSettings.ambientGroundColor = Color.Lerp(k.NightGround, k.DawnGround, t);
            var fog = Color.Lerp(k.NightFog, k.DawnFog, t);
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = Mathf.Lerp(k.NightFogDensity, k.DawnFogDensity, t);
            if (_view != null)
            {
                _view.backgroundColor = fog;
            }
        }
    }
}