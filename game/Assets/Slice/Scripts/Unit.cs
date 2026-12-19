using UnityEngine;

namespace Slice
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class Unit : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
        private static readonly int LocomotionState = Animator.StringToHash("Locomotion");
        private static readonly int HitState = Animator.StringToHash("Hit");
        private static readonly int DeathState = Animator.StringToHash("Death");
        private static readonly int SpawnState = Animator.StringToHash("Spawn");
        private static readonly int AttackState0 = Animator.StringToHash("Attack0");
        private static readonly int AttackState1 = Animator.StringToHash("Attack1");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private UnitRole _role;
        [SerializeField] private SliceTuning _tuning;
        [SerializeField] private Animator _animator;
        [SerializeField] private Renderer[] _renderers;
        [SerializeField] private float _attackClipLength = 1f;
        [SerializeField] private Color _flashColor = new Color(0.75f, 0.6f, 0.45f, 1f);
        [SerializeField] private float _flashTime = 0.08f;
        [SerializeField] private float _sinkDepth = 1.6f;

        private CharacterController _controller;
        private MaterialPropertyBlock _block;
        private UnitStats _stats;
        private float _health;
        private Vector3 _move;
        private float _moveScale;
        private Vector3 _knock;
        private float _fall;
        private float _busyUntil;
        private float _hitTime = -1f;
        private float _readyAt;
        private float _flashUntil;
        private bool _flashing;
        private bool _dead;
        private float _deadAt;
        private float _deadY;
        private bool _sunk;
        private int _attackIndex;
        private float _dashUntil;
        private float _dashReadyAt;
        private Vector3 _dashDir;
        private Vector3 _aim;
        private float _invulnerableUntil;

        public UnitRole Role => _role;
        public Faction Faction => _role == UnitRole.Skeleton ? Faction.Blight : Faction.Order;
        public UnitStats Stats => _stats;
        public bool IsDead => _dead;
        public bool IsSunk => _sunk;
        public bool IsDashing => Time.time < _dashUntil;
        public bool IsAttacking => _hitTime >= 0f || (Time.time < _busyUntil && !IsDashing);
        public bool CanAct => !_dead && Time.time >= _busyUntil;
        public float Health => _health;
        public float HealthFraction => _stats == null ? 0f : Mathf.Clamp01(_health / _stats.MaxHealth);
        public Vector3 Position => transform.position;
        public Vector3 Forward => transform.forward;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _block = new MaterialPropertyBlock();
            _stats = _tuning.For(_role);
            _health = _stats.MaxHealth;
            _animator.SetFloat(AttackSpeedHash, 1f);
        }

        private void OnEnable()
        {
            var game = SliceGame.Instance;
            if (game != null)
            {
                game.Register(this);
            }
        }

        private void OnDisable()
        {
            var game = SliceGame.Instance;
            if (game != null)
            {
                game.Unregister(this);
            }
        }

        public void SetMove(Vector3 direction, float scale)
        {
            direction.y = 0f;
            _move = direction;
            _moveScale = scale;
        }

        public bool TryAttack(Vector3 aim)
        {
            var now = Time.time;
            if (_dead || now < _busyUntil || now < _readyAt)
            {
                return false;
            }
            aim.y = 0f;
            _aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_aim);
            var duration = _stats.AttackTime;
            _busyUntil = now + duration;
            _readyAt = _busyUntil + _stats.Cooldown;
            _hitTime = now + _stats.HitAt;
            _animator.SetFloat(AttackSpeedHash, _attackClipLength / duration);
            _animator.CrossFadeInFixedTime((_attackIndex & 1) == 0 ? AttackState0 : AttackState1, 0.05f);
            _attackIndex++;
            return true;
        }

        public bool TryDash(Vector3 direction)
        {
            var now = Time.time;
            if (_dead || now < _dashReadyAt)
            {
                return false;
            }
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = transform.forward;
            }
            _dashDir = direction.normalized;
            _dashUntil = now + _tuning.DashTime;
            _dashReadyAt = now + _tuning.DashCooldown;
            _busyUntil = _dashUntil;
            _readyAt = _dashUntil;
            _hitTime = -1f;
            transform.rotation = Quaternion.LookRotation(_dashDir);
            _animator.CrossFadeInFixedTime(LocomotionState, 0.04f);
            return true;
        }

        public void TakeHit(float damage, Vector3 from, float knockback)
        {
            if (_dead || Time.time < _dashUntil || Time.time < _invulnerableUntil)
            {
                return;
            }
            _health -= damage;
            Flash();
            var away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
            {
                _knock = away.normalized * knockback;
            }
            if (_health <= 0f)
            {
                Die();
                return;
            }
            if (_stats.Stun > 0f)
            {
                _busyUntil = Mathf.Max(_busyUntil, Time.time + _stats.Stun);
                _hitTime = -1f;
                _animator.CrossFadeInFixedTime(HitState, 0.04f);
            }
            SliceGame.Instance.OnHurt(this);
        }

        public void Heal(float amount)
        {
            if (!_dead)
            {
                _health = Mathf.Min(_stats.MaxHealth, _health + amount);
            }
        }

        public void Die()
        {
            if (_dead)
            {
                return;
            }
            _dead = true;
            _health = 0f;
            _deadAt = Time.time;
            _deadY = transform.position.y;
            _hitTime = -1f;
            _move = Vector3.zero;
            _controller.enabled = false;
            _animator.CrossFadeInFixedTime(DeathState, 0.05f);
            var game = SliceGame.Instance;
            if (game != null)
            {
                game.OnDeath(this);
            }
        }

        public void Spawn(Transform parent, Vector3 position, Quaternion rotation, float riseTime)
        {
            transform.SetParent(parent, false);
            gameObject.SetActive(true);
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _dead = false;
            _sunk = false;
            _health = _stats.MaxHealth;
            _knock = Vector3.zero;
            _fall = 0f;
            _hitTime = -1f;
            _dashUntil = 0f;
            _readyAt = 0f;
            _busyUntil = Time.time + riseTime;
            _invulnerableUntil = Time.time + riseTime * 0.8f;
            SetFlash(Color.black);
            _flashing = false;
            if (riseTime > 0f)
            {
                _animator.Play(SpawnState, 0, 0f);
            }
            else
            {
                _animator.Play(LocomotionState, 0, Random.value);
            }
            SliceGame.Instance.Register(this);
        }

        private void Update()
        {
            var now = Time.time;
            var dt = Time.deltaTime;
            if (_flashing && now >= _flashUntil)
            {
                _flashing = false;
                SetFlash(Color.black);
            }
            if (_dead)
            {
                UpdateCorpse(now);
                return;
            }
            if (_hitTime >= 0f && now >= _hitTime)
            {
                _hitTime = -1f;
                SliceGame.Instance.ResolveMelee(this, _aim);
            }

            var velocity = Vector3.zero;
            if (now < _dashUntil)
            {
                velocity = _dashDir * _tuning.DashSpeed;
            }
            else if (now >= _busyUntil)
            {
                velocity = _move * (_stats.MoveSpeed * _moveScale);
                if (_move.sqrMagnitude > 0.0001f)
                {
                    Turn(_move, dt);
                }
            }

            var planar = velocity.magnitude;
            velocity += Separation() + _knock;
            _knock = Vector3.MoveTowards(_knock, Vector3.zero, 28f * dt);
            _fall = _controller.isGrounded ? -2f : _fall - 25f * dt;
            velocity.y = _fall;
            _controller.Move(velocity * dt);
            _animator.SetFloat(SpeedHash, Mathf.Clamp01(planar / _stats.MoveSpeed), 0.06f, dt);
            _move = Vector3.zero;
        }

        private void UpdateCorpse(float now)
        {
            if (_role == UnitRole.Hero || _sunk)
            {
                return;
            }
            var t = (now - _deadAt - _tuning.CorpseSinkDelay) / _tuning.CorpseSinkTime;
            if (t <= 0f)
            {
                return;
            }
            var p = transform.position;
            p.y = _deadY - Mathf.Clamp01(t) * _sinkDepth;
            transform.position = p;
            if (t >= 1f)
            {
                _sunk = true;
                gameObject.SetActive(false);
            }
        }

        private void Turn(Vector3 direction, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }
            var target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _stats.TurnSpeed * dt);
        }

        private Vector3 Separation()
        {
            var allies = SliceGame.Instance.Allies(Faction);
            var push = Vector3.zero;
            var p = transform.position;
            var radius = _tuning.Separation;
            var radiusSq = radius * radius;
            for (var i = 0; i < allies.Count; i++)
            {
                var other = allies[i];
                if (other == this)
                {
                    continue;
                }
                var d = p - other.transform.position;
                d.y = 0f;
                var sq = d.sqrMagnitude;
                if (sq < radiusSq && sq > 0.0001f)
                {
                    var dist = Mathf.Sqrt(sq);
                    push += d / dist * ((radius - dist) / radius * 3.5f);
                }
            }
            return push;
        }

        private void Flash()
        {
            _flashUntil = Time.time + _flashTime;
            _flashing = true;
            SetFlash(_flashColor);
        }

        private void SetFlash(Color color)
        {
            for (var i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                r.GetPropertyBlock(_block);
                _block.SetColor(EmissionId, color);
                r.SetPropertyBlock(_block);
            }
        }
    }
}