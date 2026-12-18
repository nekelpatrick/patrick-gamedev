using PatrickGamedev.Core.Animation;
using UnityEngine;

namespace TechDemo
{
    public sealed class ModelBody
    {
        private readonly ModelSystem _system;
        private readonly ModelKind _kind;
        private readonly ModelRig _rig;
        private readonly Transform _model;
        private readonly Transform _root;
        private readonly ClipPlayer _player;
        private int _gait;
        private int _slot = -1;
        private float _speed;
        private Vector3 _move = Vector3.forward;
        private int _motionFrame = -100;
        private Vector3 _lastRoot;
        private float _yaw;
        private float _faceYaw;
        private bool _snap = true;
        private float _attackTime = -1f;
        private float _impact;
        private float _strikeRate = 1f;
        private float _strikeEnd;
        private float _attackYaw;
        private float _hitTime = -1f;
        private float _hitStrength;
        private Vector3 _hitDirection = Vector3.back;
        private int _burnFrame = -10;
        private float _flashTime = -1f;
        private float _flashShare = 1f;
        private Color _tint = Color.white;
        private Color _glow = Color.black;
        private float _lift;
        private float _kneel;
        private float _bound;
        private float _release = -1f;
        private bool _dead;
        private bool _lying;
        private bool _rising;
        private float _riseTime;
        private float _riseLength = 1.9f;
        private bool _riseFromLie;
        private ModelPose _liePose;
        private bool _shown = true;

        public ModelBody(ModelSystem system, ModelKind kind, ModelRig rig, Transform root)
        {
            _system = system;
            _kind = kind;
            _rig = rig;
            _model = rig.transform;
            _root = root;
            _player = rig.Player;
            _model.SetParent(root, false);
            _model.localPosition = Vector3.zero;
            _model.localRotation = Quaternion.identity;
            _model.localScale = Vector3.one * kind.Scale;
            rig.gameObject.SetActive(true);
            rig.Animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            rig.Animator.applyRootMotion = false;
        }

        public ModelKind Kind => _kind;

        public ModelRig Rig => _rig;

        public ClipPlayer Player => _player;

        public bool Dead => _dead;

        public bool Lying => _lying;

        public bool Rising => _rising;

        public bool Striking => _attackTime >= 0f;

        public int Slot => _slot;

        public float Yaw => _yaw;

        public bool Shown => _shown;

        public float FlashShare => _flashShare;

        public bool Bound => _bound > 0.001f;

        public Vector3 Offset => _model.position - _root.position;

        public Vector3 Center
        {
            get
            {
                if (_lying)
                {
                    return _rig.Hips != null ? _rig.Hips.position : _root.position + Vector3.up * 0.25f;
                }
                return _root.position + Vector3.up * (_kind.Height * 0.5f + _lift);
            }
        }

        public int Facing
        {
            get
            {
                var right = CardView.Right;
                float radians = _yaw * Mathf.Deg2Rad;
                return Mathf.Sin(radians) * right.x + Mathf.Cos(radians) * right.z >= 0f ? 1 : -1;
            }
        }

        public void ResetForReuse()
        {
            StandUp();
            _dead = false;
            _lying = false;
            _rising = false;
            _riseFromLie = false;
            _attackTime = -1f;
            _hitTime = -1f;
            _flashTime = -1f;
            _flashShare = 1f;
            _burnFrame = -10;
            _tint = Color.white;
            _glow = Color.black;
            _lift = 0f;
            _kneel = 0f;
            _bound = 0f;
            _release = -1f;
            _speed = 0f;
            _gait = ModelMotionMath.Idle;
            _motionFrame = -100;
            _snap = true;
            _lastRoot = _root.position;
            _rig.Paint.Clear();
            _player.OverlayWeight = 0f;
            _player.Resume();
            _slot = -1;
            PlayBase(ModelKind.IdleSlot, 0f, false);
            Show(true);
            Pose(0f);
        }

        public void SetMotion(Vector3 velocity, float maxSpeed)
        {
            _motionFrame = Time.frameCount;
            ApplyMotion(velocity);
        }

        public void Face(Vector3 direction)
        {
            _faceYaw = ModelMotionMath.Yaw(direction, _faceYaw);
            if (_snap)
            {
                _yaw = _faceYaw;
            }
        }

        public void SetLift(float height)
        {
            _lift = height > 0f ? height : 0f;
        }

        public void SetKneel(float amount)
        {
            _kneel = Mathf.Clamp01(amount);
        }

        public void SetBound(float amount)
        {
            _bound = Mathf.Clamp01(amount);
        }

        public void SetRelease(float progress)
        {
            _release = progress < 0f ? -1f : Mathf.Clamp01(progress);
        }

        public void SetFlashShare(float share)
        {
            _flashShare = Mathf.Clamp01(share);
        }

        public void SetTint(Color tint)
        {
            _tint = new Color(tint.r, tint.g, tint.b, 1f);
        }

        public void SetGlow(Color color)
        {
            _glow = new Color(color.r, color.g, color.b, 1f);
        }

        public void PlayAttack(Vector3 direction, float impactSeconds)
        {
            if (_dead || _lying || _rising)
            {
                return;
            }
            _attackYaw = ModelMotionMath.Yaw(direction, _faceYaw);
            _faceYaw = _attackYaw;
            _impact = impactSeconds >= 0f ? Mathf.Max(0.05f, impactSeconds) : _system.DefaultImpact;
            _attackTime = 0f;
            if (!_player.Has(ModelKind.AttackSlot))
            {
                _strikeEnd = _impact + _system.RecoverRange.x;
                return;
            }
            float length = _player.Length(ModelKind.AttackSlot);
            float hit = _kind.HitTime > 0f ? _kind.HitTime : length * _system.DefaultHitShare;
            var rates = _system.StrikeRateRange;
            _strikeRate = ModelMotionMath.StrikeRate(hit, _impact, rates.x, rates.y);
            float start = ModelMotionMath.StrikeStart(hit, _impact, _strikeRate);
            var recover = _system.RecoverRange;
            _strikeEnd = _impact + Mathf.Clamp((length - hit) / _strikeRate, recover.x, recover.y);
            _slot = ModelKind.AttackSlot;
            _player.Play(ModelKind.AttackSlot, _system.AttackFade, true);
            _player.Seek(ModelKind.AttackSlot, start);
            _player.SetSpeed(ModelKind.AttackSlot, _strikeRate);
        }

        public void LandStrike()
        {
            if (_attackTime < 0f || _attackTime >= _impact)
            {
                return;
            }
            _attackTime = _impact;
            if (_slot == ModelKind.AttackSlot)
            {
                float length = _player.Length(ModelKind.AttackSlot);
                _player.Seek(ModelKind.AttackSlot, _kind.HitTime > 0f ? _kind.HitTime : length * _system.DefaultHitShare);
            }
        }

        public void CancelAttack()
        {
            if (_attackTime < 0f)
            {
                return;
            }
            _attackTime = -1f;
            _slot = -1;
        }

        public void PlayHit(Vector3 direction, float strength)
        {
            if (_dead)
            {
                return;
            }
            _flashTime = 0f;
            if (direction.y > 0.9f && direction.x * direction.x + direction.z * direction.z < 0.01f)
            {
                _burnFrame = Time.frameCount;
            }
            if (_lying || _rising)
            {
                return;
            }
            var flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                float radians = _yaw * Mathf.Deg2Rad;
                flat = new Vector3(-Mathf.Sin(radians), 0f, -Mathf.Cos(radians));
            }
            _hitDirection = flat.normalized;
            _hitStrength = Mathf.Clamp(strength, 0.2f, 1.6f);
            _hitTime = 0f;
            if (_player.PlayOverlay(ModelKind.FlinchOverlay, true))
            {
                _player.SetOverlaySpeed(ModelKind.FlinchOverlay, _system.FlinchSpeed);
            }
        }

        public void PlayDeath(Vector3 impulse, bool shatter)
        {
            if (_dead)
            {
                return;
            }
            bool burning = _burnFrame >= Time.frameCount - 1;
            _dead = true;
            _lying = false;
            _rising = false;
            _riseFromLie = false;
            _attackTime = -1f;
            _hitTime = -1f;
            _flashTime = -1f;
            if (_system != null)
            {
                _system.SpawnCorpse(this, impulse, burning, shatter || _kind.Rust);
            }
            _rig.Paint.Clear();
            _player.OverlayWeight = 0f;
            _player.Pause();
            Show(false);
        }

        public void SetLying(bool lying)
        {
            if (_dead)
            {
                return;
            }
            if (lying)
            {
                if (_lying)
                {
                    return;
                }
                _attackTime = -1f;
                _hitTime = -1f;
                _rising = false;
                _riseFromLie = false;
                _lift = 0f;
                _lying = true;
                _player.OverlayWeight = 0f;
                LieDown();
                return;
            }
            if (!_lying && !_rising)
            {
                return;
            }
            StandUp();
            _lying = false;
            _rising = false;
            _riseFromLie = false;
            _snap = true;
            _lastRoot = _root.position;
            _slot = -1;
            Show(true);
            Pose(0f);
        }

        public void PlayRise(float seconds, float fallbackSeconds)
        {
            if (_dead || _rising)
            {
                return;
            }
            _riseFromLie = _lying && _liePose != null;
            StandUp();
            _lying = false;
            _rising = true;
            _riseTime = 0f;
            _riseLength = seconds > 0.25f ? seconds : fallbackSeconds;
            _attackTime = -1f;
            _hitTime = -1f;
            _lift = 0f;
            _lastRoot = _root.position;
            if (_player.Has(ModelKind.HitSlot))
            {
                _slot = ModelKind.HitSlot;
                _player.Play(ModelKind.HitSlot, 0f, true);
                _player.SetSpeed(ModelKind.HitSlot, Mathf.Clamp(_player.Length(ModelKind.HitSlot) / _riseLength, 0.4f, 1.5f));
            }
            Show(true);
            if (_system != null)
            {
                _system.RiseDust(_root.position, _kind.Height);
            }
            Pose(0f);
        }

        public void Tick(float dt)
        {
            if (_dead || _lying)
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
                    ApplyMotion(delta / dt);
                }
            }
            _lastRoot = rootPosition;
            if (dt > 0f)
            {
                _snap = false;
            }
            if (_rising)
            {
                _riseTime += dt;
                if (_riseTime >= _riseLength)
                {
                    _rising = false;
                    _riseFromLie = false;
                    _slot = -1;
                }
            }
            if (_attackTime >= 0f)
            {
                _attackTime += dt;
                if (_attackTime >= _strikeEnd)
                {
                    _attackTime = -1f;
                    _slot = -1;
                }
            }
            if (_hitTime >= 0f)
            {
                _hitTime += dt;
                if (_hitTime > _system.FlinchSeconds)
                {
                    _hitTime = -1f;
                }
            }
            if (_flashTime >= 0f)
            {
                _flashTime += dt;
                if (_flashTime > _system.FlashSeconds)
                {
                    _flashTime = -1f;
                }
            }
            Pose(dt);
        }

        private void Pose(float dt)
        {
            if (!_rising && _attackTime < 0f)
            {
                PickLoop();
            }
            float target = _faceYaw;
            float turnRate = _system.TurnDegrees;
            if (_riseFromLie)
            {
                target = _yaw;
            }
            else if (_attackTime >= 0f)
            {
                target = _attackYaw - _kind.AimYaw;
                turnRate = _system.AttackTurnDegrees;
            }
            else if (_gait != ModelMotionMath.Idle && _speed > 0.3f)
            {
                float moveYaw = ModelMotionMath.Yaw(_move, target);
                if (Mathf.Abs(Mathf.DeltaAngle(target, moveYaw)) > 100f)
                {
                    target = moveYaw;
                }
            }
            _yaw = _snap ? target : ModelMotionMath.TurnToward(_yaw, target, turnRate, dt);
            float flinch = _hitTime >= 0f ? ModelMotionMath.Envelope(_hitTime, _system.FlinchRise, _system.FlinchHold, _system.FlinchDecay) : 0f;
            _player.OverlayWeight = flinch * Mathf.Min(1f, _hitStrength) * _system.FlinchWeight;
            var rotation = Quaternion.Euler(0f, _yaw, 0f);
            float push = flinch * _system.PushDegrees * Mathf.Min(1.2f, _hitStrength) / Mathf.Sqrt(Mathf.Max(0.25f, _kind.Mass / 75f));
            if (push > 0.01f)
            {
                rotation = Quaternion.AngleAxis(push, Vector3.Cross(Vector3.up, _hitDirection)) * rotation;
            }
            if (_lift > 0.001f)
            {
                float lean = _system.LiftDegrees * Mathf.Clamp01(_lift / 1.2f);
                rotation = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, _hitDirection)) * rotation;
            }
            var position = _root.position;
            position.y += _lift;
            if (_rising && !_riseFromLie)
            {
                float u = Mathf.Clamp01(_riseTime / Mathf.Max(0.05f, _riseLength));
                float ease = u * u * (3f - 2f * u);
                position.y -= _system.RiseDepth * _kind.Height * (1f - ease);
            }
            _model.SetPositionAndRotation(position, rotation);
            Paint();
            _player.Tick(dt);
            if (_attackTime >= 0f && _kind.Prop == ModelProp.Crossbow)
            {
                ModelReach.Grip(_rig.LeftUpperArm, _rig.LeftLowerArm, _rig.LeftHand, _rig.Prop, _model, ModelReach.Weight(_attackTime, _strikeEnd));
            }
            if (_riseFromLie)
            {
                _liePose.Blend(_rig.Bones, ModelMotionMath.RiseBlend(_riseTime, _riseLength, _system.RiseFromLieShare));
            }
        }

        private void PickLoop()
        {
            if (_bound > 0.001f || _kneel > 0.001f)
            {
                float hold = _release >= 0f ? 1f - _release : 1f;
                if (hold > 0.5f && _player.Has(ModelKind.HitSlot))
                {
                    if (_slot != ModelKind.HitSlot)
                    {
                        _slot = ModelKind.HitSlot;
                        _player.Play(ModelKind.HitSlot, _system.Fade, true);
                        _player.Seek(ModelKind.HitSlot, _player.Length(ModelKind.HitSlot) * _system.HeldPoseShare);
                    }
                    _player.SetSpeed(ModelKind.HitSlot, 0f);
                    return;
                }
            }
            if (_lift > _system.AirborneLift && _player.Has(ModelKind.HitSlot))
            {
                if (_slot != ModelKind.HitSlot)
                {
                    _slot = ModelKind.HitSlot;
                    _player.Play(ModelKind.HitSlot, _system.AttackFade, true);
                    _player.SetSpeed(ModelKind.HitSlot, 1f);
                }
                return;
            }
            var walk = _system.WalkThresholds;
            float runStart = _kind.RunStart;
            _gait = ModelMotionMath.Gait(_gait, _speed, walk.x, walk.y, runStart, runStart * ModelMotionMath.RunStopShare);
            int slot = ModelKind.IdleSlot;
            if (_gait == ModelMotionMath.Run && _player.Has(ModelKind.RunSlot))
            {
                slot = ModelKind.RunSlot;
            }
            else if (_gait != ModelMotionMath.Idle && _player.Has(ModelKind.WalkSlot))
            {
                slot = ModelKind.WalkSlot;
            }
            PlayBase(slot, _system.Fade, false);
            if (slot == ModelKind.WalkSlot)
            {
                var rates = _system.WalkRateRange;
                _player.SetSpeed(slot, ModelMotionMath.PlaybackRate(_speed, _kind.WalkSpeed, rates.x, _kind.WalkRateMax));
            }
            else if (slot == ModelKind.RunSlot)
            {
                _player.SetSpeed(slot, ModelMotionMath.PlaybackRate(_speed, _kind.RunSpeed, _kind.RunRateMin, _kind.RunRateMax));
            }
        }

        private void PlayBase(int slot, float fade, bool restart)
        {
            if (slot == _slot)
            {
                return;
            }
            _slot = slot;
            if (_player.Play(slot, _snap ? 0f : fade, restart))
            {
                _player.SetSpeed(slot, 1f);
            }
        }

        private void Paint()
        {
            float flash = _flashTime >= 0f ? ModelMotionMath.Flash(_flashTime, _system.FlashHold, _system.FlashFade) * _flashShare : 0f;
            float glow = _system.GlowShare;
            Color color;
            if (_kind.DarkFlash)
            {
                float dark = ModelMotionMath.DarkScale(flash, _system.DarkFlashScale);
                color = new Color(_tint.r * dark + _glow.r * glow, _tint.g * dark + _glow.g * glow, _tint.b * dark + _glow.b * glow, 1f);
            }
            else
            {
                var tint = _system.FlashTint;
                float boost = ModelMotionMath.FlashScale(flash, _system.FlashBoost, _system.FlashCeiling);
                color = new Color(
                    _tint.r * Mathf.Lerp(1f, tint.r, flash) * boost + _glow.r * glow,
                    _tint.g * Mathf.Lerp(1f, tint.g, flash) * boost + _glow.g * glow,
                    _tint.b * Mathf.Lerp(1f, tint.b, flash) * boost + _glow.b * glow,
                    1f);
            }
            _rig.Paint.Show(color);
        }

        private void ApplyMotion(Vector3 velocity)
        {
            float x = velocity.x;
            float z = velocity.z;
            _speed = Mathf.Sqrt(x * x + z * z);
            if (_speed > 0.05f)
            {
                _move = new Vector3(x / _speed, 0f, z / _speed);
            }
        }

        private void LieDown()
        {
            _player.Pause();
            _rig.Animator.enabled = false;
            var position = _root.position;
            _liePose = _kind.LiePose(Mathf.FloorToInt(position.x * 3.7f + position.z * 5.3f));
            _yaw = _faceYaw;
            var yaw = Quaternion.Euler(0f, _yaw, 0f);
            if (_liePose != null)
            {
                _model.SetPositionAndRotation(position, yaw);
                _liePose.Apply(_rig.Bones);
            }
            else
            {
                _model.SetPositionAndRotation(position + Vector3.up * 0.12f, yaw * Quaternion.Euler(-90f, 0f, 0f));
            }
            Paint();
            Show(true);
        }

        private void StandUp()
        {
            if (!_rig.Animator.enabled)
            {
                _rig.Animator.enabled = true;
            }
            _player.Resume();
        }

        private void Show(bool shown)
        {
            _shown = shown;
            _rig.SetShown(shown);
        }
    }
}
