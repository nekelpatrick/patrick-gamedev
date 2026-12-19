using System;
using System.Collections.Generic;
using PatrickGamedev.Core;
using PatrickGamedev.Core.Animation;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TechDemo
{
    [DefaultExecutionOrder(51)]
    public sealed class ModelSystem : MonoBehaviour
    {
        private const int SampleRate = 30;
        private const int MaxSamples = 240;

        [SerializeField] private int _corpsesPerKind = 10;
        [SerializeField] private int _simulatingCap = 12;
        [SerializeField] private int _ragdollLayer = 0;
        [SerializeField] private float _heightShare = 0.92f;
        [SerializeField] private float _heroHeightShare = 1f;
        [SerializeField] private Vector2 _scaleRange = new Vector2(0.8f, 1.6f);
        [SerializeField] private float _massPerStyle = 72f;
        [SerializeField] private float _turnDegrees = 600f;
        [SerializeField] private float _attackTurnDegrees = 1100f;
        [SerializeField] private float _fade = 0.16f;
        [SerializeField] private float _attackFade = 0.06f;
        [SerializeField] private Vector2 _walkThresholds = new Vector2(0.45f, 0.2f);
        [SerializeField] private float _runShare = 0.55f;
        [SerializeField] private Vector2 _walkRateRange = new Vector2(0.6f, 1.8f);
        [SerializeField] private Vector2 _runRateRange = new Vector2(0.7f, 1.6f);
        [SerializeField] private float _lurchRateMax = 3.5f;
        [SerializeField] private Vector2 _strikeRateRange = new Vector2(0.6f, 2.2f);
        [SerializeField] private Vector2 _recoverRange = new Vector2(0.25f, 0.5f);
        [SerializeField] private float _defaultImpact = 0.14f;
        [SerializeField] private float _defaultHitShare = 0.42f;
        [SerializeField] private Vector2 _hitWindow = new Vector2(0.12f, 0.85f);
        [SerializeField] private float _defaultWalkSpeed = 1.5f;
        [SerializeField] private float _defaultRunSpeed = 4.2f;
        [SerializeField] private float _defaultShambleSpeed = 0.8f;
        [SerializeField] private float _flashHold = 0.06f;
        [SerializeField] private float _flashFade = 0.06f;
        [SerializeField] private float _flashBoost = 0.3f;
        [SerializeField] private float _flashCeiling = 1.3f;
        [SerializeField] private float _darkFlash = 0.55f;
        [SerializeField] private Color _flashTint = new Color(1f, 0.82f, 0.62f, 1f);
        [SerializeField] private float _glowShare = 0.35f;
        [SerializeField] private float _flinchRise = 0.04f;
        [SerializeField] private float _flinchHold = 0.06f;
        [SerializeField] private float _flinchDecay = 0.32f;
        [SerializeField] private float _flinchWeight = 0.8f;
        [SerializeField] private float _flinchSpeed = 1.4f;
        [SerializeField] private float _pushDegrees = 9f;
        [SerializeField] private float _liftDegrees = 0f;
        [SerializeField] private float _airborneLift = 0.05f;
        [SerializeField] private float _heldPoseShare = 0.35f;
        [SerializeField] private float _riseDepth = 0.55f;
        [SerializeField] private float _riseDustScale = 1f;
        [SerializeField] private float _maxLaunchSpeed = 9f;
        [SerializeField] private float _minLaunchUp = 1.6f;
        [SerializeField] private float _settleSpeed = 0.25f;
        [SerializeField] private float _settleSeconds = 0.4f;
        [SerializeField] private float _settleMax = 3f;
        [SerializeField] private float _holdSeconds = 6.5f;
        [SerializeField] private float _rustHoldSeconds = 2.2f;
        [SerializeField] private float _rustBurstDelay = 0.15f;
        [SerializeField] private float _sinkSeconds = 1.4f;
        [SerializeField] private float _sinkShare = 0.3f;
        [SerializeField] private Color _charColor = new Color(0.16f, 0.12f, 0.1f, 1f);
        [SerializeField] private float _charSeconds = 0.6f;
        [SerializeField] private float _riseSeconds = 1.9f;
        [SerializeField] private float _riseFromLieShare = 0.8f;
        [SerializeField] private int _liePoseCount = 3;
        [SerializeField] private float _liePush = 2.2f;
        [SerializeField] private float _lieSettleSeconds = 2.5f;
        [SerializeField] private float _layDownSeconds = 0.3f;
        [SerializeField] private float _uprightShare = 0.25f;
        [SerializeField] private int _corpseReserve = 3;
        [SerializeField] private float _quickSinkSeconds = 0.35f;
        [SerializeField] private float _freshCorpseSeconds = 0.6f;
        [SerializeField] private float _swordLength = 0.92f;
        [SerializeField] private float _gripInset = 0.04f;
        [SerializeField] private float _lanternDrop = 0.34f;
        [SerializeField] private Color _eyeColor = new Color(1f, 0.32f, 0.06f, 1f);
        [SerializeField] private float _eyeGlow = 6f;
        [SerializeField] private Vector3 _eyeFit = new Vector3(0.024f, 0.06f, 0.075f);
        [SerializeField] private float _eyeRadius = 0.017f;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static int _bakeCount;
        private readonly List<Object> _owned = new List<Object>(8);
        private Scene _bake;
        private GameObject _bakeGround;
        private ModelKind[] _kinds = Array.Empty<ModelKind>();
        private Stack<ModelRig>[] _spare = Array.Empty<Stack<ModelRig>>();
        private Stack<ModelCorpse>[] _free = Array.Empty<Stack<ModelCorpse>>();
        private ModelCorpse[] _active = Array.Empty<ModelCorpse>();
        private int _activeCount;
        private RagdollBudget _budget;
        private PhysicsMaterial _physicsMaterial;
        private Transform _pool;
        private CardSystem _cards;
        private AvatarMask _flinchMask;
        private Material _propMaterial;
        private Mesh _swordMesh;
        private Mesh _lanternMesh;
        private Mesh _eyeMesh;
        private Material _eyeMaterial;
        private uint _renderingLayers = 1u;
        private int _modelled;

        public float TurnDegrees => _turnDegrees;

        public float AttackTurnDegrees => _attackTurnDegrees;

        public float Fade => _fade;

        public float AttackFade => _attackFade;

        public Vector2 WalkThresholds => _walkThresholds;

        public float RunShare => _runShare;

        public Vector2 WalkRateRange => _walkRateRange;

        public Vector2 StrikeRateRange => _strikeRateRange;

        public Vector2 RecoverRange => _recoverRange;

        public float DefaultImpact => _defaultImpact;

        public float DefaultHitShare => _defaultHitShare;

        public float FlashHold => _flashHold;

        public float FlashFade => _flashFade;

        public float FlashSeconds => _flashHold + _flashFade;

        public float FlashBoost => _flashBoost;

        public float FlashCeiling => _flashCeiling;

        public float DarkFlashScale => _darkFlash;

        public float AirborneLift => _airborneLift;

        public AvatarMask FlinchMask => _flinchMask;

        public Color FlashTint => _flashTint;

        public float GlowShare => _glowShare;

        public float FlinchRise => _flinchRise;

        public float FlinchHold => _flinchHold;

        public float FlinchDecay => _flinchDecay;

        public float FlinchSeconds => _flinchRise + _flinchHold + _flinchDecay;

        public float FlinchWeight => _flinchWeight;

        public float FlinchSpeed => _flinchSpeed;

        public float PushDegrees => _pushDegrees;

        public float LiftDegrees => _liftDegrees;

        public float HeldPoseShare => _heldPoseShare;

        public float RiseDepth => _riseDepth;

        public float RiseSeconds => _riseSeconds;

        public float RiseFromLieShare => _riseFromLieShare;

        public float SettleSpeed => _settleSpeed;

        public float SettleSeconds => _settleSeconds;

        public float SettleMax => _settleMax;

        public float HoldSeconds => _holdSeconds;

        public float RustHoldSeconds => _rustHoldSeconds;

        public float RustBurstDelay => _rustBurstDelay;

        public float SinkSeconds => _sinkSeconds;

        public float SinkShare => _sinkShare;

        public Color CharColor => _charColor;

        public float CharSeconds => _charSeconds;

        public int ModelledKinds => _modelled;

        public int ActiveCorpses => _activeCount;

        public int SimulatingCorpses => _budget != null ? _budget.Count : 0;

        public int SimulatingCap => _simulatingCap;

        internal ModelCorpse ActiveCorpse(int index)
        {
            return index >= 0 && index < _activeCount ? _active[index] : null;
        }

        internal int FreeCorpses(UnitKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < _free.Length ? _free[index].Count : 0;
        }

        internal void SetCorpseTimes(float settleMax, float hold, float sink)
        {
            _settleMax = settleMax;
            _holdSeconds = hold;
            _rustHoldSeconds = hold;
            _sinkSeconds = sink;
        }

        public static ModelSystem Create(CardSystem cards)
        {
            var host = new GameObject("Models");
            host.transform.SetParent(cards.transform, false);
            var system = host.AddComponent<ModelSystem>();
            system.Build(cards);
            return system;
        }

        public ModelKind Kind(UnitKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < _kinds.Length ? _kinds[index] : null;
        }

        public bool Has(UnitKind kind)
        {
            return Kind(kind) != null;
        }

        public ModelBody Attach(UnitKind kind, Transform root, ModelBody current)
        {
            var data = ModelLibrary.Enabled ? Kind(kind) : null;
            if (current != null)
            {
                if (data != null && ReferenceEquals(current.Kind, data) && current.Rig != null)
                {
                    return current;
                }
                if (current.Rig != null)
                {
                    Object.Destroy(current.Rig.gameObject);
                }
            }
            if (data == null)
            {
                return null;
            }
            var stack = _spare[(int)kind];
            ModelRig rig = null;
            while (stack.Count > 0 && rig == null)
            {
                rig = stack.Pop();
            }
            if (rig == null)
            {
                rig = CreateRig(data, root, true);
                if (rig == null)
                {
                    return null;
                }
                rig.Player = new ClipPlayer(rig.Animator, data.Clips, data.Overlays, data.Human ? _flinchMask : null, "Model " + data.Kind);
            }
            return new ModelBody(this, data, rig, root);
        }

        public ModelCorpse SpawnCorpse(ModelBody body, Vector3 impulse, bool charred, bool rust)
        {
            var data = body.Kind;
            var corpse = TakeCorpse(data);
            if (corpse == null)
            {
                Crumble(data, body.Center);
                return null;
            }
            var launch = ModelMotionMath.Launch(impulse, data.Mass / _massPerStyle, _maxLaunchSpeed, _minLaunchUp);
            corpse.Spawn(body.Rig, launch, charred, rust);
            _budget.ReleaseStill();
            _budget.Admit(corpse);
            if (charred && _cards != null && _cards.Vfx != null)
            {
                _cards.Vfx.Play(VfxKind.Embers, corpse.Center, Vector3.up, 0.6f + 0.2f * data.Height);
            }
            return corpse;
        }

        public void RiseDust(Vector3 position, float height)
        {
            var vfx = _cards != null ? _cards.Vfx : null;
            if (vfx != null)
            {
                vfx.Play(VfxKind.RiseDust, new Vector3(position.x, position.y + 0.05f, position.z), Vector3.up, _riseDustScale * height / 1.8f);
            }
        }

        public void Crumble(ModelKind data, Vector3 center)
        {
            if (data.Rust)
            {
                RustBurst(center, data.Height);
                return;
            }
            var vfx = _cards != null ? _cards.Vfx : null;
            if (vfx != null)
            {
                vfx.Play(VfxKind.Dust, new Vector3(center.x, 0.05f, center.z), Vector3.up, 0.7f + 0.25f * data.Height);
            }
        }

        public void RustBurst(Vector3 center, float height)
        {
            var vfx = _cards != null ? _cards.Vfx : null;
            if (vfx == null)
            {
                return;
            }
            vfx.Play(VfxKind.Dust, new Vector3(center.x, 0.05f, center.z), Vector3.up, 0.6f + 0.25f * height);
            vfx.Play(VfxKind.RustFlakes, center, Vector3.up, 0.6f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = _activeCount - 1; i >= 0; i--)
            {
                if (!_active[i].Tick(dt, this))
                {
                    Retire(i);
                }
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _owned.Count; i++)
            {
                if (_owned[i] != null)
                {
                    Object.Destroy(_owned[i]);
                }
            }
            _owned.Clear();
        }

        private void Build(CardSystem cards)
        {
            _cards = cards;
            _renderingLayers = CardSystem.CardRenderingLayers;
            _budget = new RagdollBudget(Mathf.Max(1, _simulatingCap));
            int count = CardFactory.KindCount;
            _kinds = new ModelKind[count];
            _spare = new Stack<ModelRig>[count];
            _free = new Stack<ModelCorpse>[count];
            for (int i = 0; i < count; i++)
            {
                _spare[i] = new Stack<ModelRig>(2);
                _free[i] = new Stack<ModelCorpse>(_corpsesPerKind);
            }
            _active = new ModelCorpse[Mathf.Max(4, _corpsesPerKind * 2)];
            _pool = new GameObject("Model Pool").transform;
            _pool.SetParent(transform, false);
            if (!ModelLibrary.Enabled)
            {
                return;
            }
            _physicsMaterial = new PhysicsMaterial("Model Corpse");
            _physicsMaterial.dynamicFriction = 0.8f;
            _physicsMaterial.staticFriction = 0.9f;
            _physicsMaterial.bounciness = 0.02f;
            _physicsMaterial.frictionCombine = PhysicsMaterialCombine.Average;
            _physicsMaterial.bounceCombine = PhysicsMaterialCombine.Minimum;
            _owned.Add(_physicsMaterial);
            _flinchMask = BuildFlinchMask();
            _owned.Add(_flinchMask);
            for (int i = 0; i < count; i++)
            {
                try
                {
                    _kinds[i] = LoadKind((UnitKind)i);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("ModelSystem: the " + (UnitKind)i + " model could not load, it stays a card. " + exception.Message);
                    _kinds[i] = null;
                }
                if (_kinds[i] != null)
                {
                    _modelled++;
                }
            }
            CloseBake();
            int capacity = 0;
            for (int i = 0; i < count; i++)
            {
                capacity += _free[i].Count;
            }
            if (capacity > _active.Length)
            {
                _active = new ModelCorpse[capacity];
            }
        }

        private ModelKind LoadKind(UnitKind kind)
        {
            var prefab = ModelLibrary.LoadModel(kind);
            if (prefab == null)
            {
                return null;
            }
            var style = CardKindStyle.For(kind);
            var data = new ModelKind(kind, prefab);
            data.Rust = style.Rust;
            data.Tone = new ModelTone((_cards != null ? _cards.TeamTone(style.Rust) : Color.white) * CardKindTraits.BodyLift(kind) * CardKindTraits.BodyTint(kind), _owned, DrawOrder.Units);
            data.DarkFlash = CardKindTraits.DarkFlash(kind);
            data.Eyes = CardKindTraits.EmberEyes(kind);
            data.Prop = CardKindTraits.HeldProp(kind);
            data.ArmProp = CardKindTraits.ArmProp(kind);
            data.Shamble = CardKindTraits.For(kind).Gait == CardGait.Shamble;
            data.Mass = _massPerStyle * Mathf.Max(0.3f, style.Mass);
            data.Clips[ModelKind.IdleSlot] = ModelLibrary.LoadClip(kind, ModelLibrary.IdleClip);
            var shamble = data.Shamble ? ModelLibrary.LoadClip(kind, ModelLibrary.ShambleClip) : null;
            var walk = ModelLibrary.LoadClip(kind, ModelLibrary.WalkClip);
            data.Lurch = shamble != null && walk != null;
            data.Clips[ModelKind.WalkSlot] = shamble != null ? shamble : walk;
            data.Clips[ModelKind.RunSlot] = data.Lurch ? walk : ModelLibrary.LoadClip(kind, ModelLibrary.RunClip);
            data.Clips[ModelKind.AttackSlot] = ModelLibrary.LoadClip(kind, ModelLibrary.AttackClip(kind));
            data.Clips[ModelKind.HitSlot] = ModelLibrary.LoadClip(kind, ModelLibrary.HitClip);
            data.Overlays[ModelKind.FlinchOverlay] = data.Clips[ModelKind.HitSlot];
            if (data.Clips[ModelKind.IdleSlot] == null)
            {
                data.Clips[ModelKind.IdleSlot] = data.Clips[ModelKind.WalkSlot];
            }
            var probe = CreateRig(data, _pool, true);
            if (probe == null)
            {
                return null;
            }
            float modelHeight = MeasureHeight(probe);
            float share = CardOutline.Marks(kind) ? _heroHeightShare : _heightShare;
            data.Scale = Mathf.Clamp(style.Height * share / modelHeight, _scaleRange.x, _scaleRange.y);
            data.Height = modelHeight * data.Scale;
            probe.transform.localScale = Vector3.one * data.Scale;
            data.Human = probe.Animator != null && probe.Animator.isHuman;
            float heightScale = data.Height / 1.8f;
            data.WalkSpeed = (data.Shamble ? _defaultShambleSpeed : _defaultWalkSpeed) * heightScale;
            data.RunSpeed = (data.Lurch ? _defaultWalkSpeed : _defaultRunSpeed) * heightScale;
            data.RunRateMax = data.Lurch ? _lurchRateMax : _runRateRange.y;
            probe.Player = new ClipPlayer(probe.Animator, data.Clips, data.Overlays, data.Human ? _flinchMask : null, "Model " + kind);
            var culling = probe.Animator.cullingMode;
            probe.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Measure(data, probe);
            data.RunStart = data.Lurch ? ModelMotionMath.LurchStart(data.WalkSpeed, _walkRateRange.y) : ModelMotionMath.RunStart(data.WalkSpeed, data.RunSpeed, _walkRateRange.y, _runRateRange.x, _runShare);
            data.WalkRateMax = ModelMotionMath.WalkRateCeiling(data.RunStart, data.WalkSpeed, _walkRateRange.y);
            data.RunRateMin = ModelMotionMath.RunRateFloor(data.RunStart, data.RunSpeed, _runRateRange.x);
            Debug.Log("ModelSystem: " + kind + " height " + data.Height.ToString("0.00") + " walk " + data.WalkSpeed.ToString("0.00") + " run " + data.RunSpeed.ToString("0.00") + " run from " + data.RunStart.ToString("0.00") + " walk rate up to " + data.WalkRateMax.ToString("0.00") + " run rate down to " + data.RunRateMin.ToString("0.00"));
            Fit(data, probe);
            probe.Player.Play(ModelKind.IdleSlot, 0f, true);
            probe.Player.Evaluate(0f);
            var free = _free[(int)kind];
            for (int i = 0; i < _corpsesPerKind; i++)
            {
                var corpse = CreateCorpse(data);
                if (corpse == null)
                {
                    break;
                }
                free.Push(corpse);
            }
            if (free.Count > 0)
            {
                BakeLiePoses(data, probe, free.Peek());
            }
            probe.Animator.cullingMode = culling;
            probe.transform.localScale = Vector3.one;
            probe.gameObject.SetActive(false);
            _spare[(int)kind].Push(probe);
            return data;
        }

        private ModelRig CreateRig(ModelKind data, Transform parent, bool live = false)
        {
            var instance = Object.Instantiate(data.Prefab, parent, false);
            instance.name = data.Prefab.name;
            var rig = instance.GetComponent<ModelRig>();
            if (rig == null)
            {
                rig = instance.AddComponent<ModelRig>();
            }
            var animator = instance.GetComponent<Animator>();
            rig.Prop = Hold(data.Prop, instance.transform, animator, data.HandFit);
            rig.ArmProp = Hold(data.ArmProp, instance.transform, animator, data.ArmFit);
            rig.Cache(_renderingLayers, data.Tone);
            if (live && data.Eyes)
            {
                Eyes(rig, instance.transform, animator);
            }
            if (rig.Animator == null)
            {
                Object.Destroy(instance);
                Debug.LogWarning("ModelSystem: the " + data.Kind + " model has no Animator on its root, it stays a card.");
                return null;
            }
            rig.Animator.applyRootMotion = false;
            return rig;
        }

        private ModelCorpse CreateCorpse(ModelKind data)
        {
            var rig = CreateRig(data, _pool);
            if (rig == null)
            {
                return null;
            }
            var host = rig.gameObject;
            host.name = data.Prefab.name + " Corpse";
            host.transform.localScale = Vector3.one * data.Scale;
            var animator = rig.Animator;
            var bones = HumanoidBoneMap.FromAnimator(animator);
            animator.enabled = false;
            HumanoidRagdoll ragdoll = null;
            if (bones.Complete)
            {
                var settings = RagdollSettings.Default.WithMass(data.Mass).WithMaterial(_physicsMaterial, _ragdollLayer);
                ragdoll = HumanoidRagdoll.Build(host.transform, bones, settings);
            }
            Rigidbody single = null;
            Collider singleCollider = null;
            if (ragdoll == null)
            {
                single = host.AddComponent<Rigidbody>();
                single.mass = data.Mass;
                single.isKinematic = true;
                single.interpolation = RigidbodyInterpolation.Interpolate;
                var box = host.AddComponent<BoxCollider>();
                float height = data.Height / Mathf.Max(0.01f, data.Scale);
                box.center = new Vector3(0f, height * 0.5f, 0f);
                box.size = new Vector3(height * 0.3f, height, height * 0.22f);
                box.sharedMaterial = _physicsMaterial;
                box.enabled = false;
                singleCollider = box;
            }
            var corpse = new ModelCorpse(data, rig, ragdoll, single, singleCollider);
            corpse.Configure(_layDownSeconds, _uprightShare);
            corpse.Despawn();
            return corpse;
        }

        private ModelCorpse TakeCorpse(ModelKind data)
        {
            var stack = _free[(int)data.Kind];
            ModelCorpse corpse = null;
            if (stack.Count > 0)
            {
                corpse = stack.Pop();
            }
            else
            {
                int retiree = Retiree(data, _freshCorpseSeconds);
                if (retiree < 0)
                {
                    return null;
                }
                var old = _active[retiree];
                Crumble(old.Kind, old.Center);
                Retire(retiree);
                corpse = stack.Pop();
            }
            if (_activeCount == _active.Length)
            {
                Array.Resize(ref _active, _active.Length * 2);
            }
            _active[_activeCount] = corpse;
            _activeCount++;
            if (stack.Count < _corpseReserve)
            {
                SinkOldestResting(data);
            }
            return corpse;
        }

        private int Retiree(ModelKind data, float freshSeconds)
        {
            int sinking = -1;
            float deepest = -1f;
            int resting = -1;
            float restingAge = -1f;
            int other = -1;
            float otherAge = -1f;
            for (int i = 0; i < _activeCount; i++)
            {
                var candidate = _active[i];
                if (!ReferenceEquals(candidate.Kind, data))
                {
                    continue;
                }
                switch (candidate.State)
                {
                    case ModelCorpseState.Sinking:
                        if (candidate.SinkAge > deepest)
                        {
                            deepest = candidate.SinkAge;
                            sinking = i;
                        }
                        break;
                    case ModelCorpseState.Resting:
                        if (candidate.Age > restingAge)
                        {
                            restingAge = candidate.Age;
                            resting = i;
                        }
                        break;
                    default:
                        if (candidate.Age >= freshSeconds && candidate.Age > otherAge)
                        {
                            otherAge = candidate.Age;
                            other = i;
                        }
                        break;
                }
            }
            if (sinking >= 0)
            {
                return sinking;
            }
            return resting >= 0 ? resting : other;
        }

        private void SinkOldestResting(ModelKind data)
        {
            int oldest = -1;
            float age = -1f;
            for (int i = 0; i < _activeCount; i++)
            {
                var candidate = _active[i];
                if (ReferenceEquals(candidate.Kind, data) && candidate.State == ModelCorpseState.Resting && candidate.Age > age)
                {
                    age = candidate.Age;
                    oldest = i;
                }
            }
            if (oldest >= 0)
            {
                _active[oldest].SinkNow(_quickSinkSeconds);
            }
        }

        private static AvatarMask BuildFlinchMask()
        {
            var mask = new AvatarMask();
            mask.name = "Model Flinch";
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head
                    || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            return mask;
        }

        private Transform Hold(ModelProp prop, Transform root, Animator animator, Pose? fit)
        {
            if (prop == ModelProp.None || animator == null || !animator.isHuman)
            {
                return null;
            }
            if (ModelGear.Fitted(prop))
            {
                return Wear(prop, root, animator, fit);
            }
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var forearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (hand == null || forearm == null)
            {
                return null;
            }
            var mesh = PropMesh(prop);
            var material = PropMaterial();
            if (mesh == null || material == null)
            {
                return null;
            }
            var fingers = ModelGear.Fingers(hand, forearm);
            var host = new GameObject(prop == ModelProp.Sword ? "Held Sword" : "Held Lantern");
            var place = host.transform;
            place.SetParent(hand, false);
            float scale = root.lossyScale.x / Mathf.Max(1e-4f, hand.lossyScale.x);
            place.localScale = new Vector3(scale, scale, scale);
            if (prop == ModelProp.Sword)
            {
                var forward = root.forward;
                var blade = forward - fingers * Vector3.Dot(forward, fingers);
                if (blade.sqrMagnitude < 1e-4f)
                {
                    blade = root.up;
                }
                blade.Normalize();
                place.SetPositionAndRotation(hand.position + fingers * _gripInset * root.lossyScale.x, Quaternion.LookRotation(Vector3.Cross(blade, fingers), blade));
            }
            else
            {
                var hang = -fingers;
                var side = Vector3.Cross(hang, root.forward);
                if (side.sqrMagnitude < 1e-4f)
                {
                    side = root.right;
                }
                place.SetPositionAndRotation(hand.position + fingers * _lanternDrop * root.lossyScale.x, Quaternion.LookRotation(Vector3.Cross(side.normalized, hang), hang));
            }
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            host.AddComponent<MeshRenderer>().sharedMaterial = material;
            return place;
        }

        private static Transform Wear(ModelProp prop, Transform root, Animator animator, Pose? fit)
        {
            var bone = animator.GetBoneTransform(ModelGear.Bone(prop));
            var source = ModelLibrary.LoadProp(prop);
            var filter = source != null ? source.GetComponentInChildren<MeshFilter>() : null;
            var look = source != null ? source.GetComponentInChildren<MeshRenderer>() : null;
            if (bone == null || filter == null || filter.sharedMesh == null || look == null || look.sharedMaterial == null)
            {
                return null;
            }
            var host = new GameObject("Held " + ModelLibrary.PropName(prop));
            var place = host.transform;
            place.SetParent(bone, false);
            float scale = root.lossyScale.x / Mathf.Max(1e-4f, bone.lossyScale.x);
            place.localScale = new Vector3(scale, scale, scale);
            if (fit.HasValue)
            {
                place.SetLocalPositionAndRotation(fit.Value.position, fit.Value.rotation);
            }
            else if (ModelGear.Place(prop, animator, root, out var position, out var rotation))
            {
                place.SetPositionAndRotation(position, rotation);
            }
            host.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            host.AddComponent<MeshRenderer>().sharedMaterial = look.sharedMaterial;
            return place;
        }

        private static void Fit(ModelKind data, ModelRig rig)
        {
            var player = rig.Player;
            if (!data.Human || player == null)
            {
                return;
            }
            var root = rig.transform;
            if (rig.Prop != null && ModelGear.Fitted(data.Prop))
            {
                bool aim = data.Prop == ModelProp.Crossbow && data.AimTime >= 0f && player.Has(ModelKind.AttackSlot);
                Freeze(player, aim ? ModelKind.AttackSlot : ModelKind.IdleSlot, aim ? data.AimTime : 0f);
                if (ModelGear.Place(data.Prop, rig.Animator, root, out var position, out var rotation))
                {
                    rig.Prop.SetPositionAndRotation(position, rotation);
                    data.HandFit = new Pose(rig.Prop.localPosition, rig.Prop.localRotation);
                }
            }
            if (rig.ArmProp != null)
            {
                Freeze(player, ModelKind.IdleSlot, 0f);
                if (ModelGear.Place(data.ArmProp, rig.Animator, root, out var position, out var rotation))
                {
                    rig.ArmProp.SetPositionAndRotation(position, rotation);
                    data.ArmFit = new Pose(rig.ArmProp.localPosition, rig.ArmProp.localRotation);
                }
            }
        }

        private static void Freeze(ClipPlayer player, int slot, float time)
        {
            if (!player.Has(slot))
            {
                return;
            }
            player.Play(slot, 0f, true);
            player.SetSpeed(slot, 0f);
            player.Seek(slot, time);
            player.Evaluate(0f);
            player.SetSpeed(slot, 1f);
        }

        private Mesh PropMesh(ModelProp prop)
        {
            if (prop == ModelProp.Sword)
            {
                if (_swordMesh == null)
                {
                    _swordMesh = BuildSword(new MeshBuilder(), _swordLength);
                    _owned.Add(_swordMesh);
                }
                return _swordMesh;
            }
            if (prop == ModelProp.Lantern)
            {
                if (_lanternMesh == null)
                {
                    _lanternMesh = HangingLantern.BuildLampMesh(new MeshBuilder());
                    _owned.Add(_lanternMesh);
                }
                return _lanternMesh;
            }
            return null;
        }

        private Material PropMaterial()
        {
            if (_propMaterial == null)
            {
                _propMaterial = Resources.Load<Material>(DemoPaths.IronMaterial);
            }
            return _propMaterial;
        }

        private void Eyes(ModelRig rig, Transform root, Animator animator)
        {
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            var mesh = EyeMesh();
            var material = EyeMaterial();
            if (head == null || mesh == null || material == null)
            {
                return;
            }
            var local = root.InverseTransformPoint(head.position);
            var height = Mathf.Max(0.1f, local.y);
            var host = new GameObject("Ember Eyes");
            var place = host.transform;
            place.SetPositionAndRotation(root.TransformPoint(local + new Vector3(0f, _eyeFit.y * height, _eyeFit.z * height)), root.rotation);
            place.localScale = Vector3.one * (height * root.lossyScale.x);
            place.SetParent(head, true);
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderingLayerMask = _renderingLayers;
            rig.Attach(renderer);
        }

        private Mesh EyeMesh()
        {
            if (_eyeMesh == null)
            {
                var builder = new MeshBuilder();
                builder.Begin(1);
                builder.Rock(new Vector3(-_eyeFit.x, 0f, 0f), Vector3.one * _eyeRadius, 1, 0f, 0f);
                builder.Rock(new Vector3(_eyeFit.x, 0f, 0f), Vector3.one * _eyeRadius, 2, 0f, 0f);
                _eyeMesh = builder.ToMesh("Ember Eyes");
                _owned.Add(_eyeMesh);
            }
            return _eyeMesh;
        }

        private Material EyeMaterial()
        {
            if (_eyeMaterial == null)
            {
                var source = Resources.Load<Material>(DemoPaths.Materials + "FxGlow");
                if (source == null)
                {
                    return null;
                }
                _eyeMaterial = new Material(source);
                _eyeMaterial.name = "Ember Eyes";
                _eyeMaterial.SetTexture(BaseMapId, null);
                _eyeMaterial.SetColor(BaseColorId, new Color(_eyeColor.r * _eyeGlow, _eyeColor.g * _eyeGlow, _eyeColor.b * _eyeGlow, 1f));
                _owned.Add(_eyeMaterial);
            }
            return _eyeMaterial;
        }

        public static Mesh BuildSword(MeshBuilder mesh, float length)
        {
            float blade = Mathf.Max(0.3f, length - 0.28f);
            mesh.Begin(1);
            mesh.Tile(0.3f);
            mesh.Box(new Vector3(0f, -0.02f, 0f), new Vector3(0.034f, 0.17f, 0.034f), true);
            mesh.Box(new Vector3(0f, -0.125f, 0f), new Vector3(0.052f, 0.045f, 0.052f), true);
            mesh.Box(new Vector3(0f, 0.08f, 0f), new Vector3(0.24f, 0.03f, 0.04f), true);
            mesh.Box(new Vector3(0f, 0.095f + blade * 0.5f, 0f), new Vector3(0.05f, blade, 0.012f), true);
            mesh.Spike(new Vector3(0f, 0.095f + blade, 0f), Vector3.up, 0.09f, 0.03f, 0.002f, 4, Mathf.PI * 0.25f, false);
            return mesh.ToMesh("Held Sword");
        }

        private void Retire(int index)
        {
            var corpse = _active[index];
            _budget.Release(corpse);
            corpse.Despawn();
            _activeCount--;
            _active[index] = _active[_activeCount];
            _active[_activeCount] = null;
            _free[(int)corpse.Kind.Kind].Push(corpse);
        }

        private void Measure(ModelKind data, ModelRig rig)
        {
            var animator = rig.Animator;
            if (animator == null || !animator.isHuman)
            {
                return;
            }
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hips == null || leftFoot == null || rightFoot == null || leftHand == null || rightHand == null)
            {
                return;
            }
            var culling = animator.cullingMode;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var player = rig.Player;
            var root = rig.transform;
            var left = new float[MaxSamples];
            var right = new float[MaxSamples];
            float speed = StrideSpeed(player, ModelKind.WalkSlot, root, hips, leftFoot, rightFoot, left, right);
            float heightScale = data.Height / 1.8f;
            if (speed > 0.25f * heightScale && speed < 4f * heightScale)
            {
                data.WalkSpeed = speed;
            }
            speed = StrideSpeed(player, ModelKind.RunSlot, root, hips, leftFoot, rightFoot, left, right);
            if (speed > (data.Lurch ? 0.25f : 1.2f) * heightScale && speed < 10f * heightScale)
            {
                data.RunSpeed = speed;
            }
            if (data.RunSpeed < data.WalkSpeed * 1.3f)
            {
                data.RunSpeed = data.WalkSpeed * 1.3f;
            }
            data.HitTime = HitTime(player, ModelKind.AttackSlot, root, hips, leftHand, rightHand);
            if (data.Prop == ModelProp.Crossbow)
            {
                Aim(data, player, root, hips, leftHand, rightHand);
            }
            data.Measured = true;
            animator.cullingMode = culling;
        }

        private static void Aim(ModelKind data, ClipPlayer player, Transform root, Transform hips, Transform leftHand, Transform rightHand)
        {
            if (!player.Has(ModelKind.AttackSlot))
            {
                return;
            }
            float length = player.Length(ModelKind.AttackSlot);
            int count = Mathf.Clamp(Mathf.RoundToInt(length * SampleRate), 8, MaxSamples);
            float step = length / count;
            var leftSamples = new Vector3[count];
            var rightSamples = new Vector3[count];
            player.Play(ModelKind.AttackSlot, 0f, true);
            player.SetSpeed(ModelKind.AttackSlot, 0f);
            var inverse = Quaternion.Inverse(root.rotation);
            for (int i = 0; i < count; i++)
            {
                player.Seek(ModelKind.AttackSlot, i * step);
                player.Evaluate(0f);
                leftSamples[i] = inverse * (leftHand.position - hips.position);
                rightSamples[i] = inverse * (rightHand.position - hips.position);
            }
            player.SetSpeed(ModelKind.AttackSlot, 1f);
            if (!ModelMotionMath.AimWindow(leftSamples, rightSamples, count, data.Height * ModelGear.AimLift, data.Height * ModelGear.AimReach, out int from, out int to))
            {
                return;
            }
            data.AimYaw = ModelMotionMath.AimYaw(leftSamples, rightSamples, from, to);
            data.AimTime = (from + to) * 0.5f * step;
            data.HitTime = Mathf.Max(step, to * step);
        }

        private static float StrideSpeed(ClipPlayer player, int slot, Transform root, Transform hips, Transform leftFoot, Transform rightFoot, float[] left, float[] right)
        {
            if (!player.Has(slot))
            {
                return 0f;
            }
            float length = player.Length(slot);
            int count = Mathf.Clamp(Mathf.RoundToInt(length * SampleRate), 8, MaxSamples);
            float step = length / count;
            player.Play(slot, 0f, true);
            player.SetSpeed(slot, 0f);
            var inverse = Quaternion.Inverse(root.rotation);
            for (int i = 0; i < count; i++)
            {
                player.Seek(slot, i * step);
                player.Evaluate(0f);
                left[i] = (inverse * (leftFoot.position - hips.position)).z;
                right[i] = (inverse * (rightFoot.position - hips.position)).z;
            }
            player.SetSpeed(slot, 1f);
            return ModelMotionMath.StanceSpeed(left, right, count, step);
        }

        private float HitTime(ClipPlayer player, int slot, Transform root, Transform hips, Transform leftHand, Transform rightHand)
        {
            if (!player.Has(slot))
            {
                return -1f;
            }
            var clip = player.Clip(slot);
            var events = clip.events;
            float marked = -1f;
            for (int i = 0; i < events.Length; i++)
            {
                var name = events[i].functionName;
                if (name != null && name.IndexOf("hit", StringComparison.OrdinalIgnoreCase) >= 0 && (marked < 0f || events[i].time < marked))
                {
                    marked = events[i].time;
                }
            }
            if (marked > 0f)
            {
                return marked;
            }
            float length = player.Length(slot);
            int count = Mathf.Clamp(Mathf.RoundToInt(length * SampleRate), 8, MaxSamples);
            float step = length / count;
            var leftSamples = new Vector3[count];
            var rightSamples = new Vector3[count];
            player.Play(slot, 0f, true);
            player.SetSpeed(slot, 0f);
            var inverse = Quaternion.Inverse(root.rotation);
            for (int i = 0; i < count; i++)
            {
                player.Seek(slot, i * step);
                player.Evaluate(0f);
                leftSamples[i] = inverse * (leftHand.position - hips.position);
                rightSamples[i] = inverse * (rightHand.position - hips.position);
            }
            player.SetSpeed(slot, 1f);
            int from = Mathf.FloorToInt(count * _hitWindow.x);
            int to = Mathf.CeilToInt(count * _hitWindow.y);
            int leftPeak = ModelMotionMath.PeakSpeed(leftSamples, count, from, to);
            int rightPeak = ModelMotionMath.PeakSpeed(rightSamples, count, from, to);
            float leftSpeed = leftPeak > 0 ? (leftSamples[leftPeak] - leftSamples[leftPeak - 1]).sqrMagnitude : -1f;
            float rightSpeed = rightPeak > 0 ? (rightSamples[rightPeak] - rightSamples[rightPeak - 1]).sqrMagnitude : -1f;
            int peak = rightSpeed >= leftSpeed ? rightPeak : leftPeak;
            return peak > 0 ? peak * step : -1f;
        }

        private static float MeasureHeight(ModelRig rig)
        {
            var renderers = rig.Renderers;
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int i = 0; i < renderers.Length; i++)
            {
                var skinned = renderers[i] as SkinnedMeshRenderer;
                if (skinned != null && skinned.sharedMesh != null)
                {
                    ModelMotionMath.HeightSpan(skinned.sharedMesh.bounds, skinned.transform.localToWorldMatrix, ref low, ref high);
                    continue;
                }
                var bounds = renderers[i].bounds;
                low = Mathf.Min(low, bounds.min.y);
                high = Mathf.Max(high, bounds.max.y);
            }
            float floor = rig.transform.position.y;
            float height = high > low ? high - Mathf.Min(floor, low) : 0f;
            return height > 0.3f ? height : 1.8f;
        }

        private Scene OpenBake()
        {
            if (_bake.IsValid() || !Application.isPlaying)
            {
                return _bake;
            }
            try
            {
                _bakeCount++;
                _bake = SceneManager.CreateScene("Model Lie Bake " + _bakeCount, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("ModelSystem: no scene to settle the lying bodies in, they lie stiff. " + exception.Message);
                _bake = default;
                return _bake;
            }
            _bakeGround = new GameObject("Model Lie Ground");
            var box = _bakeGround.AddComponent<BoxCollider>();
            box.size = new Vector3(40f, 1f, 40f);
            box.center = new Vector3(0f, -0.5f, 0f);
            SceneManager.MoveGameObjectToScene(_bakeGround, _bake);
            return _bake;
        }

        private void CloseBake()
        {
            if (!_bake.IsValid())
            {
                return;
            }
            if (_bakeGround != null)
            {
                Object.Destroy(_bakeGround);
            }
            _bakeGround = null;
            SceneManager.UnloadSceneAsync(_bake);
            _bake = default;
        }

        private void BakeLiePoses(ModelKind data, ModelRig probe, ModelCorpse corpse)
        {
            if (corpse == null || corpse.Ragdoll == null || probe.Hips == null || probe.Head == null || probe.HipsIndex < 0 || _liePoseCount <= 0)
            {
                return;
            }
            var bake = OpenBake();
            if (!bake.IsValid())
            {
                return;
            }
            var physics = bake.GetPhysicsScene();
            var rig = corpse.Rig;
            var host = rig.transform;
            host.SetParent(null, false);
            SceneManager.MoveGameObjectToScene(host.gameObject, bake);
            _bakeGround.transform.position = probe.transform.position;
            var poses = new ModelPose[_liePoseCount];
            int made = 0;
            for (int p = 0; p < _liePoseCount; p++)
            {
                float angle = p * 360f / _liePoseCount + 17f;
                var push = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, _liePush);
                push.y = 0.6f;
                corpse.Spawn(probe, push, false, false);
                int steps = Mathf.CeilToInt(_lieSettleSeconds / 0.02f);
                for (int s = 0; s < steps; s++)
                {
                    physics.Simulate(0.02f);
                }
                var pose = ModelPose.Capture(rig.Bones);
                var hips = rig.Hips;
                var a = host.InverseTransformPoint(hips.position);
                var b = host.InverseTransformPoint(rig.Head.position);
                var shift = ModelMotionMath.CenterShift(a, b);
                var moved = host.TransformPoint(a + shift);
                pose.Shift(rig.HipsIndex, hips.parent.InverseTransformPoint(moved));
                corpse.Despawn();
                poses[made] = pose;
                made++;
            }
            host.SetParent(_pool, false);
            data.LiePoses = poses;
        }
    }
}
