using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class ModelCorpse : IRagdoll
    {
        private readonly ModelKind _kind;
        private readonly ModelRig _rig;
        private readonly GameObject _host;
        private readonly Transform _transform;
        private readonly HumanoidRagdoll _ragdoll;
        private readonly Rigidbody _single;
        private readonly Collider _singleCollider;
        private readonly Vector3[] _restPositions;
        private readonly Quaternion[] _restRotations;
        private ModelCorpseState _state = ModelCorpseState.Free;
        private float _age;
        private float _still;
        private float _restAge;
        private float _sinkAge;
        private float _sinkLength = -1f;
        private float _layAge;
        private float _layLength = 0.3f;
        private float _uprightShare = 0.25f;
        private float _groundY;
        private float _hold;
        private Vector3 _sinkFrom;
        private ModelPose _liePose;
        private bool _char;
        private bool _rust;
        private bool _rustBurst;

        public ModelCorpse(ModelKind kind, ModelRig rig, HumanoidRagdoll ragdoll, Rigidbody single, Collider singleCollider)
        {
            _kind = kind;
            _rig = rig;
            _host = rig.gameObject;
            _transform = rig.transform;
            _ragdoll = ragdoll;
            _single = single;
            _singleCollider = singleCollider;
            var bones = rig.Bones;
            _restPositions = new Vector3[bones.Length];
            _restRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                _restPositions[i] = bones[i].localPosition;
                _restRotations[i] = bones[i].localRotation;
            }
        }

        public ModelKind Kind => _kind;

        public ModelRig Rig => _rig;

        public HumanoidRagdoll Ragdoll => _ragdoll;

        public ModelCorpseState State => _state;

        public bool Charred => _char;

        public float Age => _age;

        public float SinkAge => _sinkAge;

        public bool InUse => _state != ModelCorpseState.Free;

        public bool Simulating => _state == ModelCorpseState.Falling;

        public Vector3 Center
        {
            get
            {
                if (_ragdoll != null)
                {
                    return _ragdoll.Center;
                }
                return _single != null ? _single.worldCenterOfMass : _transform.position;
            }
        }

        public void Configure(float layLength, float uprightShare)
        {
            _layLength = Mathf.Max(0.02f, layLength);
            _uprightShare = Mathf.Max(0.05f, uprightShare);
        }

        public void Spawn(ModelRig living, Vector3 launch, bool charred, bool rust)
        {
            _char = charred;
            _rust = rust;
            _rustBurst = false;
            _age = 0f;
            _still = 0f;
            _restAge = 0f;
            _sinkAge = 0f;
            _sinkLength = -1f;
            _layAge = 0f;
            _liePose = null;
            var bones = _rig.Bones;
            for (int i = 1; i < bones.Length; i++)
            {
                bones[i].localPosition = _restPositions[i];
                bones[i].localRotation = _restRotations[i];
            }
            var source = living.transform;
            _transform.SetPositionAndRotation(source.position, source.rotation);
            _transform.localScale = source.localScale;
            _groundY = source.position.y;
            _host.SetActive(true);
            var from = living.Bones;
            int count = Mathf.Min(from.Length, bones.Length);
            for (int i = 1; i < count; i++)
            {
                bones[i].localPosition = from[i].localPosition;
                bones[i].localRotation = from[i].localRotation;
            }
            _rig.Paint.Clear();
            _rig.SetShown(true);
            _state = ModelCorpseState.Falling;
            if (_ragdoll != null)
            {
                _ragdoll.Simulate(launch);
                _ragdoll.AddVelocity(HumanoidRagdoll.Torso, launch * 0.25f);
                _ragdoll.AddVelocity(HumanoidRagdoll.Head, launch * 0.4f);
                return;
            }
            if (_single != null)
            {
                _singleCollider.enabled = true;
                _single.isKinematic = false;
                _single.linearVelocity = launch;
                _single.angularVelocity = Vector3.Cross(Vector3.up, launch) * 2.5f;
                _single.WakeUp();
            }
        }

        public void Freeze()
        {
            if (_state != ModelCorpseState.Falling)
            {
                return;
            }
            if (StartLaying())
            {
                return;
            }
            Rest();
        }

        public bool NeedsLaying()
        {
            var hips = _rig.Hips;
            var head = _rig.Head;
            if (_ragdoll == null || hips == null || head == null || _kind.LiePoses.Length == 0)
            {
                return false;
            }
            float hipsY = hips.position.y;
            return ModelMotionMath.Upright(head.position.y - hipsY, hipsY - _groundY, _kind.Height, _uprightShare);
        }

        public void SinkNow(float seconds)
        {
            if (_state == ModelCorpseState.Free || _state == ModelCorpseState.Sinking)
            {
                return;
            }
            if (_state == ModelCorpseState.Falling || _state == ModelCorpseState.Laying)
            {
                FinishLaying();
                Rest();
            }
            BeginSink(seconds);
        }

        public bool Tick(float dt, ModelSystem system)
        {
            if (_state == ModelCorpseState.Free)
            {
                return false;
            }
            _age += dt;
            if (_char || _rust)
            {
                float burn = Mathf.Clamp01(_age / Mathf.Max(0.05f, system.CharSeconds));
                var dark = system.CharColor;
                _rig.Paint.Show(new Color(Mathf.Lerp(1f, dark.r, burn), Mathf.Lerp(1f, dark.g, burn), Mathf.Lerp(1f, dark.b, burn), 1f));
            }
            if (_rust && !_rustBurst && _age >= system.RustBurstDelay)
            {
                _rustBurst = true;
                system.RustBurst(Center, _kind.Height);
            }
            switch (_state)
            {
                case ModelCorpseState.Falling:
                    if (Speed() < system.SettleSpeed)
                    {
                        _still += dt;
                    }
                    else
                    {
                        _still = 0f;
                    }
                    if (_still >= system.SettleSeconds || _age >= system.SettleMax)
                    {
                        Freeze();
                    }
                    return true;
                case ModelCorpseState.Laying:
                    _layAge += dt;
                    float t = Mathf.Clamp01(_layAge / _layLength);
                    if (t >= 1f)
                    {
                        FinishLaying();
                        Rest();
                        return true;
                    }
                    float ease = t * t * (3f - 2f * t);
                    _liePose.Blend(_rig.Bones, 1f - ease);
                    return true;
                case ModelCorpseState.Resting:
                    _restAge += dt;
                    _hold = _rust ? system.RustHoldSeconds : system.HoldSeconds;
                    if (_age >= _hold)
                    {
                        BeginSink(system.SinkSeconds);
                    }
                    return true;
                case ModelCorpseState.Sinking:
                    _sinkAge += dt;
                    float length = _sinkLength > 0f ? _sinkLength : system.SinkSeconds;
                    float depth = ModelMotionMath.Sink(_sinkAge, length, system.SinkShare * _kind.Height + 0.15f);
                    _transform.position = new Vector3(_sinkFrom.x, _sinkFrom.y - depth, _sinkFrom.z);
                    return _sinkAge < length;
            }
            return true;
        }

        public void Despawn()
        {
            _state = ModelCorpseState.Free;
            _liePose = null;
            if (_ragdoll != null)
            {
                _ragdoll.SetAnimated();
            }
            else if (_single != null)
            {
                _single.isKinematic = true;
                _singleCollider.enabled = false;
            }
            _rig.Paint.Clear();
            _host.SetActive(false);
        }

        private bool StartLaying()
        {
            if (!NeedsLaying())
            {
                return false;
            }
            var hips = _rig.Hips;
            var hipsPosition = hips.position;
            var hipsRotation = hips.rotation;
            var pose = _kind.LiePose(Mathf.FloorToInt(hipsPosition.x * 3.7f + hipsPosition.z * 5.3f));
            if (pose == null)
            {
                return false;
            }
            _ragdoll.SetAnimated();
            _transform.position = new Vector3(hipsPosition.x, _groundY, hipsPosition.z);
            hips.SetPositionAndRotation(hipsPosition, hipsRotation);
            _liePose = pose;
            _layAge = 0f;
            _state = ModelCorpseState.Laying;
            return true;
        }

        private void FinishLaying()
        {
            if (_state != ModelCorpseState.Laying || _liePose == null)
            {
                return;
            }
            _liePose.Apply(_rig.Bones);
            _liePose = null;
        }

        private void Rest()
        {
            _state = ModelCorpseState.Resting;
            _restAge = 0f;
            if (_ragdoll != null)
            {
                _ragdoll.Freeze(true);
            }
            else if (_single != null)
            {
                _single.isKinematic = true;
            }
        }

        private void BeginSink(float seconds)
        {
            _state = ModelCorpseState.Sinking;
            _sinkAge = 0f;
            _sinkLength = seconds;
            _sinkFrom = _transform.position;
            if (_ragdoll != null)
            {
                _ragdoll.Freeze(false);
            }
            else if (_singleCollider != null)
            {
                _singleCollider.enabled = false;
            }
        }

        private float Speed()
        {
            if (_ragdoll != null)
            {
                return _ragdoll.MaxSpeed();
            }
            return _single != null && !_single.isKinematic ? _single.linearVelocity.magnitude : 0f;
        }
    }
}
