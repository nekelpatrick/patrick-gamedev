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
        private static readonly int DashState = Animator.StringToHash("Dash");
        private static readonly int[] AttackStates = { Animator.StringToHash("Attack0"), Animator.StringToHash("Attack1"), Animator.StringToHash("Attack2") };
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private UnitRole _role;
        [SerializeField] private SliceTuning _tuning;
        [SerializeField] private Animator _animator;
        [SerializeField] private Renderer[] _renderers;
        [SerializeField] private GameObject _ring;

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
        private bool _emissive;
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
        private bool _hasDash;
        private bool _hasFinisher;
        private float _swingStart;
        private float _swingDamage;
        private float _swingRange;
        private float _swingArc;
        private float _swingKnockback;
        private float _swingStagger;
        private float _swingHitStop;
        private float _swingShake;
        private bool _swingHeavy;
        private float _lungeUntil;
        private float _lungeSpeed;

        public UnitRole Role => _role;
        public Faction Faction => _role == UnitRole.Undead ? Faction.Blight : Faction.Order;
        public UnitStats Stats => _stats;
        public bool IsDead => _dead;
        public bool IsDashing => Time.time < _dashUntil;
        public bool CanAct => !_dead && Time.time >= _busyUntil;
        public float HealthFraction => _stats == null ? 0f : Mathf.Clamp01(_health / _stats.MaxHealth);
        public Vector3 Position => transform.position;
        public Vector3 Forward => transform.forward;
        public float SwingDamage => _swingDamage;
        public float SwingRange => _swingRange;
        public float SwingArc => _swingArc;
        public float SwingKnockback => _swingKnockback;
        public float SwingStagger => _swingStagger;
        public float SwingHitStop => _swingHitStop;
        public float SwingShake => _swingShake;
        public bool SwingHeavy => _swingHeavy;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _block = new MaterialPropertyBlock();
            _stats = _tuning.For(_role);
            _health = _stats.MaxHealth;
            _animator.SetFloat(AttackSpeedHash, 1f);
            _hasDash = _animator.HasState(0, DashState);
            _hasFinisher = _animator.HasState(0, AttackStates[2]);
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
            if (!CanStartAttack())
            {
                return false;
            }
            var s = _stats;
            var lunge = Faction == Faction.Blight ? _tuning.EnemyLunge : 0f;
            StartSwing(aim, (_attackIndex & 1) == 0 ? 0 : 1, s.AttackTime, s.HitAt, s.Cooldown, lunge);
            SetSwing(s.Damage, s.Range, s.Arc, s.Knockback, 1f, _tuning.HitStop, _tuning.ShakeOnHit, false);
            _attackIndex++;
            AnnounceSwing();
            return true;
        }

        public bool TryAttack(Vector3 aim, ComboStep step, int index, float lunge)
        {
            if (!CanStartAttack())
            {
                return false;
            }
            var state = index >= 2 && !_hasFinisher ? index & 1 : Mathf.Min(index, 2);
            StartSwing(aim, state, step.AttackTime, step.HitAt, step.Cooldown, lunge);
            SetSwing(step.Damage, step.Range, step.Arc, step.Knockback, step.Stagger, step.HitStop, step.Shake, index >= 2);
            AnnounceSwing();
            return true;
        }

        private void AnnounceSwing()
        {
            var game = SliceGame.Instance;
            if (game != null)
            {
                game.OnSwing(this);
            }
        }

        private bool CanStartAttack()
        {
            var now = Time.time;
            return !_dead && now >= _busyUntil && now >= _readyAt;
        }

        private void StartSwing(Vector3 aim, int state, float duration, float hitAt, float cooldown, float lunge)
        {
            var now = Time.time;
            aim.y = 0f;
            _aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_aim);
            _swingStart = now;
            _busyUntil = now + duration;
            _readyAt = _busyUntil + cooldown;
            _hitTime = now + hitAt;
            _lungeUntil = lunge > 0f && hitAt > 0f ? _hitTime : now;
            _lungeSpeed = lunge > 0f && hitAt > 0f ? lunge / hitAt : 0f;
            _animator.SetFloat(AttackSpeedHash, 1f / duration);
            _animator.CrossFadeInFixedTime(AttackStates[state], 0.05f);
        }

        private void SetSwing(float damage, float range, float arc, float knockback, float stagger, float hitStop, float shake, bool heavy)
        {
            _swingDamage = damage;
            _swingRange = range;
            _swingArc = arc;
            _swingKnockback = knockback;
            _swingStagger = stagger;
            _swingHitStop = hitStop;
            _swingShake = shake;
            _swingHeavy = heavy;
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
            _lungeUntil = now;
            transform.rotation = Quaternion.LookRotation(_dashDir);
            _animator.CrossFadeInFixedTime(_hasDash ? DashState : LocomotionState, 0.04f);
            var game = SliceGame.Instance;
            if (game != null)
            {
                game.OnDash(this, _dashDir);
            }
            return true;
        }

        public bool TakeHit(float damage, Vector3 from, float knockback, float stagger)
        {
            if (_dead || Time.time < _dashUntil || Time.time < _invulnerableUntil)
            {
                return false;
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
                SliceGame.Instance.OnHurt(this);
                Die();
                return true;
            }
            if (_stats.Stun > 0f)
            {
                _busyUntil = Mathf.Max(_busyUntil, Time.time + _stats.Stun * stagger);
                _hitTime = -1f;
                _lungeUntil = Time.time;
                _animator.CrossFadeInFixedTime(HitState, 0.04f);
            }
            SliceGame.Instance.OnHurt(this);
            return true;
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
            if (_ring != null)
            {
                _ring.SetActive(false);
            }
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
            _lungeUntil = 0f;
            _busyUntil = Time.time + riseTime;
            _invulnerableUntil = Time.time + riseTime * 0.8f;
            _flashUntil = 0f;
            _emissive = false;
            SetEmission(Color.black);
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
            UpdateEmission(now);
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
            else if (now < _lungeUntil)
            {
                velocity = _aim * _lungeSpeed;
            }
            else if (now >= _busyUntil)
            {
                velocity = _move * (_stats.MoveSpeed * _moveScale);
                if (_move.sqrMagnitude > 0.0001f)
                {
                    Turn(_move, dt);
                }
            }

            var planar = now < _dashUntil || now < _lungeUntil ? 0f : velocity.magnitude;
            velocity += Separation() + _knock;
            _knock = Vector3.MoveTowards(_knock, Vector3.zero, 28f * dt);
            _fall = _controller.isGrounded ? -2f : _fall - 25f * dt;
            velocity.y = _fall;
            _controller.Move(velocity * dt);
            _animator.SetFloat(SpeedHash, Mathf.Clamp01(planar / _stats.MoveSpeed), 0.06f, dt);
            _move = Vector3.zero;
        }

        private void UpdateEmission(float now)
        {
            var color = Color.black;
            var active = false;
            if (now < _flashUntil)
            {
                color = _tuning.FlashColor * ((_flashUntil - now) / _tuning.FlashTime);
                active = true;
            }
            else if (!_dead && Faction == Faction.Blight && _hitTime >= 0f && now < _hitTime)
            {
                var span = Mathf.Max(0.01f, _hitTime - _swingStart);
                color = _tuning.TellColor * Mathf.Clamp01((now - _swingStart) / span);
                active = true;
            }
            if (active || _emissive)
            {
                SetEmission(color);
                _emissive = active;
            }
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
            p.y = _deadY - Mathf.Clamp01(t) * _tuning.CorpseSinkDepth;
            transform.position = p;
            if (t >= 1f)
            {
                _sunk = true;
                gameObject.SetActive(false);
                var game = SliceGame.Instance;
                if (game != null)
                {
                    game.OnSunk(this);
                }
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
            _flashUntil = Time.time + _tuning.FlashTime;
        }

        private void SetEmission(Color color)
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
