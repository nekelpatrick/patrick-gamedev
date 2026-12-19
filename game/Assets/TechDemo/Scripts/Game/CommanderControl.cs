using UnityEngine;

namespace TechDemo
{
    internal sealed class CommanderControl : MonoBehaviour
    {
        [SerializeField] private UnitTuning _knight = new UnitTuning(200f, 5.2f, 0.45f, 3f, 30f, 2.6f, 0f, 0f, 3.5f, 1f, 0);
        [SerializeField] private UnitTuning _beast = new UnitTuning(200f, 8f, 0.55f, 4f, 45f, 3f, 0f, 0f, 4f, 0.6f, 0);
        [SerializeField] private AttackStep[] _sword =
        {
            new AttackStep(30f, 140f, 2.6f, 4f, 0f, 0.28f, 0.08f, 0.45f, 0f, 0f),
            new AttackStep(30f, 140f, 2.6f, 4f, 0f, 0.28f, 0.08f, 0.45f, 0f, 0f),
            new AttackStep(60f, 150f, 2.8f, 11f, 4f, 0.46f, 0.16f, 0.9f, 0.1f, 0.3f)
        };
        [SerializeField] private AttackStep[] _claws =
        {
            new AttackStep(45f, 160f, 3f, 4f, 0f, 0.22f, 0.06f, 0.6f, 0f, 0f),
            new AttackStep(45f, 160f, 3f, 4f, 0f, 0.22f, 0.06f, 0.6f, 0f, 0f),
            new AttackStep(90f, 160f, 3f, 6f, 10f, 0.4f, 0.14f, 1.1f, 0.1f, 0.32f)
        };
        [SerializeField] private float _acceleration = 60f;
        [SerializeField] private float _footingShare = 1f;
        [SerializeField] private float _attackMoveShare = 0.25f;
        [SerializeField] private float _chainGrace = 0.32f;
        [SerializeField] private float _attackBuffer = 0.15f;
        [SerializeField] private float _dashBuffer = 0.2f;
        [SerializeField] private float _cancelAfterHit = 0.1f;
        [SerializeField] private float _cancelShare = 0.65f;
        [SerializeField] private float _autoAimRadius = 4f;
        [SerializeField] private float _autoAimDegrees = 75f;
        [SerializeField] private float _lightHold = 0.055f;
        [SerializeField] private float _heavyHold = 0.09f;
        [SerializeField] private float _selfHoldShare = 0.6f;
        [SerializeField] private int _sparksPerSwing = 3;
        [SerializeField] private float _dashDistance = 6f;
        [SerializeField] private float _dashSeconds = 0.16f;
        [SerializeField] private float _dashCooldown = 0.45f;
        [SerializeField] private float _dodgeWindow = 0.22f;
        [SerializeField] private bool _dodgeCounter = false;
        [SerializeField] private float _counterSeconds = 1.6f;
        [SerializeField] private float _dodgeSlowScale = 0.35f;
        [SerializeField] private float _dodgeSlowSeconds = 0.25f;
        [SerializeField] private float _dodgeDust = 1.6f;
        [SerializeField] private float _counterArc = 1.35f;
        [SerializeField] private float _counterReach = 0.6f;
        [SerializeField] private float _counterHold = 1.8f;
        [SerializeField] private float _howlRadius = 7f;
        [SerializeField] private float _howlCooldown = 8f;
        [SerializeField] private float _howlKnock = 13f;
        [SerializeField] private float _howlDamage = 10f;
        [SerializeField] private float _howlFear = 3f;
        [SerializeField] private float _regenDelay = 4f;
        [SerializeField] private float _knightRegen = 3f;
        [SerializeField] private float _markRadius = 1f;
        [SerializeField] private float _markWidth = 0.2f;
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
        private DodgeWindow _dodge;
        private Vector2 _dodgeFrom;
        private float _dashLeft;
        private CardActor _wolfCard;
        private Transform _anchor;
        private Unit _unit;
        private CommanderState _state;
        private Vector2 _dashDirection;
        private float _stateTime;
        private float _graceUntil;
        private float _dashReadyAt;
        private float _howlReadyAt;
        private float _stepTimer;
        private float _attackAt = float.NegativeInfinity;
        private float _dashAt = float.NegativeInfinity;
        private float _howlAt = float.NegativeInfinity;
        private float _reachBonus;
        private float _vigor;
        private int _dashGains;
        private int _extraStrikes;
        private int _step;
        private int _nextStep;
        private bool _queued;
        private bool _dodging;
        private bool _countering;
        private bool _landed;
        private bool _wolf;
        private bool _final;

        public Unit Unit => _unit;

        public CommanderMark Mark => _mark;

        public bool IsWolf => _wolf;

        public bool IsDown => _state == CommanderState.Down;

        public bool IsDashing => _state == CommanderState.Dash;

        public bool StaysDown => _final;

        public float Reach => (_wolf ? _claws[0].Reach : _sword[0].Reach) + _reachBonus;

        public float DashCooldown => GainPlan.DashCooldown(_dashCooldown, _dashGains);

        public int ChainLength => (_wolf ? _claws.Length : _sword.Length) + _extraStrikes;

        public float HowlLeft => Mathf.Max(0f, _howlReadyAt - Time.time);

        public float DashLeft => Mathf.Max(0f, _dashReadyAt - Time.time);

        public int Dodges => _dodge.Dodges;

#if UNITY_INCLUDE_TESTS
        public int ChainStep => _step;

        public bool Countering => _state == CommanderState.Attack && _countering;
#endif

        public Unit Setup(DemoGame game, DemoContext context, Roster roster, Combat combat, Transform anchor, Vector2 spawn)
        {
            _game = game;
            _context = context;
            _roster = roster;
            _combat = combat;
            _dodge = new DodgeWindow(_dodgeWindow, _dodgeCounter ? _counterSeconds : 0f);
            _anchor = anchor;
            var world = new Vector3(spawn.x, 0f, spawn.y);
            anchor.position = world;
            _manCard = CardFactory.Create(UnitKind.Commander, world, anchor, context);
            _manCard.WarmTint(GamePalette.DownTint);
            _manCard.SetFlashShare(_heroFlashShare);
            _unit = roster.Adopt(_manCard, anchor, UnitKind.Commander, _knight, spawn);
            _unit.Facing = Vector2.right;
            _state = CommanderState.Free;
            _mark = new CommanderMark(anchor, context.Arena != null ? context.Arena.GlowMaterial : null, _markRadius, _markWidth);
            return _unit;
        }

        public void Tick(GameInput input, float deltaTime, float now, bool canAct)
        {
            if (canAct)
            {
                Remember(input, now);
            }
            if (deltaTime <= 0f)
            {
                return;
            }
            var unit = _unit;
            if (_mark != null)
            {
                _mark.Tick(_context.Lighting != null ? _context.Lighting.Night : 0f, _markStrength, _state != CommanderState.Down, _dodge.CounterReady(now));
            }
            if (_dodging && !_dodge.IsOpen(now))
            {
                _dodging = false;
                unit.Invulnerable = _state == CommanderState.Down;
            }
            if (unit.HitHold > 0f && _state != CommanderState.Down)
            {
                return;
            }
            _stateTime += deltaTime;
            if (_state == CommanderState.Down)
            {
                unit.Move = Vector2.zero;
                if (!_final && _stateTime >= _downSeconds)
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
                if (AimMath.Buffered(_dashAt, now, _dashBuffer))
                {
                    TryDash(move, now);
                }
                if (_wolf && AimMath.Buffered(_howlAt, now, _attackBuffer))
                {
                    TryHowl(now);
                }
                if (AimMath.Buffered(_attackAt, now, _attackBuffer))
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
                    TickHowl(input);
                    break;
                default:
                    TickFree(input, move, deltaTime);
                    break;
            }
            Regenerate(deltaTime, now);
            Footsteps(deltaTime);
        }

        public void ApplyGain(CommanderGain gain)
        {
            switch (gain)
            {
                case CommanderGain.Reach:
                    _reachBonus += GainPlan.ReachStep;
                    break;
                case CommanderGain.Dash:
                    _dashGains++;
                    break;
                case CommanderGain.Strike:
                    _extraStrikes++;
                    break;
                case CommanderGain.Vigor:
                    _vigor += GainPlan.VigorStep;
                    _unit.MaxHealth += GainPlan.VigorStep;
                    if (_state != CommanderState.Down)
                    {
                        _unit.Health = Mathf.Min(_unit.MaxHealth, _unit.Health + GainPlan.VigorStep);
                    }
                    break;
            }
        }

        public void BecomeWolf(bool loud)
        {
            if (_wolf)
            {
                return;
            }
            _wolf = true;
            Swap(WolfCard(), _manCard, UnitKind.Wolf, _beast);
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

        public void Down(Vector2 direction, bool final)
        {
            var unit = _unit;
            EndDash();
            _dodge.Close();
            _final = final;
            _state = CommanderState.Down;
            _stateTime = 0f;
            _queued = false;
            Forget();
            unit.Health = 0f;
            unit.Invulnerable = true;
            unit.HitHold = 0f;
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

        private void Remember(GameInput input, float now)
        {
            if (input.Attack)
            {
                _attackAt = now;
            }
            if (input.Dash)
            {
                _dashAt = now;
            }
            if (input.Howl)
            {
                _howlAt = now;
            }
        }

        private void Forget()
        {
            _attackAt = float.NegativeInfinity;
            _dashAt = float.NegativeInfinity;
            _howlAt = float.NegativeInfinity;
        }

        private CardActor WolfCard()
        {
            if (_wolfCard == null)
            {
                _wolfCard = CardFactory.Create(UnitKind.Wolf, _anchor.position, _anchor, _context);
                _wolfCard.gameObject.SetActive(false);
                _wolfCard.WarmTint(GamePalette.DownTint);
            }
            return _wolfCard;
        }

        private void Swap(CardActor next, CardActor previous, UnitKind kind, UnitTuning tuning)
        {
            var share = _unit.MaxHealth > 0f ? _unit.Health / _unit.MaxHealth : 1f;
            next.gameObject.SetActive(true);
            next.ResetForReuse();
            next.SetFlashShare(_heroFlashShare);
            previous.gameObject.SetActive(false);
            _roster.Retune(_unit, kind, tuning, next);
            _unit.MaxHealth = tuning.MaxHealth + _vigor;
            _unit.Health = Mathf.Max(1f, _unit.MaxHealth * share);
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
            unit.Move = Vector2.MoveTowards(unit.Move, move * (unit.Speed * FootingMath.Share(unit.Footing, _footingShare)), _acceleration * deltaTime);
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
                    _attackAt = float.NegativeInfinity;
                    StartAttack(now <= _graceUntil ? _nextStep : 0, input);
                    break;
                case CommanderState.Attack:
                case CommanderState.Dash:
                case CommanderState.Howl:
                    _attackAt = float.NegativeInfinity;
                    _queued = true;
                    break;
            }
        }

        private void StartAttack(int step, GameInput input)
        {
            _state = CommanderState.Attack;
            _countering = _dodge.TakeCounter(Time.time);
            _step = _countering ? ChainLength - 1 : Mathf.Clamp(step, 0, ChainLength - 1);
            _stateTime = 0f;
            _landed = false;
            _queued = false;
            Aim(input);
            var unit = _unit;
            var swing = StepAt(_step);
            unit.Card.PlayAttack(new Vector3(unit.Facing.x, 0f, unit.Facing.y), swing.HitAt);
            var heavy = _step == ChainLength - 1;
            _combat.Sound(SfxKind.Swing, unit.World, heavy ? 0.9f : 0.65f, 0.04f);
        }

        private AttackStep StepAt(int chainIndex)
        {
            var steps = _wolf ? _claws : _sword;
            return steps[AimMath.StepIndex(chainIndex, ChainLength, steps.Length)];
        }

        private void Aim(GameInput input)
        {
            var unit = _unit;
            if (input.MouseAim)
            {
                FaceToward(new Vector2(input.AimPoint.x, input.AimPoint.z));
                return;
            }
            var moving = input.Move.sqrMagnitude > 0.04f;
            var forward = moving ? input.Move.normalized : unit.Facing;
            var cosHalf = Mathf.Cos(_autoAimDegrees * Mathf.Deg2Rad);
            var target = _roster.NearestInFront(unit.Position, forward, _autoAimRadius + _reachBonus, cosHalf, Team.Rust);
            if (target != null)
            {
                FaceToward(target.Position);
                return;
            }
            if (moving)
            {
                unit.Facing = forward;
                return;
            }
            if (_game.NearHeldSurvivor(unit.Position, Reach + 1.5f, out var cocoon))
            {
                FaceToward(cocoon);
                return;
            }
            if (_game.Walls != null && _game.Walls.NearestCyst(unit.Position, Reach + 2f, out var cyst))
            {
                FaceToward(cyst);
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
            var step = StepAt(_step);
            var unit = _unit;
            var lungeWindow = step.Duration * 0.6f;
            var lunge = _stateTime < lungeWindow ? step.Lunge / lungeWindow : 0f;
            var wanted = move * (unit.Speed * _attackMoveShare) + unit.Facing * lunge;
            unit.Move = Vector2.MoveTowards(unit.Move, wanted, _acceleration * 2f * deltaTime);
            if (!_landed && _stateTime >= step.HitAt)
            {
                _landed = true;
                Resolve(step, _step == ChainLength - 1);
            }
            if (_queued && _landed && _stateTime >= AimMath.CancelAt(step.HitAt, step.Duration, _cancelAfterHit, _cancelShare))
            {
                StartAttack(_step >= ChainLength - 1 ? 0 : _step + 1, input);
                return;
            }
            if (_stateTime < step.Duration)
            {
                return;
            }
            var last = _step >= ChainLength - 1;
            _state = CommanderState.Free;
            _nextStep = last ? 0 : _step + 1;
            _graceUntil = last ? 0f : now + _chainGrace;
        }

        private void Resolve(AttackStep step, bool heavy)
        {
            var unit = _unit;
            var origin = unit.Position;
            var facing = unit.Facing;
            var reach = step.Reach + _reachBonus + (_countering ? _counterReach : 0f);
            var arc = _countering ? Mathf.Min(360f, step.Arc * _counterArc) : step.Arc;
            var stun = heavy ? 0.45f : 0.2f;
            var hits = _combat.Sweep(unit, origin, facing, reach, arc, step.Damage, step.Knock, step.Lift, stun, Team.Rust, true);
            Weigh(facing, heavy);
            hits += _game.StrikeMouths(origin, facing, reach, arc, step.Damage);
            hits += _game.StrikeSurvivor(origin, facing, reach, arc, step.Damage);
            hits += _game.Walls != null ? _game.Walls.Strike(origin, facing, reach, arc, unit, hits > 0) : 0;
            if (_game.Walls != null && _game.Walls.Deflected)
            {
                _state = CommanderState.Free;
                _stateTime = 0f;
                _step = 0;
                _nextStep = 0;
                _queued = false;
                _graceUntil = 0f;
            }
            hits += _combat.HitProps(origin, facing, reach, arc, step.Damage, step.Knock * 1.5f + 3f, Team.Order);
            var facing3 = new Vector3(facing.x, 0f, facing.y);
            var slashAt = unit.World + Vector3.up * (unit.Lift + unit.Card.Height * 0.5f) + facing3 * (reach * 0.45f);
            _combat.Effect(_wolf ? VfxKind.ClawSlash : VfxKind.Slash, slashAt, facing3, reach / 2.6f * (heavy ? 1.35f : 1f));
            if (_countering)
            {
                _combat.Effect(VfxKind.GoldSparks, slashAt, facing3, 1.1f);
            }
            if (heavy || _wolf)
            {
                _game.BurnStrike(origin + facing * (reach * _burnReachShare), _wolf ? (heavy ? _clawHeavyBurn : _clawBurn) : _heavyBurn);
            }
            if (heavy)
            {
                Slam(origin + facing * (reach * 0.55f), facing3);
            }
            if (hits <= 0)
            {
                return;
            }
            if (_context.HitStop != null)
            {
                _context.HitStop.Freeze(_countering ? step.Freeze * _counterHold : step.Freeze);
            }
            if (_context.CameraRig != null)
            {
                if (heavy && step.Trauma > 0f)
                {
                    _context.CameraRig.AddTrauma(step.Trauma);
                }
                _context.CameraRig.Kick(facing3, heavy ? 0.3f : 0.06f);
            }
        }

        private void Weigh(Vector2 facing, bool heavy)
        {
            var hold = heavy ? _heavyHold : _lightHold;
            var count = _combat.SweptCount;
            var facing3 = new Vector3(facing.x, 0f, facing.y);
            for (var i = 0; i < count; i++)
            {
                var struck = _combat.Swept(i);
                if (struck.Alive && hold > struck.HitHold)
                {
                    struck.HitHold = hold;
                }
                if (i < _sparksPerSwing && Combat.HitVfx(struck.Kind) != VfxKind.HitSpark)
                {
                    _combat.Effect(VfxKind.HitSpark, struck.Chest - facing3 * (struck.Radius * 0.5f), facing3, heavy ? 1.2f : 0.75f);
                }
            }
            if (count > 0)
            {
                _unit.HitHold = Mathf.Max(_unit.HitHold, hold * _selfHoldShare);
            }
        }

        private void Slam(Vector2 point, Vector3 facing3)
        {
            var at = new Vector3(point.x, 0f, point.y);
            _combat.Effect(VfxKind.Dust, at, Vector3.up + facing3 * 0.4f, 1.5f);
            _combat.Sound(SfxKind.HitMetal, at, 0.8f, 0.05f);
            if (_context.Arena != null)
            {
                _context.Arena.Shockwave(at, 3f, 8f);
            }
        }

        private void TryDash(Vector2 move, float now)
        {
            if (now < _dashReadyAt || _state == CommanderState.Dash || _state == CommanderState.Howl)
            {
                return;
            }
            if (_state == CommanderState.Attack && !_landed)
            {
                return;
            }
            var unit = _unit;
            if (_state == CommanderState.Attack)
            {
                unit.Card.CancelAttack();
            }
            _dashAt = float.NegativeInfinity;
            _dashDirection = move.sqrMagnitude > 0.01f ? move.normalized : unit.Facing;
            unit.Facing = _dashDirection;
            _state = CommanderState.Dash;
            _stateTime = 0f;
            _queued = false;
            unit.Invulnerable = true;
            unit.Ghost = true;
            _dodge.Open(now);
            _dodging = true;
            _dodgeFrom = unit.Position;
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
            _dashReadyAt = now + DashCooldown;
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
            _unit.Ghost = false;
        }

        internal bool TryDodge(in ThreatArea area, float now)
        {
            var unit = _unit;
            if (_state == CommanderState.Down || !_dodge.IsOpen(now))
            {
                return false;
            }
            if (!area.Covers(unit.Position, unit.Radius) && !area.Covers(_dodgeFrom, unit.Radius))
            {
                return false;
            }
            if (!_dodge.TryDodge(now))
            {
                return false;
            }
            var from = new Vector3(_dodgeFrom.x, 0f, _dodgeFrom.y);
            _combat.Effect(VfxKind.Dust, from, Vector3.up, _dodgeDust);
            _combat.Sound(SfxKind.Dash, unit.World, 1f, 0.04f);
            _combat.Sound(SfxKind.Swing, from, 0.6f, 0.04f);
            if (!_dodgeCounter)
            {
                return true;
            }
            _combat.Effect(VfxKind.GoldSparks, unit.Chest, Vector3.up, 0.7f);
            if (_context.HitStop != null)
            {
                _context.HitStop.SlowMotion(_dodgeSlowScale, _dodgeSlowSeconds);
            }
            return true;
        }

        private void TryHowl(float now)
        {
            if (now < _howlReadyAt || _state == CommanderState.Dash || _state == CommanderState.Howl)
            {
                return;
            }
            if (_state == CommanderState.Attack && !_landed)
            {
                return;
            }
            _howlAt = float.NegativeInfinity;
            _state = CommanderState.Howl;
            _stateTime = 0f;
            _landed = false;
            _queued = false;
            _howlReadyAt = now + _howlCooldown;
            _unit.Card.PlayAttack(Vector3.up);
        }

        private void TickHowl(GameInput input)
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
            if (_stateTime < 0.5f)
            {
                return;
            }
            _state = CommanderState.Free;
            _stateTime = 0f;
            if (_queued)
            {
                StartAttack(0, input);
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
    }
}
