using UnityEngine;

namespace TechDemo
{
    internal sealed class CocoonSurvivor : MonoBehaviour
    {
        [SerializeField] private int _region = 1;
        [SerializeField] private Vector2[] _offsets = { new Vector2(-6.5f, -0.5f), new Vector2(-5.2f, -4.6f), new Vector2(0.5f, -7.2f), new Vector2(3.8f, -6.4f), new Vector2(-6.8f, 1.6f), new Vector2(-7.4f, -2.6f), new Vector2(-3.2f, -6.2f), new Vector2(5.6f, -2.4f), new Vector2(6.8f, 1.2f), new Vector2(-6f, 4.2f) };
        [SerializeField] private float _clearance = 1.1f;
        [SerializeField] private float _viewDepth = 6f;
        [SerializeField] private float _viewSide = 1.8f;
        [SerializeField] private float _freedFreeze = 0.08f;
        [SerializeField] private float _freedAsh = 1.4f;
        [SerializeField] private float _freedBell = 0.4f;
        [SerializeField] private float _health = 160f;
        [SerializeField] private float _hitRadius = 0.8f;
        [SerializeField] private float _burnDamage = 30f;
        [SerializeField] private float _splitSeconds = 0.8f;
        [SerializeField] private float _kneelSeconds = 2.6f;
        [SerializeField] private float _riseSeconds = 2.2f;
        [SerializeField] private float _restSeconds = 4f;
        [SerializeField] private float _walkSpeed = 2.3f;
        [SerializeField] private float _walkRadius = 0.35f;
        [SerializeField] private float _arriveRadius = 1.2f;
        [SerializeField] private Vector2 _campSpot = new Vector2(3f, 2.5f);
        [SerializeField] private Vector2 _leaveSpot = new Vector2(3f, -9f);
        [SerializeField] private Color _freedTint = new Color(1.16f, 1.13f, 1.06f);
        [SerializeField] private float _scorchRadius = 1.3f;
        [SerializeField] private float _crumbleScale = 1.1f;
        [SerializeField] private float _lingerTail = 1.1f;
        [SerializeField] private float _clearDepth = 3.5f;
        [SerializeField] private float _clearHalfWidth = 1.1f;
        [SerializeField] private float _clearRadius = 2.8f;
        [SerializeField] private float _clearDegrees = 64f;
        [SerializeField] private float _shoveSettled = 1f;
        [SerializeField] private float _robedClear = 6.2f;
        [SerializeField] private Color _rimColor = new Color(0.74f, 0.82f, 0.94f);
        [SerializeField] private float _rimIntensity = 2.2f;
        [SerializeField] private float _rimRange = 3.4f;
        [SerializeField] private float _rimHeight = 2.3f;
        [SerializeField] private float _rimFront = 1.3f;
        [SerializeField] private float _rimFade = 1.5f;
        [SerializeField] private int _seed = 2311;

        private DemoContext _context;
        private Roster _roster;
        private Combat _combat;
        private GameHud _hud;
        private Unit _hero;
        private SurvivorRescue _rescue;
        private SurvivorCocoon _cocoon;
        private CardActor _man;
        private Transform _manTransform;
        private Light _rim;
        private Transform _rimTransform;
        private Vector2 _position;
        private Vector2 _heading;
        private SurvivorStage _shown = SurvivorStage.Held;

        public int Region => _region;

        public SurvivorStage Stage => _rescue != null ? _rescue.Stage : SurvivorStage.Gone;

        public bool Held => _rescue != null && _rescue.Held;

        public bool Releasing => _rescue != null && _rescue.Releasing;

        public float FreedAt { get; private set; } = -1f;

        public bool Burned => _rescue != null && _rescue.Burned;

        public Vector2 CocoonCenter => _rescue != null ? _rescue.Center : Vector2.zero;

        public float HitRadius => _rescue != null ? _rescue.HitRadius : 0f;

        public Vector2 ManPosition => _position;

        public CardActor Man => _man;

        public bool InView { get; private set; }

        public bool Lingered { get; private set; }

        public Light Rim => _rim;

        public SurvivorCocoon Cocoon => _cocoon;

        public void Setup(DemoContext context, Roster roster, Combat combat, GameHud hud, Transform parent, Unit hero, bool cleansed)
        {
            _context = context;
            _roster = roster;
            _combat = combat;
            _hud = hud;
            _hero = hero;
            if (cleansed || !FindSpot(out var spot))
            {
                return;
            }
            _rescue = new SurvivorRescue(spot, _health, _hitRadius, _splitSeconds, _kneelSeconds, _riseSeconds, _restSeconds);
            _position = spot;
            var foot = World(spot);
            _man = CardFactory.Create(UnitKind.Sobrevivente, foot, parent, context);
            _man.name = "Survivor";
            _man.Fearless = true;
            _manTransform = _man.transform;
            _man.Face(Vector3.right);
            _man.WarmTint(_freedTint);
            _man.SetBound(1f);
            _cocoon = SurvivorCocoon.Create(parent, foot, _man.Height, _seed);
            var rim = new GameObject("Survivor Rim");
            rim.transform.SetParent(parent, false);
            _rimTransform = rim.transform;
            _rim = rim.AddComponent<Light>();
            _rim.type = LightType.Point;
            _rim.color = _rimColor;
            _rim.range = _rimRange;
            _rim.intensity = _rimIntensity;
            _rim.shadows = LightShadows.None;
            PlaceRim();
        }

        public int Strike(Vector2 origin, Vector2 facing, float reach, float arc, float damage)
        {
            if (_rescue == null || !_rescue.Strike(origin, facing, reach, arc, damage))
            {
                return 0;
            }
            var center = _rescue.Center;
            var toward = center - origin;
            var at = new Vector3(center.x, 0.9f, center.y) - new Vector3(toward.x, 0f, toward.y).normalized * (_rescue.HitRadius * 0.7f);
            _combat.Effect(VfxKind.Dust, at, new Vector3(facing.x, 0.6f, facing.y), 0.7f);
            _combat.Sound(SfxKind.HitFlesh, at, 0.8f, 0.05f);
            Wounded(origin);
            return 1;
        }

        public void Burn(Vector2 point, float radius)
        {
            if (_rescue == null || !_rescue.Burn(point, radius, _burnDamage))
            {
                return;
            }
            var center = _rescue.Center;
            _combat.Effect(VfxKind.Embers, new Vector3(center.x, 0.7f, center.y), Vector3.up, 0.8f);
            Wounded(point);
        }

        public bool Release()
        {
            if (_rescue == null || !_rescue.Release())
            {
                return false;
            }
            Freed(false);
            return true;
        }

        public bool NearHeld(Vector2 position, float radius, out Vector2 center)
        {
            center = position;
            if (!Held)
            {
                return false;
            }
            center = _rescue.Center;
            var reach = radius + _rescue.HitRadius;
            return (center - position).sqrMagnitude <= reach * reach;
        }

        public void Tick(float deltaTime, bool cleansed)
        {
            if (_rescue == null)
            {
                return;
            }
            if (cleansed && _rescue.Held)
            {
                Release();
            }
            if (_cocoon != null)
            {
                _cocoon.Tick(deltaTime);
            }
            _rescue.Tick(deltaTime);
            var stage = _rescue.Stage;
            if (stage != _shown)
            {
                Enter(stage);
            }
            if (Lingered)
            {
                if (_hud != null)
                {
                    _hud.HoldBanner(GameText.SurvivorFreed, _rescue.Releasing);
                }
                if (_rescue.Releasing)
                {
                    ClearTheLine(_rescue.Center);
                    ClearTheRobed(_rescue.Center);
                }
            }
            TickRim(stage, deltaTime);
            if (_man == null)
            {
                return;
            }
            _man.SetKneel(_rescue.Kneel);
            _man.SetBound(_rescue.Held ? 1f : 0f);
            _man.SetRelease(_rescue.Release01);
            switch (stage)
            {
                case SurvivorStage.Walking:
                    if (Walk(Camp(), deltaTime))
                    {
                        _rescue.Arrive();
                    }
                    break;
                case SurvivorStage.Leaving:
                    if (Walk(Leave(), deltaTime))
                    {
                        _rescue.Depart();
                    }
                    break;
                default:
                    _man.SetMotion(Vector3.zero, _walkSpeed);
                    break;
            }
        }

        private void Wounded(Vector2 from)
        {
            if (_rescue.Held)
            {
                if (_cocoon != null)
                {
                    _cocoon.Flinch(World(from), _rescue.Health01);
                }
                return;
            }
            Freed(true);
        }

        private void Freed(bool linger)
        {
            var center = _rescue.Center;
            var foot = World(center);
            FreedAt = Time.realtimeSinceStartup;
            Debug.Log("CocoonSurvivor: freed at " + FreedAt.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " s since start, " + (linger ? "by the commander" : "by the cleanse") + ".");
            Lingered = linger;
            if (linger && _context.CameraRig != null)
            {
                _context.CameraRig.Linger(foot + Vector3.up * 0.6f, _rescue.ReleaseSeconds + _lingerTail);
            }
            if (linger)
            {
                ClearTheLine(center);
                ClearTheRobed(center);
            }
            if (_cocoon != null)
            {
                _cocoon.Split(_splitSeconds);
            }
            var middle = foot + Vector3.up * 0.9f;
            _combat.Effect(VfxKind.ThornCrumble, middle, Vector3.up, _crumbleScale);
            _combat.Effect(VfxKind.Dust, foot, Vector3.up, 1.2f);
            if (_rescue.Burned)
            {
                _combat.Effect(VfxKind.Embers, middle, Vector3.up, 1f);
            }
            _combat.Sound(SfxKind.Crumble, middle, 0.9f, 0.1f);
            _combat.Effect(VfxKind.Dust, middle, Vector3.up, _freedAsh);
            _combat.Sound(SfxKind.Bell, middle, _freedBell, 0.2f);
            if (_context.HitStop != null)
            {
                _context.HitStop.Freeze(_freedFreeze);
            }
            if (_context.Rust != null)
            {
                _context.Rust.Scorch(foot, _scorchRadius);
            }
            if (_hud != null)
            {
                _hud.Banner(GameText.SurvivorFreed, true);
            }
        }

        private void Enter(SurvivorStage stage)
        {
            _shown = stage;
            if (_man == null)
            {
                return;
            }
            switch (stage)
            {
                case SurvivorStage.Rising:
                    _combat.Sound(SfxKind.Rise, _manTransform.position, 0.5f, 0.1f);
                    break;
                case SurvivorStage.Walking:
                    _man.SetTint(_freedTint);
                    break;
                case SurvivorStage.Resting:
                    _man.SetMotion(Vector3.zero, _walkSpeed);
                    _man.Face(World(Flat(WorldLayout.Camp) - _position));
                    break;
                case SurvivorStage.Gone:
                    _man.SetKneel(0f);
                    CardFactory.Release(_man);
                    _man = null;
                    _manTransform = null;
                    break;
            }
        }

        private void ClearTheLine(Vector2 center)
        {
            if (_hero == null || !_hero.Alive || _hero.Knock.sqrMagnitude > _shoveSettled * _shoveSettled)
            {
                return;
            }
            if (!StageRing.Aside(center, ToCamera(), _hero.Position, _clearDepth, _clearHalfWidth, _clearRadius, _clearDegrees, out var spot))
            {
                return;
            }
            var offset = spot - _hero.Position;
            var distance = offset.magnitude;
            if (distance > 0.01f)
            {
                _hero.Knock += offset / distance * StageRing.ShoveSpeed(distance, Roster.GroundFriction);
            }
        }

        private void ClearTheRobed(Vector2 center)
        {
            if (_roster == null)
            {
                return;
            }
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (unit == null || !unit.Alive || !StageRing.Robed(unit.Kind) || unit.Knock.sqrMagnitude > _shoveSettled * _shoveSettled)
                {
                    continue;
                }
                var offset = unit.Position - center;
                var distance = offset.magnitude;
                if (distance >= _robedClear)
                {
                    continue;
                }
                var away = distance > 0.01f ? offset / distance : -ToCamera();
                unit.Knock += away * StageRing.ShoveSpeed(_robedClear - distance, Roster.GroundFriction);
            }
        }

        private void TickRim(SurvivorStage stage, float deltaTime)
        {
            if (_rim == null)
            {
                return;
            }
            var lit = stage != SurvivorStage.Resting && stage != SurvivorStage.Leaving && stage != SurvivorStage.Gone && _man != null;
            var target = lit ? _rimIntensity : 0f;
            _rim.intensity = Mathf.MoveTowards(_rim.intensity, target, deltaTime * _rimIntensity / Mathf.Max(0.05f, _rimFade));
            _rim.enabled = _rim.intensity > 0.001f;
            if (_rim.enabled)
            {
                PlaceRim();
            }
        }

        private void PlaceRim()
        {
            var toCamera = ToCamera();
            _rimTransform.position = World(_position) + new Vector3(toCamera.x, 0f, toCamera.y) * _rimFront + Vector3.up * _rimHeight;
        }

        private static Vector2 ToCamera()
        {
            var forward = CardView.Forward;
            var flat = new Vector2(-forward.x, -forward.z);
            return flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector2.down;
        }

        private bool Walk(Vector2 target, float deltaTime)
        {
            var offset = target - _position;
            var distance = offset.magnitude;
            if (distance <= _arriveRadius)
            {
                _man.SetMotion(Vector3.zero, _walkSpeed);
                return true;
            }
            var direction = _roster.Steer(_position, offset / distance, _walkRadius);
            _heading = Vector2.Lerp(_heading.sqrMagnitude > 0.0001f ? _heading : direction, direction, Mathf.Clamp01(deltaTime * 6f));
            var step = _heading.sqrMagnitude > 0.0001f ? _heading.normalized : direction;
            var next = _position + step * (_walkSpeed * deltaTime);
            _position = _roster.ClampSide(next, _position.y, _walkRadius);
            _manTransform.position = World(_position);
            var velocity = new Vector3(step.x, 0f, step.y) * _walkSpeed;
            _man.SetMotion(velocity, _walkSpeed);
            _man.Face(velocity);
            return false;
        }

        private bool FindSpot(out Vector2 spot)
        {
            var mouth = Flat(WorldLayout.MouthPosition(_region));
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < _offsets.Length; i++)
                {
                    spot = mouth + _offsets[i];
                    if (Clear(spot, pass == 0))
                    {
                        InView = pass == 0;
                        return true;
                    }
                }
            }
            spot = mouth;
            Debug.LogWarning("CocoonSurvivor: no clear spot near the mouth of region " + _region + ", so no villager is held there.");
            return false;
        }

        private bool Clear(Vector2 spot, bool view)
        {
            var mouth = Flat(WorldLayout.MouthPosition(_region));
            var mouthReach = WorldLayout.MouthRadius(_region) + _clearance + 0.6f;
            if ((spot - mouth).sqrMagnitude < mouthReach * mouthReach)
            {
                return false;
            }
            var arena = _context.Arena;
            var count = arena != null ? arena.ObstacleCount : 0;
            for (var i = 0; i < count; i++)
            {
                arena.GetObstacle(i, out var center, out var radius);
                if (radius <= 0f)
                {
                    continue;
                }
                var reach = radius + _clearance;
                var dx = center.x - spot.x;
                var dz = center.z - spot.y;
                if (dx * dx + dz * dz < reach * reach)
                {
                    return false;
                }
                if (view && SurvivorRescue.Hidden(center.x - spot.x, spot.y - center.z, radius, _viewDepth, _viewSide))
                {
                    return false;
                }
            }
            return true;
        }


        private Vector2 Camp()
        {
            return Flat(WorldLayout.Camp) + _campSpot;
        }

        private Vector2 Leave()
        {
            return Flat(WorldLayout.Camp) + _leaveSpot;
        }

        private static Vector2 Flat(Vector3 position)
        {
            return new Vector2(position.x, position.z);
        }

        private static Vector3 World(Vector2 position)
        {
            return new Vector3(position.x, 0f, position.y);
        }
    }
}
