using PatrickGamedev.Core;
using UnityEngine;

namespace Slice
{
    public sealed class SliceSound : MonoBehaviour
    {
        private const int SwingLightKind = 0;
        private const int SwingHeavyKind = 1;
        private const int SwipeKind = 2;
        private const int RaspKind = 3;
        private const int GroanKind = 4;
        private const int FleshLightKind = 5;
        private const int FleshHeavyKind = 6;
        private const int ArmorKind = 7;
        private const int DeathUndeadKind = 8;
        private const int DeathSoldierKind = 9;
        private const int DeathHeroKind = 10;
        private const int StepKind = 11;
        private const int DashKind = 12;
        private const int RiseKind = 13;
        private const int MouthHitKind = 14;
        private const int MouthClosedKind = 15;
        private const int BellKind = 16;
        private const int BirdsKind = 17;
        private const int HeroSwingKind = 18;
        private const int HeroFleshLightKind = 19;
        private const int HeroFleshHeavyKind = 20;
        private const int HeroArmorKind = 21;
        private const int KindCount = 22;

        [SerializeField] private SliceSoundTuning _tuning;
        [SerializeField] private Camera _view;
        [SerializeField] private Transform[] _torches;
        [SerializeField] private AudioClip[] _swingLight;
        [SerializeField] private AudioClip[] _swingHeavy;
        [SerializeField] private AudioClip[] _swipe;
        [SerializeField] private AudioClip[] _rasp;
        [SerializeField] private AudioClip[] _groan;
        [SerializeField] private AudioClip[] _fleshLight;
        [SerializeField] private AudioClip[] _fleshHeavy;
        [SerializeField] private AudioClip[] _armor;
        [SerializeField] private AudioClip[] _deathUndead;
        [SerializeField] private AudioClip[] _deathSoldier;
        [SerializeField] private AudioClip[] _deathHero;
        [SerializeField] private AudioClip[] _step;
        [SerializeField] private AudioClip[] _dash;
        [SerializeField] private AudioClip[] _rise;
        [SerializeField] private AudioClip[] _mouthHit;
        [SerializeField] private AudioClip[] _mouthClosed;
        [SerializeField] private AudioClip[] _bell;
        [SerializeField] private AudioClip[] _birds;
        [SerializeField] private AudioClip _windLoop;
        [SerializeField] private AudioClip _pulseLoop;
        [SerializeField] private AudioClip _fireLoop;

        private readonly float[] _windowStart = new float[KindCount];
        private readonly int[] _windowCount = new int[KindCount];
        private readonly int[] _lastPick = new int[KindCount];
        private AudioClip[][] _banks;
        private SfxPlayer _player;
        private ScreenPan _screen;
        private AudioSource _wind;
        private AudioSource _pulse;
        private AudioSource _fire;
        private Vector3 _lastHeroPosition;
        private float _stride;
        private float _nextGroan;
        private float _lastRasp = float.NegativeInfinity;
        private float _lastRaspNear;
        private float _bellAt = -1f;
        private int _bellsLeft;
        private float _birdsAt = -1f;
        private int _played;

        public int Played => _played;

        public int LoopsPlaying => Playing(_wind) + Playing(_pulse) + Playing(_fire);

        public int EmptyBanks
        {
            get
            {
                var empty = (_windLoop == null ? 1 : 0) + (_pulseLoop == null ? 1 : 0) + (_fireLoop == null ? 1 : 0);
                var banks = Banks();
                for (var i = 0; i < banks.Length; i++)
                {
                    if (!Filled(banks[i]))
                    {
                        empty++;
                    }
                }
                return empty;
            }
        }

        private void Awake()
        {
            _banks = Banks();
            for (var i = 0; i < KindCount; i++)
            {
                _lastPick[i] = -1;
                _windowStart[i] = float.NegativeInfinity;
            }
            _player = SfxPlayer.Create(transform, _tuning.Voices);
            _screen = new ScreenPan(_tuning.PanWidth, _tuning.EdgeFade, _tuning.EdgeFloor, _tuning.BehindGain, _tuning.TopFade);
            _wind = Loop(_windLoop);
            _pulse = Loop(_pulseLoop);
            _fire = Loop(_fireLoop);
            _nextGroan = Time.time + Random.Range(_tuning.GroanGap.x, _tuning.GroanGap.y);
        }

        private void Start()
        {
            var game = SliceGame.Instance;
            if (game != null)
            {
                _lastHeroPosition = game.Hero.Position;
            }
        }

        private AudioClip[][] Banks()
        {
            return new[] { _swingLight, _swingHeavy, _swipe, _rasp, _groan, _fleshLight, _fleshHeavy, _armor, _deathUndead, _deathSoldier, _deathHero, _step, _dash, _rise, _mouthHit, _mouthClosed, _bell, _birds, _swingLight, _fleshLight, _fleshHeavy, _armor };
        }

        private static bool Filled(AudioClip[] bank)
        {
            if (bank == null || bank.Length == 0)
            {
                return false;
            }
            for (var i = 0; i < bank.Length; i++)
            {
                if (bank[i] == null)
                {
                    return false;
                }
            }
            return true;
        }

        private AudioSource Loop(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.clip = clip;
            if (clip != null)
            {
                source.timeSamples = Random.Range(0, clip.samples);
                source.Play();
            }
            return source;
        }

        private static int Playing(AudioSource source)
        {
            return source != null && source.isPlaying ? 1 : 0;
        }

        public void Swing(Unit unit)
        {
            var t = _tuning;
            if (unit.Role == UnitRole.Hero)
            {
                if (unit.SwingHeavy)
                {
                    PlayAt(SwingHeavyKind, t.HeroHeavySwing, unit.Position);
                }
                else
                {
                    PlayAt(HeroSwingKind, t.HeroSwing, unit.Position);
                }
                return;
            }
            if (unit.Faction == Faction.Order)
            {
                PlayAt(SwingLightKind, t.SoldierSwing, unit.Position);
                return;
            }
            var game = SliceGame.Instance;
            if (game == null)
            {
                return;
            }
            var now = Time.time;
            var near = 1f - Mathf.InverseLerp(t.RaspRange.x, t.RaspRange.y, Planar(game.Hero.Position, unit.Position));
            if (near <= 0f || (now - _lastRasp < t.RaspGap && near <= _lastRaspNear))
            {
                return;
            }
            _lastRasp = now;
            _lastRaspNear = near;
            PlayAt(RaspKind, t.Rasp * near, unit.Position);
        }

        public void Strike(Unit unit)
        {
            PlayAt(SwipeKind, _tuning.UndeadSwipe, unit.Position);
        }

        public void Hit(Vector3 point, Unit attacker, Unit victim, bool heavy)
        {
            var t = _tuning;
            if (victim.Faction == Faction.Blight)
            {
                var hero = attacker.Role == UnitRole.Hero;
                var kind = heavy ? (hero ? HeroFleshHeavyKind : FleshHeavyKind) : (hero ? HeroFleshLightKind : FleshLightKind);
                PlayAt(kind, heavy ? t.FleshHeavy : t.FleshLight, point);
                return;
            }
            if (victim.Role == UnitRole.Hero)
            {
                PlayAt(HeroArmorKind, t.ArmorOnHero, point);
                return;
            }
            PlayAt(ArmorKind, t.ArmorOnSoldier, point);
        }

        public void MouthHit(Vector3 point)
        {
            PlayAt(MouthHitKind, _tuning.MouthHit, point);
        }

        public void Death(Unit unit)
        {
            var t = _tuning;
            if (unit.Role == UnitRole.Hero)
            {
                Play(DeathHeroKind, t.DeathHero, 1f, 0f);
                return;
            }
            if (unit.Faction == Faction.Order)
            {
                PlayAt(DeathSoldierKind, t.DeathSoldier, unit.Position);
                return;
            }
            PlayAt(DeathUndeadKind, t.DeathUndead, unit.Position);
        }

        public void Dash(Unit unit)
        {
            PlayAt(DashKind, _tuning.Dash, unit.Position);
        }

        public void Rise(Vector3 position)
        {
            PlayAt(RiseKind, _tuning.Rise, position);
        }

        public void MouthClosed(Vector3 position)
        {
            var t = _tuning;
            Place(position, out var pan, out _);
            Play(MouthClosedKind, t.MouthClosed, 1f, pan);
            _bellAt = Time.time + t.BellDelay;
            _bellsLeft = t.BellTolls;
            _birdsAt = Time.time + t.BirdsDelay;
        }

        private void Update()
        {
            var game = SliceGame.Instance;
            if (game == null)
            {
                return;
            }
            var t = _tuning;
            var now = Time.time;
            Steps(game, t);
            Groans(game, t, now);
            Dawn(t, now);
            UpdateLoops(game, t, Time.unscaledDeltaTime);
        }

        private void Steps(SliceGame game, SliceSoundTuning t)
        {
            var hero = game.Hero;
            var p = hero.Position;
            var moved = Planar(p, _lastHeroPosition);
            _lastHeroPosition = p;
            if (hero.IsDead || hero.IsDashing || moved > t.StepResetDistance)
            {
                _stride = 0f;
                return;
            }
            _stride += moved;
            if (_stride >= t.StepStride)
            {
                _stride -= t.StepStride;
                Play(StepKind, t.Step, Jitter(), 0f);
            }
        }

        private void Groans(SliceGame game, SliceSoundTuning t, float now)
        {
            if (now < _nextGroan)
            {
                return;
            }
            _nextGroan = now + Random.Range(t.GroanGap.x, t.GroanGap.y);
            var blight = game.Allies(Faction.Blight);
            if (game.State != SliceState.Playing || blight.Count == 0)
            {
                return;
            }
            var unit = blight[Random.Range(0, blight.Count)];
            if (!unit.IsDead)
            {
                PlayAt(GroanKind, t.Groan, unit.Position);
            }
        }

        private void Dawn(SliceSoundTuning t, float now)
        {
            if (_bellAt >= 0f && now >= _bellAt && _bellsLeft > 0)
            {
                Play(BellKind, t.Bell, 1f, 0f);
                _bellsLeft--;
                _bellAt = _bellsLeft > 0 ? now + t.BellGap : -1f;
            }
            if (_birdsAt >= 0f && now >= _birdsAt)
            {
                Play(BirdsKind, t.Birds, Jitter(), Random.Range(-t.PanWidth, t.PanWidth));
                _birdsAt = now + Random.Range(t.BirdsGap.x, t.BirdsGap.y);
            }
        }

        private void UpdateLoops(SliceGame game, SliceSoundTuning t, float dt)
        {
            var hero = game.Hero.Position;
            var state = game.State;
            var calm = state == SliceState.Lost ? t.LostFade : 1f;
            Fade(_wind, (state == SliceState.Won ? t.WindDawn : t.Wind) * t.Master * calm, 0f, dt);
            var mouth = game.Mouth;
            if (mouth.IsOpen)
            {
                var near = 1f - Mathf.InverseLerp(t.PulseRange.x, t.PulseRange.y, Planar(hero, mouth.Position));
                _pulse.pitch = Mathf.Lerp(t.PulsePitch.x, t.PulsePitch.y, 1f - mouth.HealthFraction);
                Place(mouth.Position, out var pan, out _);
                Fade(_pulse, Mathf.Lerp(t.PulseFloor, 1f, near) * t.Pulse * t.Master, pan, dt);
            }
            else
            {
                Fade(_pulse, 0f, _pulse.panStereo, dt);
            }
            if (_torches == null || _torches.Length == 0)
            {
                return;
            }
            var best = float.MaxValue;
            var nearest = hero;
            for (var i = 0; i < _torches.Length; i++)
            {
                var d = Planar(hero, _torches[i].position);
                if (d < best)
                {
                    best = d;
                    nearest = _torches[i].position;
                }
            }
            var fire = 1f - Mathf.InverseLerp(t.FireRange.x, t.FireRange.y, best);
            Place(nearest, out var firePan, out _);
            Fade(_fire, fire * t.Fire * t.Master * calm, firePan, dt);
        }

        private void Fade(AudioSource source, float target, float pan, float dt)
        {
            if (source == null)
            {
                return;
            }
            var rate = dt / Mathf.Max(0.01f, _tuning.LoopFade);
            source.volume = Mathf.MoveTowards(source.volume, target, rate);
            source.panStereo = Mathf.MoveTowards(source.panStereo, pan, rate * _tuning.PanFadeRatio);
        }

        private void PlayAt(int kind, float volume, Vector3 position)
        {
            Place(position, out var pan, out var gain);
            Play(kind, volume * gain, Jitter(), pan);
        }

        private void Play(int kind, float volume, float pitch, float pan)
        {
            var bank = _banks[kind];
            if (bank == null || bank.Length == 0 || volume <= 0f)
            {
                return;
            }
            var now = Time.unscaledTime;
            if (now - _windowStart[kind] > _tuning.RepeatWindow)
            {
                _windowStart[kind] = now;
                _windowCount[kind] = 0;
            }
            var stacked = _windowCount[kind];
            if (stacked >= _tuning.RepeatLimit)
            {
                return;
            }
            _windowCount[kind] = stacked + 1;
            var pick = Random.Range(0, bank.Length);
            if (bank.Length > 1 && pick == _lastPick[kind])
            {
                pick = (pick + 1) % bank.Length;
            }
            _lastPick[kind] = pick;
            _player.Play(bank[pick], volume * _tuning.Master * Mathf.Pow(_tuning.StackGain, stacked), pitch, pan);
            _played++;
        }

        private void Place(Vector3 position, out float pan, out float gain)
        {
            _screen.Evaluate(_view, position, out pan, out gain);
        }

        private float Jitter()
        {
            return Random.Range(_tuning.PitchJitter.x, _tuning.PitchJitter.y);
        }

        private static float Planar(Vector3 a, Vector3 b)
        {
            var d = a - b;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
