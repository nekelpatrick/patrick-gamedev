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
        [SerializeField] private Unit _skeletonPrefab;
        [SerializeField] private Transform _poolRoot;
        [SerializeField] private Transform _unitRoot;
        [SerializeField] private FollowCamera _camera;
        [SerializeField] private SliceHud _hud;
        [SerializeField] private Light _sun;
        [SerializeField] private Color _nightSunColor = new Color(0.62f, 0.7f, 0.95f);
        [SerializeField] private float _nightSunIntensity = 0.95f;
        [SerializeField] private Vector3 _nightSunEuler = new Vector3(52f, -35f, 0f);
        [SerializeField] private Color _dawnSunColor = new Color(1f, 0.78f, 0.55f);
        [SerializeField] private float _dawnSunIntensity = 1.35f;
        [SerializeField] private Vector3 _dawnSunEuler = new Vector3(24f, -60f, 0f);
        [SerializeField] private Color _nightSky = new Color(0.2f, 0.23f, 0.31f);
        [SerializeField] private Color _nightEquator = new Color(0.13f, 0.13f, 0.16f);
        [SerializeField] private Color _nightGround = new Color(0.05f, 0.05f, 0.05f);
        [SerializeField] private Color _dawnSky = new Color(0.42f, 0.46f, 0.55f);
        [SerializeField] private Color _dawnEquator = new Color(0.36f, 0.31f, 0.27f);
        [SerializeField] private Color _dawnGround = new Color(0.12f, 0.1f, 0.08f);
        [SerializeField] private Color _nightFog = new Color(0.05f, 0.055f, 0.07f);
        [SerializeField] private Color _dawnFog = new Color(0.45f, 0.42f, 0.4f);
        [SerializeField] private float _nightFogDensity = 0.02f;
        [SerializeField] private float _dawnFogDensity = 0.008f;

        private readonly List<Unit> _order = new List<Unit>(16);
        private readonly List<Unit> _blight = new List<Unit>(48);
        private readonly List<Unit> _pool = new List<Unit>(48);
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
            for (var i = 0; i < _tuning.PoolSize; i++)
            {
                _pool.Add(Instantiate(_skeletonPrefab, _poolRoot));
            }
            var found = FindObjectsByType<Unit>(FindObjectsSortMode.None);
            for (var i = 0; i < found.Length; i++)
            {
                Register(found[i]);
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
            Time.timeScale = Time.unscaledTime < _hitStopUntil ? 0.06f : 1f;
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

        public bool TrySpawnSkeleton(Vector3 position, Quaternion rotation, float riseTime)
        {
            if (_state != SliceState.Playing || _blight.Count >= _tuning.MaxAlive)
            {
                return false;
            }
            for (var i = 0; i < _pool.Count; i++)
            {
                var unit = _pool[i];
                if (!unit.gameObject.activeInHierarchy)
                {
                    unit.Spawn(_unitRoot, position, rotation, riseTime);
                    return true;
                }
            }
            return false;
        }

        public void ResolveMelee(Unit attacker, Vector3 aim)
        {
            var stats = attacker.Stats;
            var origin = attacker.Position;
            var cosHalf = Mathf.Cos(stats.Arc * 0.5f * Mathf.Deg2Rad);
            var hits = 0;
            var enemies = Enemies(attacker.Faction);
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }
                var enemy = enemies[i];
                if (InReach(origin, aim, enemy.Position, stats.Range + 0.4f, cosHalf))
                {
                    enemy.TakeHit(stats.Damage, origin, stats.Knockback);
                    hits++;
                }
            }
            if (attacker == _hero && _mouth.IsOpen && InReach(origin, aim, _mouth.Position, stats.Range + _mouth.Radius, Mathf.Min(cosHalf, 0.2f)))
            {
                _mouth.TakeHit(stats.Damage);
                hits++;
            }
            if (hits > 0 && attacker == _hero)
            {
                _hitStopUntil = Time.unscaledTime + _tuning.HitStop;
                _camera.Shake(_tuning.ShakeOnHit);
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
            }
        }

        public void OnDeath(Unit unit)
        {
            Unregister(unit);
            if (unit.Faction == Faction.Blight)
            {
                _kills++;
                _hero.Heal(_tuning.HealPerKill);
            }
            if (unit == _hero && _state == SliceState.Playing)
            {
                _state = SliceState.Lost;
                _camera.Shake(0.6f);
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
            _camera.Shake(0.8f);
            _hud.ShowWon();
        }

        private void ApplyLight(float t)
        {
            if (_sun != null)
            {
                _sun.color = Color.Lerp(_nightSunColor, _dawnSunColor, t);
                _sun.intensity = Mathf.Lerp(_nightSunIntensity, _dawnSunIntensity, t);
                _sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(_nightSunEuler), Quaternion.Euler(_dawnSunEuler), t);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(_nightSky, _dawnSky, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(_nightEquator, _dawnEquator, t);
            RenderSettings.ambientGroundColor = Color.Lerp(_nightGround, _dawnGround, t);
            var fog = Color.Lerp(_nightFog, _dawnFog, t);
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = Mathf.Lerp(_nightFogDensity, _dawnFogDensity, t);
            if (_view != null)
            {
                _view.backgroundColor = fog;
            }
        }
    }
}