using UnityEngine;

namespace Slice
{
    [CreateAssetMenu(menuName = "Slice/Sound Tuning")]
    public sealed class SliceSoundTuning : ScriptableObject
    {
        [Header("Mix")]
        [SerializeField] private float _master = 1f;
        [SerializeField] private int _voices = 28;
        [SerializeField] private float _panWidth = 0.55f;
        [SerializeField] private float _edgeFade = 0.6f;
        [SerializeField] private float _edgeFloor = 0.35f;
        [SerializeField] private float _behindGain = 0.35f;
        [SerializeField] private float _topFade = 0.25f;
        [SerializeField] private Vector2 _pitchJitter = new Vector2(0.94f, 1.06f);
        [SerializeField] private float _repeatWindow = 0.06f;
        [SerializeField] private int _repeatLimit = 3;
        [SerializeField] private float _stackGain = 0.6f;

        [Header("Swings")]
        [SerializeField] private float _heroSwing = 0.75f;
        [SerializeField] private float _heroHeavySwing = 0.8f;
        [SerializeField] private float _soldierSwing = 0.35f;
        [SerializeField] private float _undeadSwipe = 0.55f;
        [SerializeField] private float _rasp = 0.32f;
        [SerializeField] private Vector2 _raspRange = new Vector2(3f, 13f);
        [SerializeField] private float _raspGap = 0.18f;

        [Header("Hits")]
        [SerializeField] private float _fleshLight = 0.75f;
        [SerializeField] private float _fleshHeavy = 0.85f;
        [SerializeField] private float _armorOnHero = 0.95f;
        [SerializeField] private float _armorOnSoldier = 0.6f;
        [SerializeField] private float _mouthHit = 0.6f;

        [Header("Bodies")]
        [SerializeField] private float _deathUndead = 0.55f;
        [SerializeField] private float _deathSoldier = 0.85f;
        [SerializeField] private float _deathHero = 0.95f;
        [SerializeField] private float _rise = 0.4f;
        [SerializeField] private float _groan = 0.3f;
        [SerializeField] private Vector2 _groanGap = new Vector2(2.2f, 5.5f);

        [Header("Hero")]
        [SerializeField] private float _step = 0.22f;
        [SerializeField] private float _stepStride = 1.35f;
        [SerializeField] private float _stepResetDistance = 2.5f;
        [SerializeField] private float _dash = 0.8f;

        [Header("Mouth and dawn")]
        [SerializeField] private float _mouthClosed = 0.85f;
        [SerializeField] private float _bell = 0.5f;
        [SerializeField] private float _bellDelay = 2.6f;
        [SerializeField] private float _bellGap = 3.4f;
        [SerializeField] private int _bellTolls = 3;
        [SerializeField] private float _birds = 0.16f;
        [SerializeField] private float _birdsDelay = 6f;
        [SerializeField] private Vector2 _birdsGap = new Vector2(1.6f, 4.5f);

        [Header("Loops")]
        [SerializeField] private float _wind = 0.2f;
        [SerializeField] private float _windDawn = 0.1f;
        [SerializeField] private float _pulse = 0.5f;
        [SerializeField] private Vector2 _pulseRange = new Vector2(5f, 26f);
        [SerializeField] private float _pulseFloor = 0.18f;
        [SerializeField] private Vector2 _pulsePitch = new Vector2(1f, 1.3f);
        [SerializeField] private float _fire = 0.36f;
        [SerializeField] private Vector2 _fireRange = new Vector2(2f, 9f);
        [SerializeField] private float _loopFade = 1.6f;
        [SerializeField] private float _panFadeRatio = 2f;
        [SerializeField] private float _lostFade = 0.35f;

        public float Master => _master;
        public int Voices => _voices;
        public float PanWidth => _panWidth;
        public float EdgeFade => _edgeFade;
        public float EdgeFloor => _edgeFloor;
        public float BehindGain => _behindGain;
        public float TopFade => _topFade;
        public Vector2 PitchJitter => _pitchJitter;
        public float RepeatWindow => _repeatWindow;
        public int RepeatLimit => _repeatLimit;
        public float StackGain => _stackGain;
        public float HeroSwing => _heroSwing;
        public float HeroHeavySwing => _heroHeavySwing;
        public float SoldierSwing => _soldierSwing;
        public float UndeadSwipe => _undeadSwipe;
        public float Rasp => _rasp;
        public Vector2 RaspRange => _raspRange;
        public float RaspGap => _raspGap;
        public float FleshLight => _fleshLight;
        public float FleshHeavy => _fleshHeavy;
        public float ArmorOnHero => _armorOnHero;
        public float ArmorOnSoldier => _armorOnSoldier;
        public float MouthHit => _mouthHit;
        public float DeathUndead => _deathUndead;
        public float DeathSoldier => _deathSoldier;
        public float DeathHero => _deathHero;
        public float Rise => _rise;
        public float Groan => _groan;
        public Vector2 GroanGap => _groanGap;
        public float Step => _step;
        public float StepStride => _stepStride;
        public float StepResetDistance => _stepResetDistance;
        public float Dash => _dash;
        public float MouthClosed => _mouthClosed;
        public float Bell => _bell;
        public float BellDelay => _bellDelay;
        public float BellGap => _bellGap;
        public int BellTolls => _bellTolls;
        public float Birds => _birds;
        public float BirdsDelay => _birdsDelay;
        public Vector2 BirdsGap => _birdsGap;
        public float Wind => _wind;
        public float WindDawn => _windDawn;
        public float Pulse => _pulse;
        public Vector2 PulseRange => _pulseRange;
        public float PulseFloor => _pulseFloor;
        public Vector2 PulsePitch => _pulsePitch;
        public float Fire => _fire;
        public Vector2 FireRange => _fireRange;
        public float LoopFade => _loopFade;
        public float PanFadeRatio => _panFadeRatio;
        public float LostFade => _lostFade;
    }
}
