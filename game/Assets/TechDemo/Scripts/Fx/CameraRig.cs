using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TechDemo
{
    public sealed class CameraRig : MonoBehaviour
    {
        private const float MaxStep = 0.1f;
        private const float MarginDistance = 27f;

        private static float _sessionDistance = -1f;

        [SerializeField] private float _fieldOfView = 28f;
        [SerializeField] private float _nearClip = 0.5f;
        [SerializeField] private float _farClip = 250f;
        [SerializeField] private float _pitch = 40f;
        [SerializeField] private float _distance = 14f;
        [SerializeField] private float _nearDistance = 10f;
        [SerializeField] private float _farDistance = 28f;
        [SerializeField] private float _wheelStep = 0.12f;
        [SerializeField] private float _targetHeight = 0.9f;
        [SerializeField] private float _followFrequency = 5f;
        [SerializeField] private float _zoomFrequency = 2.2f;
        [SerializeField] private float _moveLead = 1.5f;
        [SerializeField] private float _aimLead = 1.1f;
        [SerializeField] private float _maxLead = 2f;
        [SerializeField] private float _leadSharpness = 2.4f;
        [SerializeField] private float _kickFrequency = 16f;
        [SerializeField] private float _maxKick = 0.8f;
        [SerializeField] private float _shakeOffset = 0.28f;
        [SerializeField] private float _shakeAngle = 1.1f;
        [SerializeField] private float _shakeFrequency = 17f;
        [SerializeField] private float _shakeDecay = 2.2f;
        [SerializeField] private float _snapDistance = 25f;
        [SerializeField] private bool _clampToPlayArea = true;
        [SerializeField] private float _sideMargin = 8f;
        [SerializeField] private float _southMargin = 5f;
        [SerializeField] private float _northMargin = 9f;
        [SerializeField] private float _armyPull = 0.18f;
        [SerializeField] private float _armyPullFrom = 3f;
        [SerializeField] private float _armyPullSpan = 13f;
        [SerializeField] private float _revealPull = 0.6f;
        [SerializeField] private float _revealMaxSide = 9f;
        [SerializeField] private float _revealMaxNorth = 5f;
        [SerializeField] private float _revealMaxSouth = 8f;
        [SerializeField] private float _revealDistance = 26f;
        [SerializeField] private float _revealIn = 0.8f;
        [SerializeField] private float _revealOut = 1.1f;
        [SerializeField] private float _lingerPull = 0.5f;
        [SerializeField] private float _lingerDistance = 10f;
        [SerializeField] private float _lingerBreak = 4f;
        [SerializeField] private float _stillDistance = 19f;
        [SerializeField] private float _stillHeight = 0.6f;

        private DemoContext _context;
        private Transform _cameraTransform;
        private Transform _target;
        private TraumaShake _shake;
        private Vector3 _focus;
        private Vector3 _focusVelocity;
        private Vector3 _lead;
        private Vector2 _leadGoal;
        private Vector3 _kick;
        private Vector3 _kickVelocity;
        private float _currentDistance;
        private float _distanceVelocity;
        private Vector3 _revealPoint;
        private float _revealStart = -1f;
        private float _revealSeconds;
        private float _reveal;
        private float _revealPullNow;
        private float _revealDistanceNow;
        private float _revealFadeIn;
        private float _revealFadeOut;
        private bool _lingering;
        private Vector3 _lingerFrom;
        private bool _explicitTarget;
        private bool _built;
        private bool _still;

        public Camera Camera { get; private set; }

        public Vector3 FocusPoint => _focus;

        public Transform Target => _target;

        public bool Still => _still;

        public bool Lingering => _revealStart >= 0f && _lingering;

        public float LingerWeight => _lingering ? _reveal : 0f;

        public Vector3 LingerPoint => _revealPoint;

        public float Distance => _currentDistance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            _sessionDistance = -1f;
        }

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }

            _context = context;
            var camera = UnityEngine.Camera.main;
            if (camera == null)
            {
                var host = new GameObject("Main Camera");
                host.tag = "MainCamera";
                camera = host.AddComponent<Camera>();
            }

            Camera = camera;
            _cameraTransform = camera.transform;
            _cameraTransform.SetParent(transform, false);
            camera.orthographic = false;
            camera.fieldOfView = _fieldOfView;
            camera.nearClipPlane = _nearClip;
            camera.farClipPlane = _farClip;
            camera.allowHDR = true;
            camera.allowMSAA = false;
            var data = camera.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.SetRenderer(DemoPaths.Renderer3DIndex);
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.requiresDepthTexture = true;
                data.renderShadows = true;
                data.dithering = true;
            }

            if (FindAnyObjectByType<AudioListener>() == null)
            {
                camera.gameObject.AddComponent<AudioListener>();
            }

            _shake = new TraumaShake(7.3f, _shakeOffset, _shakeAngle, _shakeFrequency, _shakeDecay);
            var flags = FilmFlags.Current;
            if (flags.HasZoom)
            {
                _sessionDistance = Mathf.Lerp(_nearDistance, _farDistance, flags.Zoom);
            }

            _currentDistance = SessionDistance();
            _focus = new Vector3(0f, _targetHeight, 0f);
            if (flags.Still)
            {
                _still = true;
                _focus = WorldLayout.MouthPosition(flags.FocusRegion) + Vector3.up * _stillHeight;
                _currentDistance = _stillDistance;
            }

            _built = true;
            Pose(0f, false);
        }

        public void Follow(Transform target)
        {
            _explicitTarget = target != null;
            Track(target);
        }

        public void Steer(Vector2 move, Vector2 aim, float wheelSteps)
        {
            var scale = SessionDistance() / Mathf.Max(1f, _distance);
            _leadGoal = CameraMath.Lead(move, aim, _moveLead * scale, _aimLead * scale, _maxLead * scale);
            if (wheelSteps != 0f && !_still)
            {
                _sessionDistance = CameraMath.Zoomed(SessionDistance(), wheelSteps, _wheelStep, _nearDistance, _farDistance);
            }
        }

        public void AddTrauma(float amount)
        {
            if (_shake != null && amount > 0f && !_still)
            {
                _shake.Add(amount);
            }
        }

        public void Kick(Vector3 direction, float amount)
        {
            direction.y = 0f;
            if (_still || amount <= 0f || direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            var peak = Mathf.Min(amount, _maxKick);
            _kickVelocity += direction.normalized * FxSpring.ImpulseForPeak(peak, _kickFrequency);
            var limit = FxSpring.ImpulseForPeak(_maxKick, _kickFrequency);
            if (_kickVelocity.sqrMagnitude > limit * limit)
            {
                _kickVelocity = _kickVelocity.normalized * limit;
            }
        }

        private float SessionDistance()
        {
            return _sessionDistance > 0f ? Mathf.Min(_sessionDistance, _farDistance) : _distance;
        }

        private void LateUpdate()
        {
            if (!_built)
            {
                return;
            }

            if (_still)
            {
                Pose(Time.unscaledTime, true);
                return;
            }

            var game = _context != null ? _context.Game : null;
            if (!_explicitTarget && game != null)
            {
                var commander = game.Commander;
                if (commander != _target)
                {
                    Track(commander);
                }
            }

            var step = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            if (_lingering && _target != null)
            {
                BreakLinger(_target.position);
            }
            _reveal = RevealWeight();
            if (_target != null)
            {
                var goalLead = new Vector3(_leadGoal.x, 0f, _leadGoal.y);
                _lead = Vector3.Lerp(_lead, goalLead, 1f - Mathf.Exp(-_leadSharpness * step));
                var goal = Goal();
                if ((goal - _focus).sqrMagnitude > _snapDistance * _snapDistance)
                {
                    Snap();
                }
                else
                {
                    FxSpring.Step(ref _focus, ref _focusVelocity, goal, _followFrequency, step);
                }
            }

            var allies = game != null ? game.AliveAllies : 0;
            var normalDistance = SessionDistance() * (1f + CameraMath.ArmyPull(allies, _armyPullFrom, _armyPullSpan, _armyPull));
            var distanceGoal = _lingering ? Mathf.Lerp(normalDistance, Mathf.Min(normalDistance, _lingerDistance), _reveal) : Mathf.Lerp(normalDistance, Mathf.Max(normalDistance, _revealDistanceNow), _reveal);
            FxSpring.Step(ref _currentDistance, ref _distanceVelocity, distanceGoal, _zoomFrequency, step);
            FxSpring.Step(ref _kick, ref _kickVelocity, Vector3.zero, _kickFrequency, step);
            _shake.Tick(step);
            Pose(Time.unscaledTime, true);
        }

        private void Track(Transform target)
        {
            var first = _target == null;
            _target = target;
            if (target == null || _still)
            {
                return;
            }

            if (first || (Goal() - _focus).sqrMagnitude > _snapDistance * _snapDistance)
            {
                Snap();
            }
        }

        private void Snap()
        {
            _lead = Vector3.zero;
            _focus = Goal();
            _focusVelocity = Vector3.zero;
            _kick = Vector3.zero;
            _kickVelocity = Vector3.zero;
            if (_built)
            {
                Pose(Time.unscaledTime, true);
            }
        }

        private Vector3 Goal()
        {
            if (_target == null)
            {
                return _focus;
            }

            var goal = _target.position + Vector3.up * _targetHeight + _lead;
            if (_reveal > 0f && _lingering)
            {
                goal = LingerMath.Toward(goal, _revealPoint, _revealPullNow, _reveal);
            }
            else if (_reveal > 0f)
            {
                var shift = _revealPoint - goal;
                shift.y = 0f;
                shift *= _revealPullNow;
                shift.x = Mathf.Clamp(shift.x, -_revealMaxSide, _revealMaxSide);
                shift.z = Mathf.Clamp(shift.z, -_revealMaxSouth, _revealMaxNorth);
                goal += shift * _reveal;
            }

            return Clamp(goal);
        }

        private float RevealWeight()
        {
            if (_revealStart < 0f)
            {
                return 0f;
            }

            var t = Time.unscaledTime - _revealStart;
            if (t >= _revealSeconds)
            {
                _revealStart = -1f;
                _lingering = false;
                return 0f;
            }

            var rising = t < _revealFadeIn ? t / _revealFadeIn : 1f;
            var left = _revealSeconds - t;
            var falling = left < _revealFadeOut ? left / _revealFadeOut : 1f;
            return Ease(Mathf.Min(rising, falling));
        }

        private void BreakLinger(Vector3 commander)
        {
            if (_revealStart < 0f)
            {
                return;
            }

            if (!LingerMath.Breaks(commander, _lingerFrom, _lingerBreak))
            {
                return;
            }

            _revealSeconds = LingerMath.CutSeconds(Time.unscaledTime - _revealStart, _revealSeconds, _revealFadeIn, _revealFadeOut);
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private Vector3 Clamp(Vector3 point)
        {
            if (!_clampToPlayArea || _context == null)
            {
                return point;
            }

            var share = Mathf.Clamp(_currentDistance / MarginDistance, 0.35f, 1.4f);
            var area = _context.PlayArea;
            var min = area.min;
            var max = area.max;
            var minX = min.x + _sideMargin * share;
            var maxX = max.x - _sideMargin * share;
            var minZ = min.z + _southMargin * share;
            var maxZ = max.z - _northMargin * share;
            if (minX > maxX)
            {
                minX = area.center.x;
                maxX = minX;
            }

            if (minZ > maxZ)
            {
                minZ = area.center.z;
                maxZ = minZ;
            }

            point.x = Mathf.Clamp(point.x, minX, maxX);
            point.z = Mathf.Clamp(point.z, minZ, maxZ);
            return point;
        }

        private void Pose(float time, bool focus)
        {
            var rotation = Quaternion.Euler(_pitch, 0f, 0f);
            var forward = rotation * Vector3.forward;
            var shaking = _shake != null && !_still;
            var shake = shaking ? _shake.Offset(time) : Vector2.zero;
            var roll = shaking ? _shake.Angle(time) : 0f;
            var center = _focus + _kick;
            var position = center - forward * _currentDistance + rotation * new Vector3(shake.x, shake.y, 0f);
            _cameraTransform.SetPositionAndRotation(position, rotation * Quaternion.Euler(0f, 0f, roll));
            if (focus && _context != null && _context.Lighting != null)
            {
                _context.Lighting.SetFocusDistance(Vector3.Distance(position, center));
            }
        }

        public void Reveal(Vector3 point, float seconds)
        {
            if (_still || seconds <= 0f)
            {
                return;
            }

            Hold(point, seconds, _revealPull, _revealDistance, false);
        }

        public void Linger(Vector3 point, float seconds)
        {
            if (_still || seconds <= 0f)
            {
                return;
            }

            _lingerFrom = _target != null ? _target.position : point;
            Hold(point, seconds, _lingerPull, 0f, true);
        }

        private void Hold(Vector3 point, float seconds, float pull, float distance, bool linger)
        {
            _revealPoint = point;
            _revealPullNow = pull;
            _revealDistanceNow = distance;
            _lingering = linger;
            _revealSeconds = Mathf.Max(0.5f, seconds);
            _revealFadeIn = Mathf.Min(_revealIn, _revealSeconds * 0.35f);
            _revealFadeOut = Mathf.Min(_revealOut, _revealSeconds * 0.4f);
            _revealStart = Time.unscaledTime;
        }
    }
}
