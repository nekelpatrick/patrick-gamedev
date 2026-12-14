using PatrickGamedev.Core.Animation;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class CardActor : MonoBehaviour
    {
        private const float ReferenceHeight = 1.8f;
        private const float MinWidth = 0.03f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        [SerializeField] private float _tiltDegrees = 8f;
        [SerializeField] private float _foreshortening = 0.5f;
        [SerializeField] private float _breathAmount = 0.015f;
        [SerializeField] private float _idleSwayDegrees = 0.6f;
        [SerializeField] private float _strideLength = 0.55f;
        [SerializeField] private float _walkBob = 0.035f;
        [SerializeField] private float _runHop = 0.09f;
        [SerializeField] private float _swayDegrees = 2.5f;
        [SerializeField] private float _leanDegrees = 8f;
        [SerializeField] private float _footSquash = 0.06f;
        [SerializeField] private float _turnSeconds = 0.08f;
        [SerializeField] private float _turnSquash = 0.08f;
        [SerializeField] private float _windupSeconds = 0.08f;
        [SerializeField] private float _lungeSeconds = 0.06f;
        [SerializeField] private float _recoverSeconds = 0.2f;
        [SerializeField] private float _lungeDistance = 0.3f;
        [SerializeField] private float _windupLean = 7f;
        [SerializeField] private float _lungeLean = 11f;
        [SerializeField] private float _windupSquash = 0.07f;
        [SerializeField] private float _lungeStretch = 0.14f;
        [SerializeField] private float _flashSeconds = 0.08f;
        [SerializeField] private float _flashFadeSeconds = 0.05f;
        [SerializeField] private float _flashIntensity = 0.4f;
        [SerializeField] private float _flashBoost = 0.5f;
        [SerializeField] private float _darkFlash = 0.55f;
        [SerializeField] private Color _flashTint = new Color(1f, 0.82f, 0.62f, 1f);
        [SerializeField] private float _hitSquash = 0.14f;
        [SerializeField] private float _hitKnock = 0.16f;
        [SerializeField] private float _hitLeanDegrees = 9f;
        [SerializeField] private float _hitShake = 0.035f;
        [SerializeField] private float _hitRecoverSeconds = 0.3f;
        [SerializeField] private float _liftLeanDegrees = 24f;
        [SerializeField] private float _shadowOffset = 0.15f;
        [SerializeField] private float _shadowLeanDegrees = 18f;
        [SerializeField] private bool _receiveShadows = true;
        [SerializeField] private float _fallbackMaxSpeed = 4f;
        [SerializeField] private float _varietyValue = 0.08f;
        [SerializeField] private float _varietyWarmth = 0.05f;
        [SerializeField] private float _blobLift = 0.8f;
        [SerializeField] private float _blobHeight = 0.025f;
        [SerializeField] private float _shambleLurch = 0.06f;
        [SerializeField] private float _shambleDragDegrees = 5f;
        [SerializeField] private float _shambleIdleDegrees = 1.6f;
        [SerializeField] private Vector2 _twitchInterval = new Vector2(1.3f, 3.8f);
        [SerializeField] private float _twitchDegrees = 6f;
        [SerializeField] private float _twitchShift = 0.025f;
        [SerializeField] private Vector2 _staggerInterval = new Vector2(3f, 7f);
        [SerializeField] private float _staggerSeconds = 0.7f;
        [SerializeField] private float _staggerDegrees = 12f;
        [SerializeField] private float _staggerShift = 0.14f;
        [SerializeField] private float _fearScanSeconds = 0.25f;
        [SerializeField] private float _cowerSquash = 0.09f;
        [SerializeField] private float _cowerLeanDegrees = 7f;
        [SerializeField] private float _trembleShift = 0.012f;
        [SerializeField] private float _trembleDegrees = 0.9f;
        [SerializeField] private float _waryCrouch = 0.015f;
        [SerializeField] private Vector2 _glanceInterval = new Vector2(2.4f, 5.5f);
        [SerializeField] private Vector2 _glanceSeconds = new Vector2(0.7f, 1.4f);
        [SerializeField] private Vector2 _lieYawRange = new Vector2(10f, 55f);
        [SerializeField] private float _lieTwistDegrees = 6f;
        [SerializeField] private float _lieHeadLiftDegrees = 3f;
        [SerializeField] private float _lieHeight = 0.035f;
        [SerializeField] private float _patchWidth = 1.15f;
        [SerializeField] private float _patchLength = 1.08f;
        [SerializeField] private bool _lyingTwitch = true;
        [SerializeField] private Vector2 _lyingTwitchInterval = new Vector2(4f, 11f);
        [SerializeField] private float _lyingTwitchDegrees = 7f;
        [SerializeField] private float _riseSeconds = 1.9f;
        [SerializeField] private float _riseSitDegrees = 80f;
        [SerializeField] private float _riseJerkDegrees = 16f;
        [SerializeField] private float _riseTrembleDegrees = 1.4f;
        [SerializeField] private float _riseStaggerDegrees = 14f;
        [SerializeField] private float _riseStaggerShift = 0.16f;
        [SerializeField] private float _riseDustScale = 1f;
        [SerializeField] private float _walkStartSpeed = 0.45f;
        [SerializeField] private float _walkStopSpeed = 0.2f;
        [SerializeField] private float _walkCycleMeters = 2.4f;
        [SerializeField] private float _walkRateMin = 0.4f;
        [SerializeField] private float _walkRateMax = 5f;
        [SerializeField] private float _frameRateVariety = 0.06f;
        [SerializeField] private float _framedMotion = 0.25f;
        [SerializeField] private float _framedLean = 0.5f;
        [SerializeField] private float _framedAttackPose = 0.3f;
        [SerializeField] private float _strikeMinLead = 0.05f;
        [SerializeField] private Vector2 _strikeRecover = new Vector2(0.16f, 0.4f);
        [SerializeField] private float _strikeHoldSeconds = 0.08f;
        [SerializeField] private float _kneelSquash = 0.32f;
        [SerializeField] private float _kneelLean = 7f;
        [SerializeField] private float _boundDegrees = 4.5f;
        [SerializeField] private float _boundShift = 0.025f;
        [SerializeField] private float _boundSquash = 0.035f;

        private CardSystem _system;
        private ModelBody _model;
        private CardKindAssets _assets;
        private CardKindStyle _style;
        private CardKindTraits _traits;
        private Transform _root;
        private Transform _card;
        private Transform _torso;
        private Transform _shadow;
        private Transform _blob;
        private MeshFilter _cardFilter;
        private MeshFilter _torsoFilter;
        private MeshFilter _shadowFilter;
        private MeshFilter _blobFilter;
        private MeshRenderer _cardRenderer;
        private MeshRenderer _torsoRenderer;
        private MeshRenderer _shadowRenderer;
        private MeshRenderer _blobRenderer;
        private MeshFilter _outlineFilter;
        private MeshRenderer _outlineRenderer;
        private Material _outlineMaterial;
        private MaterialPropertyBlock _block;
        private CardClip _clip;
        private CardClip _loopClip;
        private int _cell = -1;
        private bool _loopFromStart;
        private float _clipClock;
        private float _clipPhase;
        private float _clipRate = 1f;
        private bool _walking;
        private float _strikeLead = -1f;
        private float _strikeRecoverSeconds;
        private Material _material;
        private Color _baseColor = Color.white;
        private Color _variety = Color.white;
        private Color _glow = Color.black;
        private bool _hasGlow;
        private bool _blockActive;
        private bool _blockDirty;
        private bool _built;
        private bool _dead;
        private bool _forcePose;
        private Quaternion _tilt = Quaternion.identity;
        private Quaternion _shadowLean = Quaternion.identity;
        private float _speed;
        private float _maxSpeed = 1f;
        private float _targetSpeed01;
        private float _speed01;
        private float _targetLean;
        private float _lean;
        private int _motionFrame = -100;
        private Vector3 _lastRoot;
        private Vector3 _moveDirection = Vector3.forward;
        private float _phase;
        private float _facing = 1f;
        private float _facingTarget = 1f;
        private bool _snapFacing;
        private float _breathPhase;
        private float _breathRate = 2.2f;
        private float _breathClock;
        private float _lift;
        private float _attackTime = -1f;
        private bool _attackFresh;
        private Vector3 _attackDirection = Vector3.right;
        private float _attackSide = 1f;
        private float _hitTime = -1f;
        private Vector3 _hitDirection = Vector3.right;
        private float _hitStrength = 1f;
        private float _hitSide = 1f;
        private float _flash;
        private float _flashTime = -1f;
        private float _flashShare = 1f;
        private bool _darkens;
        private Vector3 _poseOffset;
        private Quaternion _poseRotation = Quaternion.identity;
        private float _poseMirror = 1f;
        private float _dragSide = 1f;
        private float _twitchTime = -1f;
        private float _twitchWait;
        private float _twitchSide = 1f;
        private float _staggerTime = -1f;
        private float _staggerWait;
        private float _staggerSide = 1f;
        private float _fear;
        private float _fearTarget;
        private float _fearSide = 1f;
        private float _fearWait;
        private bool _facingThreat;
        private float _glanceTime = -1f;
        private float _glanceWait;
        private float _glanceLength = 1f;
        private bool _lying;
        private bool _rising;
        private bool _split;
        private bool _patch;
        private bool _hidden;
        private float _riseTime;
        private float _riseLength = 1.9f;
        private float _lieYaw;
        private float _lieTwist;
        private float _lieHeadLift;
        private float _lieMirror = 1f;
        private float _lieSide = 1f;
        private Vector3 _lieRoot;
        private float _kneel;
        private float _bound;
        private float _release = -1f;

        public UnitKind Kind { get; private set; }

        public bool Bound => _bound > 0.001f;

        public bool ShowsRelease => _release >= 0f && _assets != null && _assets.Release != null && ReferenceEquals(_clip, _assets.Release);

        public int ShownCell => _cell;

        public Vector3 PoseOffset => _poseOffset;

        public bool Fearless { get; set; }

        internal bool Pooled { get; set; }

        public float Height { get; private set; } = 1.8f;

        public bool IsDead => _dead;

        public float FlashShare => _flashShare;

        public bool IsLying => _lying;

        public bool IsRising => _rising;

        public int Facing => _model != null ? _model.Facing : (_facingTarget >= 0f ? 1 : -1);

        public Vector3 Center => _model != null ? _model.Center : (_lying ? LyingCenter() : transform.position + _poseOffset + Vector3.up * (Height * 0.5f));

        internal ModelBody Model => _model;

        internal Transform HeldProp => _model != null && !_model.Dead && _model.Shown ? _model.Rig.Prop : null;

        internal int SystemIndex { get; set; } = -1;

        internal bool Threatening => _built && !_dead && !_lying && _style.Rust;

        internal Vector3 LastRoot => _lastRoot;

        public void Setup(UnitKind kind, DemoContext context)
        {
            Kind = kind;
            _darkens = CardKindTraits.DarkFlash(kind);
            _system = CardSystem.Ensure(context);
            _assets = _system.Assets(kind);
            _style = _assets.Style;
            _traits = _assets.Traits;
            Height = _assets.Height;
            _root = transform;
            _tilt = Quaternion.Euler(_tiltDegrees, 0f, 0f);
            _shadowLean = Quaternion.Euler(_shadowLeanDegrees, 0f, 0f);
            _breathPhase = _system.NextRandom() * Mathf.PI * 2f;
            _breathRate = Mathf.PI * 2f / Mathf.Lerp(2.4f, 3.4f, _system.NextRandom());
            _variety = PickVariety();
            if (_assets.HasFrames)
            {
                _clipPhase = _system.NextRandom();
                _clipRate = 1f + (_system.NextRandom() * 2f - 1f) * _frameRateVariety;
            }
            EnsureParts();
            EnsureOutline();
            _cardFilter.sharedMesh = _assets.CardMesh;
            _torsoFilter.sharedMesh = _assets.UpperMesh;
            _shadowFilter.sharedMesh = _assets.CardMesh;
            _shadowRenderer.sharedMaterial = _assets.BaseMaterial;
            _blobFilter.sharedMesh = _system.BlobMesh;
            _blobRenderer.sharedMaterial = _system.BlobMaterial;
            _split = false;
            _patch = false;
            _built = true;
            var models = _system.Models;
            _model = models != null ? models.Attach(kind, transform, _model) : null;
            ResetForReuse();
            if (isActiveAndEnabled)
            {
                _system.Register(this);
            }
        }

        public void SetMotion(Vector3 velocity, float maxSpeed)
        {
            _motionFrame = Time.frameCount;
            if (_model != null)
            {
                _model.SetMotion(velocity, maxSpeed);
                return;
            }
            ApplyMotion(velocity, maxSpeed);
        }

        public void Face(Vector3 direction)
        {
            if (_model != null)
            {
                _model.Face(direction);
                return;
            }
            var right = CardView.Right;
            float screenX = direction.x * right.x + direction.z * right.z;
            float length = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
            if (length > 0.0001f && Mathf.Abs(screenX) > length * 0.1f)
            {
                _facingTarget = screenX > 0f ? 1f : -1f;
                if (_snapFacing)
                {
                    _facing = _facingTarget;
                }
            }
        }

        public void SetLift(float height)
        {
            _lift = height > 0f ? height : 0f;
            if (_model != null)
            {
                _model.SetLift(_lift);
            }
        }

        public void SetKneel(float amount)
        {
            _kneel = Mathf.Clamp01(amount);
            if (_model != null)
            {
                _model.SetKneel(_kneel);
            }
        }

        public void SetBound(float amount)
        {
            _bound = Mathf.Clamp01(amount);
            if (_model != null)
            {
                _model.SetBound(_bound);
            }
        }

        public void SetRelease(float progress)
        {
            if (_model != null)
            {
                _model.SetRelease(progress);
            }
            if (progress < 0f)
            {
                if (_release >= 0f)
                {
                    _loopFromStart = true;
                }
                _release = -1f;
                return;
            }
            _release = Mathf.Clamp01(progress);
        }

        public void PlayAttack(Vector3 direction)
        {
            PlayAttack(direction, -1f);
        }

        public void PlayAttack(Vector3 direction, float impactSeconds)
        {
            if (_dead || _lying || _rising)
            {
                return;
            }
            if (_model != null)
            {
                _model.PlayAttack(direction, impactSeconds);
                return;
            }
            var flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                flat = CardView.Right * _facingTarget;
            }
            flat.Normalize();
            _attackDirection = flat;
            var right = CardView.Right;
            float screenX = flat.x * right.x + flat.z * right.z;
            if (Mathf.Abs(screenX) > 0.1f)
            {
                _facingTarget = screenX > 0f ? 1f : -1f;
            }
            _attackSide = Mathf.Abs(screenX) > 0.2f ? (screenX > 0f ? 1f : -1f) : _facingTarget;
            _attackTime = 0f;
            _attackFresh = true;
            _strikeLead = -1f;
            var clip = _built && impactSeconds >= 0f ? _assets.Attack : null;
            if (clip != null)
            {
                _strikeLead = Mathf.Max(_strikeMinLead, impactSeconds);
                _strikeRecoverSeconds = AtlasFrames.StrikeRecover(clip.Frames, clip.PeakFrame, _strikeLead, _strikeRecover.x, _strikeRecover.y);
            }
        }

        public bool Striking => _model != null ? _model.Striking : _attackTime >= 0f && _strikeLead >= 0f;

        public void LandStrike()
        {
            if (_model != null)
            {
                _model.LandStrike();
                return;
            }
            if (_attackTime >= 0f && _strikeLead >= 0f && _attackTime < _strikeLead)
            {
                _attackTime = _strikeLead;
                _attackFresh = true;
            }
        }

        public void CancelAttack()
        {
            _attackTime = -1f;
            _attackFresh = false;
            _strikeLead = -1f;
            if (_model != null)
            {
                _model.CancelAttack();
            }
        }

        public void PlayHit(Vector3 direction, float strength)
        {
            if (_dead)
            {
                return;
            }
            if (_model != null)
            {
                _model.PlayHit(direction, strength);
                return;
            }
            _flashTime = 0f;
            _flash = 1f;
            _blockDirty = true;
            if (_lying || _rising)
            {
                return;
            }
            var flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                flat = CardView.Right * -_facingTarget;
            }
            flat.Normalize();
            _hitDirection = flat;
            var right = CardView.Right;
            float screenX = flat.x * right.x + flat.z * right.z;
            _hitSide = Mathf.Abs(screenX) > 0.15f ? (screenX > 0f ? 1f : -1f) : -_facingTarget;
            _hitStrength = Mathf.Clamp(strength, 0.2f, 1.8f);
            _hitTime = 0f;
        }

        public void PlayDeath(Vector3 impulse, bool shatter)
        {
            if (_dead || !_built)
            {
                return;
            }
            if (_model != null)
            {
                _dead = true;
                _lying = false;
                _rising = false;
                _model.PlayDeath(impulse, shatter);
                return;
            }
            _dead = true;
            _attackTime = -1f;
            _strikeLead = -1f;
            _hitTime = -1f;
            _flash = 0f;
            _flashTime = -1f;
            _blockDirty = false;
            if (_blockActive)
            {
                _cardRenderer.SetPropertyBlock(null);
                _torsoRenderer.SetPropertyBlock(null);
                _blockActive = false;
            }
            ClearFrame();
            SetVisible(false);
            _system.SpawnDeath(_assets, _material, _root.position + _poseOffset, _poseRotation, _poseMirror, impulse, shatter || _style.Rust, _facingTarget);
            _lying = false;
            _rising = false;
        }

        public void WarmTint(Color tint)
        {
            if (!_built || _model != null)
            {
                return;
            }
            tint = Unpurple(tint) * _variety;
            tint.a = 1f;
            _assets.TintMaterial(tint);
        }

        public void SetTint(Color tint)
        {
            if (_model != null)
            {
                _model.SetTint(Unpurple(tint));
                return;
            }
            tint = Unpurple(tint) * _variety;
            tint.a = 1f;
            if (!_built)
            {
                return;
            }
            var material = _assets.TintMaterial(tint);
            if (!ReferenceEquals(material, _material))
            {
                _material = material;
                _cardRenderer.sharedMaterial = _clip != null ? _assets.Framed(material, _clip) : material;
                if (_split)
                {
                    _torsoRenderer.sharedMaterial = material;
                }
            }
            _baseColor = _assets.TintColor(tint);
            if (_blockActive && !_assets.Emission)
            {
                _blockDirty = true;
            }
        }

        public void SetFlashShare(float share)
        {
            _flashShare = Mathf.Clamp01(share);
            if (_model != null)
            {
                _model.SetFlashShare(_flashShare);
            }
        }

        public void SetGlow(Color color)
        {
            color = Unpurple(color);
            if (_model != null)
            {
                _model.SetGlow(color);
                return;
            }
            bool has = color.r > 0.002f || color.g > 0.002f || color.b > 0.002f;
            if (has == _hasGlow && (!has || Matches(color, _glow)))
            {
                return;
            }
            _hasGlow = has;
            _glow = has ? new Color(color.r, color.g, color.b, 1f) : Color.black;
            _blockDirty = true;
        }

        public void SetLying(bool lying)
        {
            if (!_built || _dead)
            {
                return;
            }
            if (_model != null)
            {
                _model.SetLying(lying);
                _lying = _model.Lying;
                _rising = _model.Rising;
                _lastRoot = _root.position;
                return;
            }
            if (lying)
            {
                if (!_lying && !_rising)
                {
                    PickLiePose();
                }
                _lying = true;
                _rising = false;
                _attackTime = -1f;
                _strikeLead = -1f;
                _hitTime = -1f;
                _twitchTime = -1f;
                _twitchWait = Range(_lyingTwitchInterval);
                _lift = 0f;
                _hidden = false;
                Unframe();
                SetSplit(false);
                SetPatch(true);
                SetVisible(true);
                PlaceLying(0f);
                return;
            }
            if (!_lying && !_rising)
            {
                return;
            }
            _lying = false;
            _rising = false;
            _twitchTime = -1f;
            _hidden = false;
            SetSplit(false);
            SetPatch(false);
            SetVisible(true);
            _facing = _facingTarget;
            _snapFacing = true;
            _lastRoot = _root.position;
            _forcePose = true;
            Tick(0f, Time.time);
        }

        public void PlayRise(float seconds)
        {
            if (!_built || _dead || _rising)
            {
                return;
            }
            if (_model != null)
            {
                _model.PlayRise(seconds, _riseSeconds);
                _lying = false;
                _rising = _model.Rising;
                return;
            }
            if (!_lying)
            {
                PickLiePose();
            }
            _lying = false;
            _rising = true;
            _riseTime = 0f;
            _riseLength = seconds > 0.25f ? seconds : _riseSeconds;
            _attackTime = -1f;
            _strikeLead = -1f;
            _hitTime = -1f;
            _twitchTime = -1f;
            _lift = 0f;
            _hidden = false;
            Unframe();
            SetSplit(true);
            SetPatch(true);
            SetVisible(true);
            var root = _root.position;
            _lastRoot = root;
            var vfx = _system.Vfx;
            if (vfx != null)
            {
                var head = Quaternion.Euler(0f, _lieYaw, 0f) * Vector3.forward;
                float reach = Height * 0.4f;
                vfx.Play(VfxKind.RiseDust, new Vector3(root.x + head.x * reach, root.y + 0.05f, root.z + head.z * reach), Vector3.up, _riseDustScale * Height / ReferenceHeight);
            }
            RisePose(root, Time.time, true);
        }

        public void ResetForReuse()
        {
            _dead = false;
            _lift = 0f;
            _kneel = 0f;
            _bound = 0f;
            _release = -1f;
            Fearless = false;
            _attackTime = -1f;
            _strikeLead = -1f;
            _hitTime = -1f;
            _flash = 0f;
            _flashTime = -1f;
            _flashShare = 1f;
            _clip = null;
            _loopClip = null;
            _loopFromStart = false;
            _cell = -1;
            _walking = false;
            _speed = 0f;
            _maxSpeed = 1f;
            _speed01 = 0f;
            _targetSpeed01 = 0f;
            _lean = 0f;
            _targetLean = 0f;
            _phase = 0f;
            _breathClock = 0f;
            _facing = 1f;
            _facingTarget = 1f;
            _snapFacing = true;
            _motionFrame = -100;
            _moveDirection = Vector3.forward;
            _glow = Color.black;
            _hasGlow = false;
            _blockDirty = false;
            _poseOffset = Vector3.zero;
            _poseMirror = 1f;
            _lying = false;
            _rising = false;
            _riseTime = 0f;
            _twitchTime = -1f;
            _staggerTime = -1f;
            _glanceTime = -1f;
            _fear = 0f;
            _fearTarget = 0f;
            _facingThreat = false;
            if (!_built)
            {
                return;
            }
            if (_model != null)
            {
                _lastRoot = _root.position;
                HideCard();
                _model.ResetForReuse();
                return;
            }
            _dragSide = NextSign();
            _twitchWait = Range(_twitchInterval);
            _staggerWait = Range(_staggerInterval);
            _glanceWait = Range(_glanceInterval);
            _fearWait = _system.NextRandom() * _fearScanSeconds;
            _lastRoot = _root.position;
            _poseRotation = CardView.Yaw * _tilt;
            _material = _assets.TintMaterial(_variety);
            _baseColor = _assets.TintColor(_variety);
            _cardRenderer.sharedMaterial = _material;
            _cardRenderer.SetPropertyBlock(null);
            _torsoRenderer.SetPropertyBlock(null);
            _blockActive = false;
            _split = false;
            _cardFilter.sharedMesh = _assets.CardMesh;
            _shadowFilter.sharedMesh = _assets.CardMesh;
            _shadowRenderer.sharedMaterial = _assets.BaseMaterial;
            _shadowRenderer.SetPropertyBlock(null);
            _patch = false;
            _hidden = false;
            _blobRenderer.sharedMaterial = _system.BlobMaterial;
            SetVisible(true);
            _forcePose = true;
            Tick(0f, Time.time);
        }

        internal void RefreshNight()
        {
            if (_blockActive && _traits.NightGlow > 0f)
            {
                _blockDirty = true;
            }
        }

        internal void Tick(float dt, float time)
        {
            if (_dead)
            {
                return;
            }
            if (_model != null)
            {
                _model.Tick(dt);
                _lastRoot = _root.position;
                _lying = _model.Lying;
                _rising = _model.Rising;
                return;
            }
            if (_flashTime >= 0f)
            {
                TickFlash(dt);
            }
            if (_lying)
            {
                TickLying(dt);
                if (_blockDirty)
                {
                    ApplyBlock();
                }
                return;
            }
            var rootPosition = _root.position;
            if (dt > 0f && Time.frameCount - _motionFrame > 2)
            {
                var delta = rootPosition - _lastRoot;
                delta.y = 0f;
                if (delta.sqrMagnitude < 4f)
                {
                    ApplyMotion(delta / dt, _fallbackMaxSpeed);
                }
            }
            _lastRoot = rootPosition;
            if (dt > 0f)
            {
                _snapFacing = false;
            }
            bool visible = _forcePose || _system.InView(new Vector3(rootPosition.x, rootPosition.y + Height * 0.5f, rootPosition.z), Height);
            if (visible == _hidden)
            {
                _hidden = !visible;
                SetVisible(true);
            }
            if (_rising)
            {
                _riseTime += dt;
                if (_riseTime < _riseLength)
                {
                    RisePose(rootPosition, time, visible);
                    _forcePose = false;
                    if (_blockDirty)
                    {
                        ApplyBlock();
                    }
                    return;
                }
                EndRise();
                visible = true;
            }
            float blend = 1f - Mathf.Exp(-12f * dt);
            _speed01 += (_targetSpeed01 - _speed01) * blend;
            _lean += (_targetLean - _lean) * blend;
            float gait = Mathf.Clamp01(_speed01 * 2.5f);
            float idle = 1f - gait;
            bool busy = _attackTime >= 0f || _hitTime >= 0f || _lift > 0.001f;
            if (_traits.Gait == CardGait.Wary && !Fearless)
            {
                TickFear(dt, rootPosition, idle, busy);
            }
            float shown = ShownFacing(idle, busy);
            if (_facing != shown)
            {
                _facing = Mathf.MoveTowards(_facing, shown, dt * 2f / Mathf.Max(0.01f, _turnSeconds));
            }
            float width = CardFrameMath.FlipScale(_facing, shown, MinWidth);
            if (_attackTime >= 0f)
            {
                if (_attackFresh)
                {
                    _attackFresh = false;
                }
                else
                {
                    _attackTime += dt;
                }
                if (_strikeLead >= 0f && _attackTime >= _strikeLead + _strikeRecoverSeconds + _strikeHoldSeconds)
                {
                    _attackTime = -1f;
                    _strikeLead = -1f;
                }
            }
            bool striking = _attackTime >= 0f && _strikeLead >= 0f;
            _walking = CardFrameMath.Walking(_walking, _speed, _walkStartSpeed, _walkStopSpeed);
            var clip = PickClip(striking);
            bool walkFrames = clip != null && ReferenceEquals(clip, _assets.Walk);
            bool fitted = clip != null && (striking || walkFrames || !_walking);
            float motion = fitted ? _framedMotion : 1f;
            float turnSquash = 1f - _turnSquash * (1f - Mathf.Abs(width));
            float heightScale = Height / ReferenceHeight;
            float stride = _strideLength * heightScale * _style.Stride * (1f + 1.4f * _speed01);
            _phase += dt * _speed / Mathf.Max(0.05f, stride);
            if (_phase > 512f)
            {
                _phase -= 512f;
            }
            float wave = Mathf.Sin(_phase * Mathf.PI);
            float step = Mathf.Abs(wave);
            float hop = Mathf.Clamp01((_speed01 - 0.55f) * 2.2f);
            float bob = (_walkBob + _runHop * hop * _style.Hop) * heightScale * _style.Bob * gait * step * motion;
            float land = 1f - step;
            land *= land;
            land *= land;
            float footSquash = _footSquash * _style.Squash * gait * land * motion;
            _breathClock += dt * _breathRate * (1f + 1.3f * _fear);
            float breath = _breathAmount * _style.Breath * idle * Mathf.Sin(_breathClock + _breathPhase) * motion;
            float scaleX = 1f + footSquash * 0.5f;
            float scaleY = (1f + breath) * (1f - footSquash) * turnSquash;
            float lean = walkFrames ? _lean * _framedLean : _lean;
            float roll = lean + (_swayDegrees * _style.Sway * gait * wave + _idleSwayDegrees * idle * Mathf.Sin(_breathClock * 0.41f + _breathPhase * 1.7f)) * motion - (Fearless ? 0f : _traits.Hunch) * width;
            var offset = Vector3.zero;
            if (_traits.Gait == CardGait.Shamble)
            {
                ShamblePose(dt, gait * motion, idle * motion, heightScale, ref offset, ref roll, ref scaleY, ref bob);
            }
            else if (_traits.Gait == CardGait.Wary && !Fearless)
            {
                WaryPose(time, idle, ref offset, ref roll, ref scaleX, ref scaleY);
            }
            if (striking)
            {
                float poseTime = CardFrameMath.StrikePoseTime(_attackTime, _strikeLead, _strikeRecoverSeconds, WindupSeconds() + LungeSeconds(), RecoverSeconds());
                AttackPose(poseTime, _framedAttackPose, heightScale, ref offset, ref roll, ref scaleX, ref scaleY);
            }
            else if (_attackTime >= 0f && !AttackPose(_attackTime, 1f, heightScale, ref offset, ref roll, ref scaleX, ref scaleY))
            {
                _attackTime = -1f;
            }
            int cell = 0;
            bool releaseFrames = clip != null && ReferenceEquals(clip, _assets.Release);
            if (clip == null || striking)
            {
                _loopClip = null;
                if (striking)
                {
                    _loopFromStart = true;
                    cell = AtlasFrames.StrikeFrame(_attackTime, clip.Frames, clip.PeakFrame, _strikeLead, _strikeRecoverSeconds);
                }
            }
            else if (releaseFrames)
            {
                _loopClip = null;
                _loopFromStart = true;
                cell = CardFrameMath.ProgressFrame(_release, clip.Frames);
            }
            else
            {
                cell = AdvanceLoop(clip, _bound > 0.001f && !ReferenceEquals(clip, _assets.Bound) ? 0f : dt);
            }
            if (_hitTime >= 0f)
            {
                _hitTime += dt;
                HitPose(heightScale, ref offset, ref roll, ref scaleX, ref scaleY);
            }
            if (_lift > 0.001f)
            {
                roll -= _liftLeanDegrees * _hitSide * Mathf.Clamp01(_lift / 1.2f);
            }
            if (_kneel > 0.001f && !releaseFrames)
            {
                scaleY *= 1f - _kneel * _kneelSquash;
                roll -= _kneelLean * _kneel * width;
            }
            if (_bound > 0.001f)
            {
                float surge = Mathf.Sin(time * 1.9f + _breathPhase);
                surge = surge > 0f ? surge * surge * surge : 0f;
                float strain = _bound * (0.25f + surge);
                roll += _boundDegrees * strain * Mathf.Sin(time * 29f + _breathPhase * 3f);
                offset += CardView.Right * (_boundShift * strain * Mathf.Sin(time * 17f + _breathPhase));
                scaleY *= 1f - _boundSquash * _bound * surge;
            }
            var position = rootPosition + offset;
            position.y += bob + _lift;
            var cardRotation = CardView.Yaw * _tilt * Quaternion.Euler(0f, 0f, roll);
            _poseOffset = position - rootPosition;
            _poseRotation = cardRotation;
            _poseMirror = width >= 0f ? 1f : -1f;
            if (visible)
            {
                _forcePose = false;
                _card.SetPositionAndRotation(position, cardRotation);
                _card.localScale = new Vector3(width * scaleX, scaleY * Stretch(), 1f);
                _shadow.SetPositionAndRotation(position + CardView.LightFlat * _shadowOffset, CardView.ShadowYaw * _shadowLean * Quaternion.Euler(0f, 0f, roll * CardView.ShadowRoll));
                _shadow.localScale = new Vector3(width * scaleX * CardView.ShadowMirror, scaleY, 1f);
                float shrink = 1f / (1f + (_lift + bob) * _blobLift);
                _blob.SetPositionAndRotation(new Vector3(rootPosition.x + offset.x, rootPosition.y + _blobHeight, rootPosition.z + offset.z), Quaternion.identity);
                _blob.localScale = new Vector3(_assets.BlobWidth * shrink, 1f, _assets.BlobDepth * shrink);
                ShowFrame(clip, cell);
            }
            if (_blockDirty)
            {
                ApplyBlock();
            }
        }

        private void OnEnable()
        {
            if (_built && _system != null)
            {
                _lastRoot = transform.position;
                _system.Register(this);
            }
        }

        private void OnDisable()
        {
            if (_system != null)
            {
                _system.Unregister(this);
            }
        }

        private void ApplyMotion(Vector3 velocity, float maxSpeed)
        {
            float x = velocity.x;
            float z = velocity.z;
            _speed = Mathf.Sqrt(x * x + z * z);
            if (_speed > 0.05f)
            {
                _moveDirection = new Vector3(x / _speed, 0f, z / _speed);
            }
            _maxSpeed = maxSpeed > 0.01f ? maxSpeed : Mathf.Max(_speed, 1f);
            _targetSpeed01 = Mathf.Clamp01(_speed / _maxSpeed);
            var right = CardView.Right;
            float screenX = x * right.x + z * right.z;
            _targetLean = -_leanDegrees * _style.Lean * Mathf.Clamp(screenX / _maxSpeed, -1f, 1f);
            if (_attackTime < 0f && _hitTime < 0f && _lift <= 0.001f && Mathf.Abs(screenX) > Mathf.Max(0.2f, _maxSpeed * 0.08f))
            {
                _facingTarget = screenX > 0f ? 1f : -1f;
                if (_snapFacing)
                {
                    _facing = _facingTarget;
                }
            }
        }

        private void TickFlash(float dt)
        {
            _flashTime += dt;
            float t = _flashTime;
            float flash = t < _flashSeconds ? 1f : Mathf.Max(0f, 1f - (t - _flashSeconds) / Mathf.Max(0.001f, _flashFadeSeconds));
            if (flash != _flash)
            {
                _flash = flash;
                _blockDirty = true;
            }
            if (flash <= 0f)
            {
                _flashTime = -1f;
            }
        }

        private float ShownFacing(float idle, bool busy)
        {
            if (_traits.Gait != CardGait.Wary || Fearless || busy || idle < 0.6f)
            {
                return _facingTarget;
            }
            if (_facingThreat)
            {
                return _fearSide;
            }
            return _glanceTime >= 0f ? -_facingTarget : _facingTarget;
        }

        private void TickFear(float dt, Vector3 rootPosition, float idle, bool busy)
        {
            _fearWait -= dt;
            if (_fearWait <= 0f)
            {
                _fearWait = _fearScanSeconds * (0.8f + 0.4f * _system.NextRandom());
                _fearTarget = 0f;
                float radius = _traits.FearRadius;
                if (radius > 0f && _system.NearestThreat(rootPosition, radius, out var threat, out var distance))
                {
                    _fearTarget = 1f - CardArt.Smooth(radius * 0.45f, radius, distance);
                    var right = CardView.Right;
                    float side = (threat.x - rootPosition.x) * right.x + (threat.z - rootPosition.z) * right.z;
                    if (side > 0.15f || side < -0.15f)
                    {
                        _fearSide = side > 0f ? 1f : -1f;
                    }
                }
            }
            _fear = Mathf.MoveTowards(_fear, _fearTarget, (_fearTarget > _fear ? 5f : 1.2f) * dt);
            if (_fear > 0.4f)
            {
                _facingThreat = true;
            }
            else if (_fear < 0.25f)
            {
                _facingThreat = false;
            }
            if (busy || idle < 0.6f || _facingThreat)
            {
                _glanceTime = -1f;
                if (_glanceWait < 1f)
                {
                    _glanceWait = 1f;
                }
                return;
            }
            if (_glanceTime >= 0f)
            {
                _glanceTime += dt;
                if (_glanceTime >= _glanceLength)
                {
                    _glanceTime = -1f;
                    _glanceWait = Range(_glanceInterval);
                }
                return;
            }
            _glanceWait -= dt;
            if (_glanceWait <= 0f)
            {
                _glanceTime = 0f;
                _glanceLength = Range(_glanceSeconds);
            }
        }

        private void WaryPose(float time, float idle, ref Vector3 offset, ref float roll, ref float scaleX, ref float scaleY)
        {
            float crouch = _waryCrouch * idle;
            float fear = _fear * (0.35f + 0.65f * idle);
            if (fear > 0.001f)
            {
                float shiver = Mathf.Sin(time * 31f + _breathPhase) * (0.65f + 0.35f * Mathf.Sin(time * 7.3f + _breathPhase * 2.3f));
                offset += CardView.Right * (_trembleShift * fear * shiver);
                roll += _cowerLeanDegrees * _fearSide * fear + _trembleDegrees * fear * Mathf.Sin(time * 27f + _breathPhase * 1.3f);
                crouch += _cowerSquash * fear;
                scaleX *= 1f + _cowerSquash * 0.4f * fear;
            }
            scaleY *= 1f - crouch;
        }

        private void ShamblePose(float dt, float gait, float idle, float heightScale, ref Vector3 offset, ref float roll, ref float scaleY, ref float bob)
        {
            float cycle = _phase * 0.5f;
            cycle -= Mathf.Floor(cycle);
            bool drag = cycle >= 0.5f;
            bob *= drag ? 0.35f : 1.25f;
            float lurch = cycle < 0.18f ? Mathf.Lerp(-1f, 1f, EaseOut(cycle / 0.18f)) : Mathf.Lerp(1f, -1f, (cycle - 0.18f) / 0.82f);
            offset += _moveDirection * (_shambleLurch * heightScale * gait * lurch);
            if (drag)
            {
                roll += _shambleDragDegrees * _dragSide * gait * Mathf.Sin((cycle - 0.5f) * 2f * Mathf.PI);
            }
            roll += _shambleIdleDegrees * idle * Mathf.Sin(_breathClock * 0.23f + _breathPhase);
            if (_twitchTime < 0f)
            {
                _twitchWait -= dt;
                if (_twitchWait <= 0f)
                {
                    _twitchTime = 0f;
                    _twitchSide = NextSign();
                    _twitchWait = Range(_twitchInterval);
                }
            }
            if (_twitchTime >= 0f)
            {
                _twitchTime += dt;
                float t = _twitchTime;
                float pulse = t < 0.025f ? t / 0.025f : Mathf.Exp(-(t - 0.025f) * 38f);
                roll += _twitchSide * _twitchDegrees * pulse;
                scaleY *= 1f - 0.035f * pulse;
                offset += CardView.Right * (_twitchSide * _twitchShift * heightScale * pulse);
                if (t > 0.2f)
                {
                    _twitchTime = -1f;
                }
            }
            if (_staggerTime < 0f)
            {
                _staggerWait -= dt;
                if (_staggerWait <= 0f && _attackTime < 0f && _hitTime < 0f)
                {
                    _staggerTime = 0f;
                    _staggerSide = NextSign();
                    _staggerWait = Range(_staggerInterval);
                }
            }
            if (_staggerTime < 0f)
            {
                return;
            }
            _staggerTime += dt;
            float k = _staggerTime / Mathf.Max(0.05f, _staggerSeconds);
            if (k >= 1f)
            {
                _staggerTime = -1f;
                return;
            }
            float s = k < 0.25f ? EaseOut(k / 0.25f) : 1f - EaseInOut((k - 0.25f) / 0.75f);
            roll += _staggerSide * _staggerDegrees * s;
            offset -= CardView.Right * (_staggerSide * _staggerShift * heightScale * s);
            scaleY *= 1f - 0.05f * s;
        }

        private float WindupSeconds()
        {
            return Mathf.Max(0.01f, _windupSeconds * _style.AttackPace);
        }

        private float LungeSeconds()
        {
            return Mathf.Max(0.01f, _lungeSeconds * _style.AttackPace * _traits.LungeSnap);
        }

        private float RecoverSeconds()
        {
            return Mathf.Max(0.01f, _recoverSeconds * _style.AttackPace);
        }

        private bool AttackPose(float t, float amount, float heightScale, ref Vector3 offset, ref float roll, ref float scaleX, ref float scaleY)
        {
            float reach = _traits.LungeReach;
            float windup = WindupSeconds();
            float lunge = LungeSeconds();
            float recover = RecoverSeconds();
            float leanScale = (0.7f + 0.3f * reach) * amount;
            float windupLean = _windupLean * leanScale;
            float lungeLean = _lungeLean * leanScale;
            float push;
            float lean;
            float squash;
            float stretch;
            if (t < windup)
            {
                float k = EaseOut(t / windup);
                push = -0.25f * k;
                lean = windupLean * k;
                squash = _windupSquash * k;
                stretch = 0f;
            }
            else if (t < windup + lunge)
            {
                float k = EaseOut((t - windup) / lunge);
                push = Mathf.Lerp(-0.25f, 1f, k);
                lean = Mathf.Lerp(windupLean, -lungeLean, k);
                squash = _windupSquash * (1f - k);
                stretch = _lungeStretch * k;
            }
            else if (t < windup + lunge + recover)
            {
                float k = EaseInOut((t - windup - lunge) / recover);
                push = 1f - k;
                lean = -lungeLean * (1f - k);
                squash = 0f;
                stretch = _lungeStretch * (1f - k);
            }
            else
            {
                return false;
            }
            squash *= amount;
            stretch *= amount;
            offset += _attackDirection * (push * _lungeDistance * reach * heightScale * amount);
            roll += lean * _attackSide;
            scaleX *= (1f + squash * 0.5f) * (1f + stretch);
            scaleY *= (1f - squash) * (1f - stretch * 0.45f);
            return true;
        }

        private void HitPose(float heightScale, ref Vector3 offset, ref float roll, ref float scaleX, ref float scaleY)
        {
            float t = _hitTime;
            float strength = _hitStrength;
            float rise = t / 0.05f;
            float knock = rise * Mathf.Exp(1f - rise);
            offset += _hitDirection * (_hitKnock * strength * heightScale * knock);
            float wobble = Mathf.Exp(-11f * t) * Mathf.Cos(38f * t);
            scaleY *= 1f - _hitSquash * strength * wobble;
            scaleX *= 1f + _hitSquash * 0.6f * strength * wobble;
            roll -= _hitLeanDegrees * _hitSide * strength * Mathf.Exp(-9f * t) * Mathf.Min(1f, t / 0.03f);
            float shake = 1f - t / 0.12f;
            if (shake > 0f)
            {
                offset += CardView.Right * (_hitShake * strength * shake * Mathf.Sin(95f * t + _breathPhase));
            }
            if (t >= _hitRecoverSeconds)
            {
                _hitTime = -1f;
            }
        }

        private void TickLying(float dt)
        {
            if (_lyingTwitch && _traits.Gait == CardGait.Shamble && dt > 0f)
            {
                if (_twitchTime < 0f)
                {
                    _twitchWait -= dt;
                    if (_twitchWait <= 0f)
                    {
                        _twitchTime = 0f;
                        _twitchSide = NextSign();
                        _twitchWait = Range(_lyingTwitchInterval);
                    }
                }
                if (_twitchTime >= 0f)
                {
                    _twitchTime += dt;
                    float t = _twitchTime;
                    float pulse = t < 0.03f ? t / 0.03f : Mathf.Exp(-(t - 0.03f) * 30f);
                    if (t > 0.3f)
                    {
                        _twitchTime = -1f;
                        pulse = 0f;
                    }
                    PlaceLying(pulse);
                    return;
                }
            }
            var resting = _root.position;
            float dx = resting.x - _lieRoot.x;
            float dy = resting.y - _lieRoot.y;
            float dz = resting.z - _lieRoot.z;
            if (dx * dx + dy * dy + dz * dz > 0.0001f)
            {
                PlaceLying(0f);
            }
        }

        private void PickLiePose()
        {
            _lieYaw = CardView.Yaw.eulerAngles.y + NextSign() * Range(_lieYawRange);
            _lieTwist = (_system.NextRandom() * 2f - 1f) * _lieTwistDegrees;
            _lieHeadLift = _system.NextRandom() * _lieHeadLiftDegrees;
            _lieMirror = NextSign();
            _lieSide = NextSign();
        }

        private void PlaceLying(float jolt)
        {
            var root = _root.position;
            _lieRoot = root;
            var yaw = Quaternion.Euler(0f, _lieYaw, 0f);
            float spasm = jolt * _lyingTwitchDegrees;
            var rotation = yaw * Quaternion.Euler(90f - _lieHeadLift - spasm, 0f, 0f) * Quaternion.Euler(0f, _lieTwist + spasm * 0.6f * _twitchSide, 0f) * Quaternion.Euler(0f, 0f, spasm * 0.4f * _twitchSide);
            var feet = new Vector3(root.x, root.y + LieRest() + jolt * 0.02f, root.z);
            _card.SetPositionAndRotation(feet, rotation);
            _card.localScale = new Vector3(_lieMirror, 1f, 1f);
            var head = yaw * Vector3.forward;
            float half = Height * 0.5f;
            _blob.SetPositionAndRotation(new Vector3(root.x + head.x * half, root.y + _blobHeight, root.z + head.z * half), yaw);
            _blob.localScale = new Vector3(PatchWidth(), 1f, Height * _patchLength);
            _poseOffset = feet - root;
            _poseRotation = rotation;
            _poseMirror = _lieMirror;
        }

        private void RisePose(Vector3 rootPosition, float time, bool visible)
        {
            float u = Mathf.Clamp01(_riseTime / Mathf.Max(0.05f, _riseLength));
            float heightScale = Height / ReferenceHeight;
            float bend;
            float legs = 0f;
            float roll = 0f;
            float squash = 0f;
            float jolt = 0f;
            var offset = Vector3.zero;
            if (u < 0.1f)
            {
                float k = u / 0.1f;
                float spike = k < 0.3f ? k / 0.3f : Mathf.Exp(-(k - 0.3f) * 7f);
                bend = -_riseJerkDegrees * spike;
                jolt = 0.03f * heightScale * spike;
                roll = 3.5f * _lieSide * spike;
            }
            else if (u < 0.18f)
            {
                float spike = Mathf.Sin((u - 0.1f) / 0.08f * Mathf.PI);
                bend = -_riseJerkDegrees * 0.3f * spike * spike * spike;
            }
            else
            {
                float sit = Mathf.Clamp01((u - 0.18f) / 0.28f);
                float settled = sit * sit * (3f - 2f * sit) + 0.2f * Mathf.Sin(sit * Mathf.PI * 5f) * sit * (1f - sit);
                bend = -_riseSitDegrees * settled;
            }
            if (u >= 0.46f)
            {
                float stand = Mathf.Clamp01((u - 0.46f) / 0.28f);
                legs = stand * stand * (3f - 2f * stand);
                bend = -_riseSitDegrees * (1f - legs);
            }
            if (u >= 0.18f)
            {
                roll += _riseTrembleDegrees * (1f - legs) * Mathf.Sin(time * 33f + _breathPhase);
            }
            if (u >= 0.7f)
            {
                float g = Mathf.Clamp01((u - 0.7f) / 0.22f);
                float w = Mathf.Sin(g * Mathf.PI) * (1f - 0.45f * g);
                roll += _riseStaggerDegrees * _lieSide * w;
                offset -= CardView.Right * (_riseStaggerShift * heightScale * _lieSide * w);
                squash = 0.06f * w;
            }
            float turn = u > 0.78f ? (u - 0.78f) / 0.22f : 0f;
            turn = turn * turn * (3f - 2f * turn);
            float lying = 1f - legs;
            float legsPitch = Mathf.Lerp(90f - _lieHeadLift, _tiltDegrees, legs);
            var yaw = Quaternion.Slerp(Quaternion.Euler(0f, _lieYaw, 0f), CardView.Yaw, turn);
            var legsRotation = yaw * Quaternion.Euler(legsPitch, 0f, 0f) * Quaternion.Euler(0f, _lieTwist * lying, 0f) * Quaternion.Euler(0f, 0f, roll);
            float scaleY = (1f - squash) * Mathf.Lerp(1f, Stretch(), legs);
            float mirror = CardFrameMath.FlipScale(CardFrameMath.RiseFacing(_lieMirror, _facingTarget, turn), _facingTarget, MinWidth);
            var feet = rootPosition + offset;
            feet.y += LieRest() * lying + jolt;
            _poseOffset = feet - rootPosition;
            _poseRotation = legsRotation;
            _poseMirror = mirror >= 0f ? 1f : -1f;
            SetPatch(legs < 0.6f);
            if (!visible)
            {
                return;
            }
            var scale = new Vector3(mirror, scaleY, 1f);
            _card.SetPositionAndRotation(feet, legsRotation);
            _card.localScale = scale;
            if (_split)
            {
                _torso.SetPositionAndRotation(feet + legsRotation * new Vector3(0f, _assets.HipHeight * scaleY, 0f), legsRotation * Quaternion.Euler(bend, 0f, 0f));
                _torso.localScale = scale;
            }
            float share = _assets.HipHeight / Mathf.Max(0.01f, Height);
            float upright = Mathf.Clamp01(share * Mathf.Cos(legsPitch * Mathf.Deg2Rad) + (1f - share) * Mathf.Cos((legsPitch + bend) * Mathf.Deg2Rad));
            _shadow.SetPositionAndRotation(feet + CardView.LightFlat * (_shadowOffset * upright), CardView.ShadowYaw * _shadowLean);
            _shadow.localScale = new Vector3(mirror * CardView.ShadowMirror, Mathf.Max(0.02f, upright) * (1f - squash), 1f);
            var along = legsRotation * Vector3.up;
            float reach = Height * 0.5f * lying;
            _blob.SetPositionAndRotation(new Vector3(feet.x + along.x * reach, rootPosition.y + _blobHeight, feet.z + along.z * reach), yaw);
            _blob.localScale = new Vector3(Mathf.Lerp(_assets.BlobWidth, PatchWidth(), lying), 1f, Mathf.Lerp(_assets.BlobDepth, Height * _patchLength, lying));
        }

        private void EndRise()
        {
            _rising = false;
            SetSplit(false);
            SetPatch(false);
            _facing = _facingTarget >= 0f ? 1f : -1f;
            _forcePose = true;
        }

        private CardClip PickClip(bool striking)
        {
            if (striking)
            {
                return _assets.Attack;
            }
            if (_release >= 0f && _assets.Release != null)
            {
                return _assets.Release;
            }
            if (_bound > 0.001f && _assets.Bound != null)
            {
                return _assets.Bound;
            }
            if (_walking && _assets.Walk != null)
            {
                return _assets.Walk;
            }
            return _assets.Idle;
        }

        private int AdvanceLoop(CardClip clip, float dt)
        {
            if (!ReferenceEquals(clip, _loopClip))
            {
                _loopClip = clip;
                _clipClock = _loopFromStart ? 0f : _clipPhase * clip.Seconds;
                _loopFromStart = false;
            }
            float rate = _clipRate;
            if (ReferenceEquals(clip, _assets.Walk))
            {
                rate *= AtlasFrames.StrideRate(_speed, clip.Seconds, _walkCycleMeters * Height / ReferenceHeight, _walkRateMin, _walkRateMax);
            }
            _clipClock = Mathf.Repeat(_clipClock + dt * rate, clip.Seconds);
            return AtlasFrames.LoopFrame(_clipClock, clip.Fps, clip.Frames);
        }

        private void ShowFrame(CardClip clip, int cell)
        {
            if (clip == null)
            {
                Unframe();
                return;
            }
            if (ReferenceEquals(clip, _clip) && cell == _cell)
            {
                return;
            }
            if (!ReferenceEquals(clip, _clip))
            {
                _clip = clip;
                _cardRenderer.sharedMaterial = _assets.Framed(_material, clip);
                _shadowRenderer.sharedMaterial = _assets.Framed(_assets.BaseMaterial, clip);
            }
            _cell = cell;
            var mesh = _assets.Cell(clip, cell);
            _cardFilter.sharedMesh = mesh;
            _shadowFilter.sharedMesh = mesh;
            SyncOutline();
        }

        private void Unframe()
        {
            ClearFrame();
        }

        private void ClearFrame()
        {
            _loopClip = null;
            if (_clip == null)
            {
                return;
            }
            _clip = null;
            _cell = -1;
            _cardRenderer.sharedMaterial = _material;
            _shadowRenderer.sharedMaterial = _assets.BaseMaterial;
            _cardFilter.sharedMesh = _split ? _assets.LowerMesh : _assets.CardMesh;
            _shadowFilter.sharedMesh = _assets.CardMesh;
            SyncOutline();
        }

        private void ApplyBlock()
        {
            _blockDirty = false;
            bool flashing = _flash > 0.001f;
            if (!flashing && !_hasGlow)
            {
                if (_blockActive)
                {
                    _cardRenderer.SetPropertyBlock(null);
                    if (_split)
                    {
                        _torsoRenderer.SetPropertyBlock(null);
                    }
                    _blockActive = false;
                }
                return;
            }
            _block.Clear();
            ShadeBlock(flashing);
            _cardRenderer.SetPropertyBlock(_block);
            if (_split)
            {
                _torsoRenderer.SetPropertyBlock(_block);
            }
            _blockActive = true;
        }

        private void ShadeBlock(bool flashing)
        {
            if (_darkens)
            {
                float dark = ModelMotionMath.DarkScale(_flash * _flashShare, _darkFlash);
                if (_assets.Emission)
                {
                    var baseEmission = _assets.BaseEmission;
                    _block.SetColor(EmissionColorId, new Color(baseEmission.r + _glow.r, baseEmission.g + _glow.g, baseEmission.b + _glow.b, 1f));
                }
                _block.SetColor(BaseColorId, new Color(_baseColor.r * dark + _glow.r * 0.35f, _baseColor.g * dark + _glow.g * 0.35f, _baseColor.b * dark + _glow.b * 0.35f, _baseColor.a));
                return;
            }
            if (_assets.Emission)
            {
                var emission = _assets.BaseEmission;
                emission.r += _glow.r;
                emission.g += _glow.g;
                emission.b += _glow.b;
                if (flashing)
                {
                    float amount = _flashIntensity * _flash * _flashShare;
                    emission.r += amount * _flashTint.r;
                    emission.g += amount * _flashTint.g;
                    emission.b += amount * _flashTint.b;
                    if (_assets.HasMask)
                    {
                        _block.SetTexture(EmissionMapId, Texture2D.whiteTexture);
                    }
                }
                emission.a = 1f;
                _block.SetColor(EmissionColorId, emission);
                return;
            }
            float flash = _flash * _flashShare;
            float boost = 1f + _flashBoost * flash;
            float r = Mathf.Lerp(1f, _flashTint.r, flash) * boost;
            float g = Mathf.Lerp(1f, _flashTint.g, flash) * boost;
            float b = Mathf.Lerp(1f, _flashTint.b, flash) * boost;
            var color = new Color(_baseColor.r * r + _glow.r * 0.35f, _baseColor.g * g + _glow.g * 0.35f, _baseColor.b * b + _glow.b * 0.35f, _baseColor.a);
            _block.SetColor(BaseColorId, color);
        }

        private void SetSplit(bool on)
        {
            on = on && _assets.LowerMesh != null && _assets.UpperMesh != null;
            if (_split == on)
            {
                return;
            }
            _split = on;
            _cardFilter.sharedMesh = on ? _assets.LowerMesh : _assets.CardMesh;
            if (on)
            {
                _torsoRenderer.sharedMaterial = _material;
                _torsoRenderer.SetPropertyBlock(_blockActive ? _block : null);
            }
            _torsoRenderer.enabled = on && _cardRenderer.enabled;
            SyncOutline();
        }

        private void SetPatch(bool on)
        {
            if (_patch == on)
            {
                return;
            }
            _patch = on;
            var material = on && _system.PatchMaterial != null ? _system.PatchMaterial : _system.BlobMaterial;
            _blobRenderer.sharedMaterial = material;
            _blobRenderer.enabled = material != null && _cardRenderer.enabled;
        }

        private void SetVisible(bool visible)
        {
            bool shown = visible && !_hidden;
            bool card = shown && _assets != null && _assets.BaseMaterial != null;
            _cardRenderer.enabled = card;
            _torsoRenderer.enabled = card && _split;
            _shadowRenderer.enabled = card && !_lying;
            _blobRenderer.enabled = shown && _system != null && (_patch ? _system.PatchMaterial != null || _system.BlobMaterial != null : _system.BlobMaterial != null);
            SyncOutline();
        }

        private void HideCard()
        {
            _cardRenderer.enabled = false;
            _torsoRenderer.enabled = false;
            _shadowRenderer.enabled = false;
            _blobRenderer.enabled = false;
            if (_outlineRenderer != null)
            {
                _outlineRenderer.enabled = false;
            }
        }

        private void EnsureOutline()
        {
            if (_outlineRenderer == null)
            {
                if (_assets.OutlineMaterial == null)
                {
                    return;
                }
                var part = new GameObject("Card Outline");
                part.transform.SetParent(_card, false);
                _outlineFilter = part.AddComponent<MeshFilter>();
                _outlineRenderer = part.AddComponent<MeshRenderer>();
                _outlineRenderer.shadowCastingMode = ShadowCastingMode.Off;
                _outlineRenderer.receiveShadows = false;
                _outlineRenderer.lightProbeUsage = LightProbeUsage.Off;
                _outlineRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _outlineRenderer.renderingLayerMask = CardSystem.CardRenderingLayers;
                _outlineRenderer.enabled = false;
            }
            _outlineMaterial = null;
        }

        private void SyncOutline()
        {
            if (_outlineRenderer == null)
            {
                return;
            }
            var material = _assets != null ? _assets.Outline(_clip) : null;
            bool show = material != null && _cardRenderer.enabled && !_split && !_lying;
            if (_outlineRenderer.enabled != show)
            {
                _outlineRenderer.enabled = show;
            }
            if (!show)
            {
                return;
            }
            _outlineFilter.sharedMesh = _cardFilter.sharedMesh;
            if (!ReferenceEquals(material, _outlineMaterial))
            {
                _outlineMaterial = material;
                _outlineRenderer.sharedMaterial = material;
            }
        }

        private void EnsureParts()
        {
            if (_card != null)
            {
                return;
            }
            _block = new MaterialPropertyBlock();
            _card = CreatePart("Card", out _cardFilter, out _cardRenderer);
            _cardRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _cardRenderer.receiveShadows = _receiveShadows;
            _cardRenderer.renderingLayerMask = CardSystem.CardRenderingLayers;
            _torso = CreatePart("Card Torso", out _torsoFilter, out _torsoRenderer);
            _torsoRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _torsoRenderer.receiveShadows = _receiveShadows;
            _torsoRenderer.renderingLayerMask = CardSystem.CardRenderingLayers;
            _torsoRenderer.enabled = false;
            _shadow = CreatePart("Card Shadow", out _shadowFilter, out _shadowRenderer);
            _shadowRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            _shadowRenderer.receiveShadows = false;
            _shadowRenderer.lightProbeUsage = LightProbeUsage.Off;
            _shadowRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _blob = CreatePart("Card Blob", out _blobFilter, out _blobRenderer);
            _blobRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _blobRenderer.receiveShadows = false;
            _blobRenderer.lightProbeUsage = LightProbeUsage.Off;
            _blobRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private Transform CreatePart(string partName, out MeshFilter filter, out MeshRenderer meshRenderer)
        {
            var part = new GameObject(partName);
            var partTransform = part.transform;
            partTransform.SetParent(transform, false);
            filter = part.AddComponent<MeshFilter>();
            meshRenderer = part.AddComponent<MeshRenderer>();
            return partTransform;
        }

        private Color PickVariety()
        {
            if (Kind == UnitKind.Commander || Kind == UnitKind.Wolf)
            {
                return Color.white;
            }
            if (_traits.Varied)
            {
                var tint = Color.Lerp(_traits.TintA, _traits.TintB, _system.NextRandom());
                float shade = 1f + (_system.NextRandom() * 2f - 1f) * _traits.TintValue;
                return new Color(tint.r * shade, tint.g * shade, tint.b * shade, 1f);
            }
            float spread = _style.Rust ? 1f : 0.6f;
            float value = 1f + (_system.NextRandom() * 2f - 1f) * _varietyValue * spread;
            float warmth = (_system.NextRandom() * 2f - 1f) * _varietyWarmth * spread;
            return new Color(value * (1f + warmth), value, value * (1f - warmth * 1.5f), 1f);
        }

        private float Stretch()
        {
            float pitchCos = Mathf.Cos((CardView.Pitch - _tiltDegrees) * Mathf.Deg2Rad);
            return 1f + _foreshortening * (1f / Mathf.Max(0.35f, pitchCos) - 1f);
        }

        private float LieRest()
        {
            return _lieHeight + Mathf.Abs(Mathf.Sin(_lieTwist * Mathf.Deg2Rad)) * _assets.BodySize.x * 0.5f;
        }

        private float PatchWidth()
        {
            return Mathf.Min(_assets.BodySize.x, Height * 0.42f) * _patchWidth;
        }

        private Vector3 LyingCenter()
        {
            var head = Quaternion.Euler(0f, _lieYaw, 0f) * Vector3.forward;
            return transform.position + head * (Height * 0.45f) + Vector3.up * 0.2f;
        }

        private float NextSign()
        {
            return _system.NextRandom() < 0.5f ? -1f : 1f;
        }

        private float Range(Vector2 range)
        {
            return Mathf.Lerp(range.x, range.y, _system.NextRandom());
        }

        private static float EaseOut(float t)
        {
            float inverse = 1f - Mathf.Clamp01(t);
            return 1f - inverse * inverse * inverse;
        }

        private static float EaseInOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static bool Matches(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.002f;
        }

        private static Color Unpurple(Color color)
        {
            Color.RGBToHSV(color, out var hue, out var saturation, out var value);
            if (saturation > 0.06f && hue > 0.69f && hue < 0.94f)
            {
                return new Color(value, value, value, color.a);
            }
            return color;
        }
    }
}
