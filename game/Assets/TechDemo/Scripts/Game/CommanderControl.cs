using UnityEngine;

namespace TechDemo
{
    internal sealed class CommanderControl : MonoBehaviour
    {
        [SerializeField] private UnitTuning _knight = new UnitTuning(200f, 5.2f, 0.45f, 3f, 30f, 2.6f, 0f, 0f, 3.5f, 1f, 0);
        [SerializeField] private UnitTuning _beast = new UnitTuning(200f, 8f, 0.55f, 4f, 45f, 3f, 0f, 0f, 4f, 0.6f, 0);
        [SerializeField] private AttackStep[] _sword =
        {
            new AttackStep(30f, 140f, 2.6f, 3.5f, 0f, 0.28f, 0.08f, 0.45f, 0.045f, 0f),
            new AttackStep(30f, 140f, 2.6f, 3.5f, 0f, 0.28f, 0.08f, 0.45f, 0.045f, 0f),
            new AttackStep(55f, 140f, 2.6f, 9f, 0f, 0.46f, 0.16f, 0.9f, 0.08f, 0.22f)
        };
        [SerializeField] private AttackStep[] _claws =
        {
            new AttackStep(45f, 160f, 3f, 4f, 0f, 0.22f, 0.06f, 0.6f, 0.05f, 0.05f),
            new AttackStep(45f, 160f, 3f, 4f, 0f, 0.22f, 0.06f, 0.6f, 0.05f, 0.05f),
            new AttackStep(90f, 160f, 3f, 5f, 10f, 0.4f, 0.14f, 1.1f, 0.09f, 0.3f)
        };
        [SerializeField] private float _acceleration = 60f;
        [SerializeField] private float _attackMoveShare = 0.25f;
        [SerializeField] private float _chainGrace = 0.32f;
        [SerializeField] private float _bufferOpens = 0.3f;
        [SerializeField] private float _autoAimRadius = 3.6f;
        [SerializeField] private float _dashDistance = 6f;
        [SerializeField] private float _dashSeconds = 0.16f;
        [SerializeField] private float _dashCooldown = 0.45f;
        [SerializeField] private float _howlRadius = 7f;
        [SerializeField] private float _howlCooldown = 8f;
        [SerializeField] private float _howlKnock = 13f;
        [SerializeField] private float _howlDamage = 10f;
        [SerializeField] private float _howlFear = 3f;
        [SerializeField] private float _regenDelay = 4f;
        [SerializeField] private float _knightRegen = 3f;
        [SerializeField] private float _markRadius = 0.72f;
        [SerializeField] private float _markWidth = 0.24f;
        [SerializeField] private float _markStrength = 0.85f;
        [SerializeField] private float _beastRegen = 6f;
        [SerializeField] private float _downSeconds = 4f;
        [SerializeField] private float _riseHealth = 0.6f;
        [SerializeField] private float _riseRadius = 4.5f;
        [SerializeField] private float _knightStepEvery = 0.34f;
        [SerializeField] private float _beastStepEvery = 0.22f;
        [SerializeField] private float _heavyBurn = 1.8f;
        [SerializeField] private float _clawBurn = 1.2f;
        [SerializeField] private float _clawHeavyBurn = 2.1f;
        [SerializeField] private float _burnReachShare = 0.6f;
        [SerializeField] private float _heroFlashShare = 0.45f;

        private DemoGame _game;
        private DemoContext _context;
        private Roster _roster;
        private Combat _combat;
        private CardActor _manCard;
        private CommanderMark _mark;
        private float _dashLeft;
        private CardActor _wolfCard;
        private Unit _unit;
        private CommanderState _state;
        private Vector2 _dashDirection;
        private float _stateTime;
        private float _graceUntil;
        private float _dashReadyAt;
        private float _howlReadyAt;
        private float _stepTimer;
        private int _step;
        private int _nextStep;
        private bool _queued;
        private bool _landed;
        private bool _wolf;
        private bool _heldAttack;
        private bool _heldDash;
        private bool _heldHowl;

        public Unit Unit => _unit;

        public CommanderMark Mark => _mark;

        public bool IsWolf => _wolf;

        public bool IsDown => _state == CommanderState.Down;

        public bool IsDashing => _state == CommanderState.Dash;

        public float Reach => _wolf ? _claws[0].Reach : _sword[0].Reach;

        public float HowlLeft => Mathf.Max(0f, _howlReadyAt - Time.time);

        public float DashLeft => Mathf.Max(0f, _dashReadyAt - Time.time);

        public Unit Setup(DemoGame game, DemoContext context, Roster roster, Combat combat, Transform anchor, Vector2 spawn)
        {
            _game = game;
            _context = context;
            _roster = roster;
            _combat = combat;
            var world = new Vector3(spawn.x, 0f, spawn.y);
            anchor.position = world;
            _manCard = CardFactory.Create(UnitKind.Commander, world, anchor, context);
            _wolfCard = CardFactory.Create(UnitKind.Wolf, world, anchor, context);
            _wolfCard.gameObject.SetActive(false);
            _manCard.WarmTint(GamePalette.DownTint);
            _wolfCard.WarmTint(GamePalette.DownTint);
            _manCard.SetFlashShare(_heroFlashShare);
            _wolfCard.SetFlashShare(_heroFlashShare);
            _unit = roster.Adopt(_manCard, anchor, UnitKind.Commander, _knight, spawn);
            _unit.Facing = Vector2.right;
            _state = CommanderState.Free;
            _mark = new CommanderMark(anchor, context.Arena != null ? context.Arena.GlowMaterial : null, _markRadius, _markWidth);
            return _unit;
        }

        public void Tick(GameInput input, float deltaTime, float now, bool canAct)
        {
            if (deltaTime <= 0f)
            {
                if (canAct)
                {
                    _heldAttack |= input.Attack;
                    _heldDash |= input.Dash;
                    _heldHowl |= input.Howl;
                }
                return;
            }
            var attack = input.Attack || _heldAttack;
            var dash = input.Dash || _heldDash;
            var howl = input.Howl || _heldHowl;
            _heldAttack = false;
            _heldDash = false;
            _heldHowl = false;
            var unit = _unit;
            _stateTime += deltaTime;
            if (_mark != null)
            {
                _mark.Tick(_context.Lighting != null ? _context.Lighting.Night : 0f, _markStrength, _state != CommanderState.Down);
            }
            if (_state == CommanderState.Down)
            {
                unit.Move = Vector2.zero;
                if (_stateTime >= _downSeconds)
                {
                    Rise();
                }
                return;
            }
            unit.StunTimer = Mathf.Max(0f, unit.StunTimer - deltaTime);
            var stunned = unit.StunTimer > 0f || unit.Airborne;
            var move = stunned ? Vector2.zero : input.Move;
            if (canAct && !stunned)
            {
                if (dash)
                {
                    TryDash(move, now);
                }
                if (howl && _wolf)
                {
                    TryHowl(now);
                }
                if (attack)
                {
                    PressAttack(input, now);
                }
            }
            switch (_state)
            {
                case CommanderState.Attack:
                    TickAttack(input, move, deltaTime, now);
                    break;
                case CommanderState.Dash:
                    TickDash(input, now, deltaTime);
                    break;
                case CommanderState.Howl:
                    TickHowl(now);
                    break;
                default:
                    TickFree(input, move, deltaTime);
                    break;
            }
            Regenerate(deltaTime, now);
            Footsteps(deltaTime);
        }

        public void BecomeWolf(bool loud)
        {
            if (_wolf)
            {
                return;
            }
            _wolf = true;
            Swap(_wolfCard, _manCard, UnitKind.Wolf, _beast);
            if (!loud)
            {
                return;
            }
            var unit = _unit;
            _combat.Effect(VfxKind.WolfTransform, unit.Chest, Vector3.up, 1.5f);
            _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, 2.4f);
            _combat.Sound(SfxKind.Transform, unit.World, 1f, 0.2f);
            _combat.Sound(SfxKind.Howl, unit.World, 1f, 0.2f);
            if (_context.Lighting != null)
            {
                _context.Lighting.Flash(GamePalette.WolfFlash, 3f, 0.45f);
            }
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(0.6f);
            }
            if (_context.Arena != null)
            {
                _context.Arena.Shockwave(unit.World, 5f, 8f);
            }
            Repel(5f, 9f, 0f, 0.6f, 1.5f);
        }

        public void BecomeMan(bool loud)
        {
            if (!_wolf)
            {
                return;
            }
            _wolf = false;
            Swap(_manCard, _wolfCard, UnitKind.Commander, _knight);
            if (!loud)
            {
                return;
            }
            var unit = _unit;
            _combat.Effect(VfxKind.WolfTransform, unit.Chest, Vector3.up, 1.1f);
            _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, 1.6f);
            _combat.Sound(SfxKind.Transform, unit.World, 0.8f, 0.2f);
            if (_context.Lighting != null)
            {
                _context.Lighting.Flash(GamePalette.DawnFlash, 2.5f, 0.6f);
            }
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(0.3f);
            }
        }

        public void Down(Vector2 direction)
        {
            if (_state == CommanderState.Down)
            {
                return;
            }
            var unit = _unit;
            EndDash();
            _state = CommanderState.Down;
            _stateTime = 0f;
            _queued = false;
            unit.Health = 0f;
            unit.Invulnerable = true;
            unit.Move = Vector2.zero;
            unit.Knock += direction * 6f;
            unit.Card.PlayHit(new Vector3(direction.x, 0f, direction.y), 1f);
            unit.Card.SetTint(GamePalette.DownTint);
            _combat.Sound(SfxKind.Hurt, unit.World, 1f, 0.1f);
            _combat.Sound(SfxKind.Bell, unit.World, 0.7f, 0.5f);
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(0.7f);
            }
            if (_context.HitStop != null)
            {
                _context.HitStop.SlowMotion(0.4f, 0.8f);
            }
        }

        private void Swap(CardActor next, CardActor previous, UnitKind kind, UnitTuning tuning)
        {
            next.gameObject.SetActive(true);
            next.ResetForReuse();
            next.SetFlashShare(_heroFlashShare);
            previous.gameObject.SetActive(false);
            _roster.Retune(_unit, kind, tuning, next);
            if (_state == CommanderState.Down)
            {
                next.SetTint(GamePalette.DownTint);
                _unit.Health = 0f;
            }
            else if (_state != CommanderState.Dash)
            {
                _state = CommanderState.Free;
                _stateTime = 0f;
            }
            _step = 0;
            _nextStep = 0;
            _queued = false;
            _graceUntil = 0f;
        }

        private void Rise()
        {
            var unit = _unit;
            _state = CommanderState.Free;
            _stateTime = 0f;
            unit.Invulnerable = false;
            unit.StunTimer = 0f;
            unit.Health = unit.MaxHealth * _riseHealth;
            unit.LastHurt = Time.time;
            unit.Card.SetTint(Color.white);
            _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, 2.6f);
            _combat.Sound(SfxKind.Bell, unit.World, 0.9f, 0.3f);
            if (_context.Arena != null)
            {
                _context.Arena.Shockwave(unit.World, _riseRadius, 10f);
            }
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(0.4f);
            }
            Repel(_riseRadius, 12f, 0f, 0.5f, 0f);
            _game.CommanderRose();
        }

        private void TickFree(GameInput input, Vector2 move, float deltaTime)
        {
            var unit = _unit;
            unit.Move = Vector2.MoveTowards(unit.Move, move * unit.Speed, _acceleration * deltaTime);
            if (input.MouseAim)
            {
                FaceToward(new Vector2(input.AimPoint.x, input.AimPoint.z));
            }
            else if (move.sqrMagnitude > 0.01f)
            {
                unit.Facing = move.normalized;
            }
        }

        private void PressAttack(GameInput input, float now)
        {
            switch (_state)
            {
                case CommanderState.Free:
                    StartAttack(now <= _graceUntil ? _nextStep : 0, input);
                    break;
                case CommanderState.Attack:
                    if (_stateTime >= Steps()[_step].Duration * _bufferOpens)
                    {
                        _queued = true;
                    }
                    break;
                case CommanderState.Dash:
                    _queued = true;
                    break;
            }
        }

        private void StartAttack(int step, GameInput input)
        {
            var steps = Steps();
            _state = CommanderState.Attack;
            _step = Mathf.Clamp(step, 0, steps.Length - 1);
            _stateTime = 0f;
            _landed = false;
            _queued = false;
            Aim(input);
            var unit = _unit;
            unit.Card.PlayAttack(new Vector3(unit.Facing.x, 0f, unit.Facing.y), steps[_step].HitAt);
            var heavy = _step == steps.Length - 1;
            _combat.Sound(SfxKind.Swing, unit.World, heavy ? 0.9f : 0.65f, 0.04f);
        }

        private void Aim(GameInput input)
        {
            var unit = _unit;
            if (input.MouseAim)
            {
                FaceToward(new Vector2(input.AimPoint.x, input.AimPoint.z));
                return;
            }
            if (input.Move.sqrMagnitude > 0.04f)
            {
                unit.Facing = input.Move.normalized;
                return;
            }
            var target = _roster.Nearest(unit.Position, _autoAimRadius, Team.Rust);
            if (target != null)
            {
                FaceToward(target.Position);
                return;
            }
            if (_game.NearHeldSurvivor(unit.Position, Reach + 1.5f, out var cocoon))
            {
                FaceToward(cocoon);
                return;
            }
            if (_game.NearestOpenMouth(unit.Position, Reach + 5f, out var mouth))
            {
                FaceToward(mouth);
            }
        }

        private void FaceToward(Vector2 point)
        {
            var offset = point - _unit.Position;
            if (offset.sqrMagnitude > 0.04f)
            {
                _unit.Facing = offset.normalized;
            }
        }

        private void TickAttack(GameInput input, Vector2 move, float deltaTime, float now)
        {
            var steps = Steps();
            var step = steps[_step];
            var unit = _unit;
            var lungeWindow = step.Duration * 0.6f;
            var lunge = _stateTime < lungeWindow ? step.Lunge / lungeWindow : 0f;
            var wanted = move * (unit.Speed * _attackMoveShare) + unit.Facing * lunge;
            unit.Move = Vector2.MoveTowards(unit.Move, wanted, _acceleration * 2f * deltaTime);
            if (!_landed && _stateTime >= step.HitAt)
            {
                _landed = true;
                Resolve(step, _step == steps.Length - 1);
            }
            if (_stateTime < step.Duration)
            {
                return;
            }
            var last = _step >= steps.Length - 1;
            var next = last ? 0 : _step + 1;
            if (_queued)
            {
                StartAttack(next, input);
                return;
            }
            _state = CommanderState.Free;
            _nextStep = next;
            _graceUntil = last ? 0f : now + _chainGrace;
        }

        private void Resolve(AttackStep step, bool heavy)
        {
            var unit = _unit;
            var origin = unit.Position;
            var facing = unit.Facing;
            var stun = heavy ? 0.45f : 0.2f;
            var hits = _combat.Sweep(unit, origin, facing, step.Reach, step.Arc, step.Damage, step.Knock, step.Lift, stun, Team.Rust, true);
            hits += _game.StrikeMouths(origin, facing, step.Reach, step.Arc, step.Damage);
            hits += _game.StrikeSurvivor(origin, facing, step.Reach, step.Arc, step.Damage);
            hits += _combat.HitProps(origin, facing, step.Reach, step.Arc, step.Damage, step.Knock * 1.5f + 3f, Team.Order);
            var facing3 = new Vector3(facing.x, 0f, facing.y);
            var slashAt = unit.World + Vector3.up * (unit.Lift + unit.Card.Height * 0.5f) + facing3 * (step.Reach * 0.45f);
            _combat.Effect(_wolf ? VfxKind.ClawSlash : VfxKind.Slash, slashAt, facing3, step.Reach / 2.6f * (heavy ? 1.3f : 1f));
            if (heavy || _wolf)
            {
                _game.BurnStrike(origin + facing * (step.Reach * _burnReachShare), _wolf ? (heavy ? _clawHeavyBurn : _clawBurn) : _heavyBurn);
            }
            if (hits <= 0)
            {
                return;
            }
            if (_context.HitStop != null)
            {
                _context.HitStop.Freeze(Mathf.Min(0.09f, step.Freeze + Mathf.Min(hits, 6) * 0.003f));
            }
            if (_context.CameraRig != null)
            {
                if (step.Trauma > 0f)
                {
                    _context.CameraRig.AddTrauma(step.Trauma);
                }
                _context.CameraRig.Kick(facing3, heavy ? 0.35f : 0.15f);
            }
        }

        private void TryDash(Vector2 move, float now)
        {
            if (now < _dashReadyAt || _state == CommanderState.Dash || _state == CommanderState.Howl)
            {
                return;
            }
            var unit = _unit;
            _dashDirection = move.sqrMagnitude > 0.01f ? move.normalized : unit.Facing;
            unit.Facing = _dashDirection;
            _state = CommanderState.Dash;
            _stateTime = 0f;
            _queued = false;
            unit.Invulnerable = true;
            unit.Ghost = true;
            _dashLeft = _dashDistance;
            unit.Move = _dashDirection * (_dashDistance / _dashSeconds);
            _combat.Effect(VfxKind.Dust, unit.World, new Vector3(-_dashDirection.x, 0.2f, -_dashDirection.y), 1.1f);
            _combat.Sound(SfxKind.Dash, unit.World, 0.8f, 0.05f);
        }

        private void TickDash(GameInput input, float now, float deltaTime)
        {
            var unit = _unit;
            if (_dashLeft > 0.0001f)
            {
                var step = DashMath.Step(_dashLeft, _dashDistance / _dashSeconds, deltaTime);
                _dashLeft -= step;
                unit.Move = _dashDirection * (step / deltaTime);
                return;
            }
            EndDash();
            unit.Move = _dashDirection * unit.Speed;
            _dashReadyAt = now + _dashCooldown;
            _combat.Effect(VfxKind.Dust, unit.World, new Vector3(_dashDirection.x, 0.2f, _dashDirection.y), 0.7f);
            _state = CommanderState.Free;
            _stateTime = 0f;
            if (_queued)
            {
                StartAttack(0, input);
            }
        }

        private void OnDestroy()
        {
            if (_mark != null)
            {
                _mark.Dispose();
            }
        }

        private void EndDash()
        {
            _unit.Invulnerable = false;
            _unit.Ghost = false;
        }

        private void TryHowl(float now)
        {
            if (now < _howlReadyAt || _state == CommanderState.Dash || _state == CommanderState.Howl)
            {
                return;
            }
            _state = CommanderState.Howl;
            _stateTime = 0f;
            _landed = false;
            _queued = false;
            _howlReadyAt = now + _howlCooldown;
            _unit.Card.PlayAttack(Vector3.up);
        }

        private void TickHowl(float now)
        {
            var unit = _unit;
            unit.Move = Vector2.zero;
            if (!_landed && _stateTime >= 0.16f)
            {
                _landed = true;
                _combat.Sound(SfxKind.Howl, unit.World, 1f, 0.1f);
                _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, _howlRadius * 0.5f);
                _combat.Effect(VfxKind.WolfTransform, unit.Chest, Vector3.up, 0.8f);
                if (_context.Arena != null)
                {
                    _context.Arena.Shockwave(unit.World, _howlRadius, 12f);
                }
                if (_context.CameraRig != null)
                {
                    _context.CameraRig.AddTrauma(0.45f);
                }
                if (_context.HitStop != null)
                {
                    _context.HitStop.Freeze(0.06f);
                }
                Repel(_howlRadius, _howlKnock, _howlDamage, 0.35f, _howlFear);
            }
            if (_stateTime >= 0.5f)
            {
                _state = CommanderState.Free;
                _stateTime = 0f;
            }
        }

        private void Repel(float radius, float knock, float damage, float stun, float fear)
        {
            var center = _unit.Position;
            var horde = _roster.Horde;
            var radiusSqr = radius * radius;
            for (var i = 0; i < horde.Count; i++)
            {
                var enemy = horde[i];
                if (!enemy.Alive || enemy.Asleep)
                {
                    continue;
                }
                var offset = enemy.Position - center;
                var sqr = offset.sqrMagnitude;
                if (sqr > radiusSqr)
                {
                    continue;
                }
                var distance = Mathf.Sqrt(sqr);
                var direction = distance > 0.001f ? offset / distance : Vector2.up;
                var falloff = 1f - 0.5f * distance / radius;
                if (damage > 0f)
                {
                    _combat.Strike(enemy, _unit, damage, direction, knock * falloff, 0f, stun, true);
                }
                else
                {
                    enemy.Knock += direction * (knock * falloff / Mathf.Sqrt(Mathf.Max(0.25f, enemy.Mass)));
                    _combat.Stagger(enemy, stun);
                }
                if (fear > enemy.FearTimer)
                {
                    enemy.FearTimer = fear;
                }
            }
        }

        private void Regenerate(float deltaTime, float now)
        {
            var unit = _unit;
            if (unit.Health >= unit.MaxHealth || now - unit.LastHurt < _regenDelay)
            {
                return;
            }
            unit.Health = Mathf.Min(unit.MaxHealth, unit.Health + (_wolf ? _beastRegen : _knightRegen) * deltaTime);
        }

        private void Footsteps(float deltaTime)
        {
            var unit = _unit;
            if (_state != CommanderState.Free || unit.Move.sqrMagnitude < 1f || unit.Airborne)
            {
                _stepTimer = 0.05f;
                return;
            }
            _stepTimer -= deltaTime;
            if (_stepTimer > 0f)
            {
                return;
            }
            _stepTimer = _wolf ? _beastStepEvery : _knightStepEvery;
            _combat.Sound(SfxKind.Step, unit.World, _wolf ? 0.45f : 0.35f, 0.08f);
        }

        private AttackStep[] Steps()
        {
            return _wolf ? _claws : _sword;
        }
    }
}
