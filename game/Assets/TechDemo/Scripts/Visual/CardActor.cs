using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class CardActor : MonoBehaviour
    {
        private const float HalfPi = Mathf.PI * 0.5f;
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
        [SerializeField] private float _flashIntensity = 1.3f;
        [SerializeField] private float _flashBoost = 2.5f;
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

        private CardSystem _system;
        private CardKindAssets _assets;
        private CardKindStyle _style;
        private Transform _root;
        private Transform _card;
        private Transform _shadow;
        private Transform _blob;
        private MeshFilter _cardFilter;
        private MeshFilter _shadowFilter;
        private MeshFilter _blobFilter;
        private MeshRenderer _cardRenderer;
        private MeshRenderer _shadowRenderer;
        private MeshRenderer _blobRenderer;
        private MaterialPropertyBlock _block;
        private Material _material;
        private Color _baseColor = Color.white;
        private Color _variety = Color.white;
        private Color _glow = Color.black;
        private bool _hasGlow;
        private bool _blockActive;
        private bool _blockDirty;
        private bool _built;
        private bool _dead;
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
        private float _phase;
        private float _facing = 1f;
        private float _facingTarget = 1f;
        private bool _snapFacing;
        private float _breathPhase;
        private float _breathRate = 2.2f;
        private float _lift;
        private float _attackTime = -1f;
        private Vector3 _attackDirection = Vector3.right;
        private float _attackSide = 1f;
        private float _hitTime = -1f;
        private Vector3 _hitDirection = Vector3.right;
        private float _hitStrength = 1f;
        private float _hitSide = 1f;
        private float _flash;
        private Vector3 _poseOffset;
        private Quaternion _poseRotation = Quaternion.identity;
        private float _poseMirror = 1f;

        public UnitKind Kind { get; private set; }

        public float Height { get; private set; } = 1.8f;

        public bool IsDead => _dead;

        public int Facing => _facingTarget >= 0f ? 1 : -1;

        public Vector3 Center => transform.position + _poseOffset + Vector3.up * (Height * 0.5f);

        internal int SystemIndex { get; set; } = -1;

        public void Setup(UnitKind kind, DemoContext context)
        {
            Kind = kind;
            _system = CardSystem.Ensure(context);
            _assets = _system.Assets(kind);
            _style = _assets.Style;
            Height = _assets.Height;
            _root = transform;
            _tilt = Quaternion.Euler(_tiltDegrees, 0f, 0f);
            _shadowLean = Quaternion.Euler(_shadowLeanDegrees, 0f, 0f);
            _breathPhase = _system.NextRandom() * Mathf.PI * 2f;
            _breathRate = Mathf.PI * 2f / Mathf.Lerp(2.4f, 3.4f, _system.NextRandom());
            _variety = PickVariety();
            EnsureParts();
            _cardFilter.sharedMesh = _assets.CardMesh;
            _shadowFilter.sharedMesh = _assets.CardMesh;
            _shadowRenderer.sharedMaterial = _assets.BaseMaterial;
            _blobFilter.sharedMesh = _system.BlobMesh;
            _blobRenderer.sharedMaterial = _system.BlobMaterial;
            _built = true;
            ResetForReuse();
            if (isActiveAndEnabled)
            {
                _system.Register(this);
            }
        }

        public void SetMotion(Vector3 velocity, float maxSpeed)
        {
            _motionFrame = Time.frameCount;
            ApplyMotion(velocity, maxSpeed);
        }

        public void Face(Vector3 direction)
        {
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
        }

        public void PlayAttack(Vector3 direction)
        {
            if (_dead)
            {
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
        }

        public void PlayHit(Vector3 direction, float strength)
        {
            if (_dead)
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
            _flash = 1f;
            _blockDirty = true;
        }

        public void PlayDeath(Vector3 impulse, bool shatter)
        {
            if (_dead || !_built)
            {
                return;
            }
            _dead = true;
            _attackTime = -1f;
            _hitTime = -1f;
            _flash = 0f;
            _blockDirty = false;
            if (_blockActive)
            {
                _cardRenderer.SetPropertyBlock(null);
                _blockActive = false;
            }
            SetVisible(false);
            _system.SpawnDeath(_assets, _material, _root.position + _poseOffset, _poseRotation, _poseMirror, impulse, shatter, _facingTarget);
        }

        public void SetTint(Color tint)
        {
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
                _cardRenderer.sharedMaterial = material;
            }
            _baseColor = _assets.TintColor(tint);
            if (_blockActive && !_assets.Emission)
            {
                _blockDirty = true;
            }
        }

        public void SetGlow(Color color)
        {
            color = Unpurple(color);
            bool has = color.r > 0.002f || color.g > 0.002f || color.b > 0.002f;
            if (has == _hasGlow && (!has || Matches(color, _glow)))
            {
                return;
            }
            _hasGlow = has;
            _glow = has ? new Color(color.r, color.g, color.b, 1f) : Color.black;
            _blockDirty = true;
        }

        public void ResetForReuse()
        {
            _dead = false;
            _lift = 0f;
            _attackTime = -1f;
            _hitTime = -1f;
            _flash = 0f;
            _speed = 0f;
            _maxSpeed = 1f;
            _speed01 = 0f;
            _targetSpeed01 = 0f;
            _lean = 0f;
            _targetLean = 0f;
            _phase = 0f;
            _facing = 1f;
            _facingTarget = 1f;
            _snapFacing = true;
            _motionFrame = -100;
            _glow = Color.black;
            _hasGlow = false;
            _blockDirty = false;
            _poseOffset = Vector3.zero;
            _poseMirror = 1f;
            if (!_built)
            {
                return;
            }
            _lastRoot = _root.position;
            _poseRotation = CardView.Yaw * _tilt;
            _material = _assets.TintMaterial(_variety);
            _baseColor = _assets.TintColor(_variety);
            _cardRenderer.sharedMaterial = _material;
            _cardRenderer.SetPropertyBlock(null);
            _blockActive = false;
            SetVisible(true);
            Tick(0f, Time.time);
        }

        internal void Tick(float dt, float time)
        {
            if (_dead)
            {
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
            float blend = 1f - Mathf.Exp(-12f * dt);
            _speed01 += (_targetSpeed01 - _speed01) * blend;
            _lean += (_targetLean - _lean) * blend;
            if (_facing != _facingTarget)
            {
                _facing = Mathf.MoveTowards(_facing, _facingTarget, dt * 2f / Mathf.Max(0.01f, _turnSeconds));
            }
            float width = Mathf.Sin(_facing * HalfPi);
            if (width > -MinWidth && width < MinWidth)
            {
                width = _facingTarget >= 0f ? MinWidth : -MinWidth;
            }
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
            float gait = Mathf.Clamp01(_speed01 * 2.5f);
            float hop = Mathf.Clamp01((_speed01 - 0.55f) * 2.2f);
            float bob = (_walkBob + _runHop * hop * _style.Hop) * heightScale * _style.Bob * gait * step;
            float land = 1f - step;
            land *= land;
            land *= land;
            float footSquash = _footSquash * _style.Squash * gait * land;
            float idle = 1f - gait;
            float breath = _breathAmount * _style.Breath * idle * Mathf.Sin(time * _breathRate + _breathPhase);
            float scaleX = 1f + footSquash * 0.5f;
            float scaleY = (1f + breath) * (1f - footSquash) * turnSquash;
            float roll = _lean + _swayDegrees * _style.Sway * gait * wave + _idleSwayDegrees * idle * Mathf.Sin(time * _breathRate * 0.41f + _breathPhase * 1.7f);
            var offset = Vector3.zero;
            if (_attackTime >= 0f)
            {
                _attackTime += dt;
                AttackPose(heightScale, ref offset, ref roll, ref scaleX, ref scaleY);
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
            float pitchCos = Mathf.Cos((CardView.Pitch - _tiltDegrees) * Mathf.Deg2Rad);
            float stretch = 1f + _foreshortening * (1f / Mathf.Max(0.35f, pitchCos) - 1f);
            var position = rootPosition + offset;
            position.y += bob + _lift;
            var cardRotation = CardView.Yaw * _tilt * Quaternion.Euler(0f, 0f, roll);
            _card.SetPositionAndRotation(position, cardRotation);
            _card.localScale = new Vector3(width * scaleX, scaleY * stretch, 1f);
            _shadow.SetPositionAndRotation(position + CardView.LightFlat * _shadowOffset, CardView.ShadowYaw * _shadowLean * Quaternion.Euler(0f, 0f, roll * CardView.ShadowRoll));
            _shadow.localScale = new Vector3(width * scaleX * CardView.ShadowMirror, scaleY, 1f);
            float shrink = 1f / (1f + (_lift + bob) * _blobLift);
            _blob.SetPositionAndRotation(new Vector3(rootPosition.x + offset.x, rootPosition.y + _blobHeight, rootPosition.z + offset.z), Quaternion.identity);
            _blob.localScale = new Vector3(_assets.BlobWidth * shrink, 1f, _assets.BlobDepth * shrink);
            _poseOffset = position - rootPosition;
            _poseRotation = cardRotation;
            _poseMirror = width >= 0f ? 1f : -1f;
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

        private void AttackPose(float heightScale, ref Vector3 offset, ref float roll, ref float scaleX, ref float scaleY)
        {
            float pace = _style.AttackPace;
            float windup = Mathf.Max(0.01f, _windupSeconds * pace);
            float lunge = Mathf.Max(0.01f, _lungeSeconds * pace);
            float recover = Mathf.Max(0.01f, _recoverSeconds * pace);
            float t = _attackTime;
            float push;
            float lean;
            float squash;
            float stretch;
            if (t < windup)
            {
                float k = EaseOut(t / windup);
                push = -0.25f * k;
                lean = _windupLean * k;
                squash = _windupSquash * k;
                stretch = 0f;
            }
            else if (t < windup + lunge)
            {
                float k = EaseOut((t - windup) / lunge);
                push = Mathf.Lerp(-0.25f, 1f, k);
                lean = Mathf.Lerp(_windupLean, -_lungeLean, k);
                squash = _windupSquash * (1f - k);
                stretch = _lungeStretch * k;
            }
            else if (t < windup + lunge + recover)
            {
                float k = EaseInOut((t - windup - lunge) / recover);
                push = 1f - k;
                lean = -_lungeLean * (1f - k);
                squash = 0f;
                stretch = _lungeStretch * (1f - k);
            }
            else
            {
                _attackTime = -1f;
                return;
            }
            offset += _attackDirection * (push * _lungeDistance * heightScale);
            roll += lean * _attackSide;
            scaleX *= (1f + squash * 0.5f) * (1f + stretch);
            scaleY *= (1f - squash) * (1f - stretch * 0.45f);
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
            float flash = t < _flashSeconds ? 1f : Mathf.Max(0f, 1f - (t - _flashSeconds) / Mathf.Max(0.001f, _flashFadeSeconds));
            if (flash != _flash)
            {
                _flash = flash;
                _blockDirty = true;
            }
            if (t >= _hitRecoverSeconds && flash <= 0f)
            {
                _hitTime = -1f;
            }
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
                    _blockActive = false;
                }
                return;
            }
            _block.Clear();
            if (_assets.Emission)
            {
                var emission = _glow;
                if (flashing)
                {
                    float amount = _flashIntensity * _flash;
                    emission.r += amount;
                    emission.g += amount;
                    emission.b += amount;
                    if (_assets.HasMask)
                    {
                        _block.SetTexture(EmissionMapId, Texture2D.whiteTexture);
                    }
                }
                _block.SetColor(EmissionColorId, emission);
            }
            else
            {
                float boost = 1f + _flashBoost * _flash;
                var color = new Color(_baseColor.r * boost + _glow.r * 0.35f, _baseColor.g * boost + _glow.g * 0.35f, _baseColor.b * boost + _glow.b * 0.35f, _baseColor.a);
                _block.SetColor(BaseColorId, color);
            }
            _cardRenderer.SetPropertyBlock(_block);
            _blockActive = true;
        }

        private void SetVisible(bool visible)
        {
            bool card = visible && _assets != null && _assets.BaseMaterial != null;
            _cardRenderer.enabled = card;
            _shadowRenderer.enabled = card;
            _blobRenderer.enabled = visible && _system != null && _system.BlobMaterial != null;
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
            float spread = _style.Rust ? 1f : 0.6f;
            float value = 1f + (_system.NextRandom() * 2f - 1f) * _varietyValue * spread;
            float warmth = (_system.NextRandom() * 2f - 1f) * _varietyWarmth * spread;
            return new Color(value * (1f + warmth), value, value * (1f - warmth * 1.5f), 1f);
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

        public bool IsLying { get; private set; }

        public void SetLying(bool lying)
        {
            IsLying = lying;
        }

        public void PlayRise(float seconds)
        {
            IsLying = false;
        }
    }
}
