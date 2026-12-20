using UnityEngine;

namespace Slice
{
    [CreateAssetMenu(menuName = "Slice/Fx Tuning")]
    public sealed class SliceFxTuning : ScriptableObject
    {
        [Header("Palette")]
        [SerializeField] private Color _bloodDark = new Color(0.24f, 0.015f, 0.01f, 1f);
        [SerializeField] private Color _bloodLight = new Color(0.5f, 0.04f, 0.025f, 1f);
        [SerializeField] private Color _poolDark = new Color(0.09f, 0.006f, 0.004f, 1f);
        [SerializeField] private Color _poolLight = new Color(0.2f, 0.012f, 0.008f, 1f);
        [SerializeField] private Color _gunkDark = new Color(0.055f, 0.042f, 0.032f, 1f);
        [SerializeField] private Color _gunkLight = new Color(0.12f, 0.088f, 0.06f, 1f);
        [SerializeField] private Color _dust = new Color(0.3f, 0.27f, 0.23f, 0.5f);
        [SerializeField] private Color _pitDust = new Color(0.11f, 0.09f, 0.075f, 0.5f);
        [SerializeField] private Color _earthDark = new Color(0.13f, 0.1f, 0.075f, 1f);
        [SerializeField] private Color _earthLight = new Color(0.23f, 0.18f, 0.13f, 1f);
        [SerializeField] private Color _sparkHot = new Color(1f, 0.9f, 0.74f, 1f);
        [SerializeField] private Color _sparkWarm = new Color(1f, 0.64f, 0.3f, 1f);
        [SerializeField] private Color _sparkCool = new Color(0.95f, 0.45f, 0.18f, 1f);
        [SerializeField] private Color _smoke = new Color(0.31f, 0.3f, 0.29f, 0.24f);

        [Header("Hit")]
        [SerializeField] private float _heavyCount = 2f;
        [SerializeField] private float _heavySpeed = 1.9f;
        [SerializeField] private int _heavyDust = 8;
        [SerializeField] private float _backSplash = 0.25f;
        [SerializeField] private float _jitter = 0.06f;
        [SerializeField] private int _fleshSpray = 10;
        [SerializeField] private int _fleshDrops = 6;
        [SerializeField] private int _fleshDust = 2;
        [SerializeField] private int _armorSparks = 6;
        [SerializeField] private int _armorDrops = 2;
        [SerializeField] private Vector2 _spraySpeed = new Vector2(2.2f, 4.2f);
        [SerializeField] private Vector2 _spraySize = new Vector2(0.1f, 0.18f);
        [SerializeField] private Vector2 _sprayLife = new Vector2(0.22f, 0.36f);
        [SerializeField] private float _spraySpread = 0.45f;
        [SerializeField] private float _sprayLift = 1.2f;
        [SerializeField] private Vector2 _dropSpeed = new Vector2(1.2f, 2.8f);
        [SerializeField] private Vector2 _dropSize = new Vector2(0.18f, 0.34f);
        [SerializeField] private Vector2 _dropLife = new Vector2(4f, 5.5f);
        [SerializeField] private float _dropSpread = 0.6f;
        [SerializeField] private float _dropLift = 1.4f;
        [SerializeField] private Vector2 _hitDustSpeed = new Vector2(0.3f, 0.7f);
        [SerializeField] private Vector2 _hitDustSize = new Vector2(0.22f, 0.36f);
        [SerializeField] private Vector2 _hitDustLife = new Vector2(0.3f, 0.55f);
        [SerializeField] private float _hitDustSpread = 1f;
        [SerializeField] private Vector2 _sparkSpeed = new Vector2(3f, 5.5f);
        [SerializeField] private Vector2 _sparkSize = new Vector2(0.04f, 0.07f);
        [SerializeField] private Vector2 _sparkLife = new Vector2(0.15f, 0.3f);
        [SerializeField] private float _sparkSpread = 0.9f;
        [SerializeField] private float _sparkLift = 1f;

        [Header("Ground")]
        [SerializeField] private float _groundHeight = 0f;
        [SerializeField] private Vector2 _ringHeight = new Vector2(0.2f, 0.45f);

        [Header("Death")]
        [SerializeField] private int _deathDust = 10;
        [SerializeField] private Vector2 _deathRadius = new Vector2(0.15f, 0.5f);
        [SerializeField] private Vector2 _deathOut = new Vector2(0.8f, 1.8f);
        [SerializeField] private Vector2 _deathUp = new Vector2(0.05f, 0.25f);
        [SerializeField] private Vector2 _deathSize = new Vector2(0.5f, 0.8f);
        [SerializeField] private Vector2 _deathLife = new Vector2(0.9f, 1.4f);

        [Header("Dash")]
        [SerializeField] private int _dashDust = 5;
        [SerializeField] private int _dashDirt = 6;
        [SerializeField] private float _dashBehind = 0.25f;
        [SerializeField] private float _dashHeight = 0.1f;
        [SerializeField] private float _dashSpread = 0.5f;
        [SerializeField] private Vector2 _dashDustSpeed = new Vector2(1f, 2.2f);
        [SerializeField] private float _dashDustLift = 0.5f;
        [SerializeField] private Vector2 _dashDustSize = new Vector2(0.3f, 0.5f);
        [SerializeField] private Vector2 _dashDustLife = new Vector2(0.4f, 0.7f);
        [SerializeField] private Vector2 _dashDirtSpeed = new Vector2(1.6f, 3f);
        [SerializeField] private float _dashDirtLift = 1.8f;
        [SerializeField] private Vector2 _dashDirtSize = new Vector2(0.03f, 0.055f);
        [SerializeField] private Vector2 _dashDirtLife = new Vector2(0.9f, 1.5f);

        [Header("Rise")]
        [SerializeField] private int _riseClods = 8;
        [SerializeField] private int _riseDust = 6;
        [SerializeField] private Vector2 _riseRadius = new Vector2(0.25f, 0.5f);
        [SerializeField] private Vector2 _riseClodOut = new Vector2(0.6f, 1.6f);
        [SerializeField] private Vector2 _riseClodUp = new Vector2(2.8f, 4.2f);
        [SerializeField] private Vector2 _riseClodSize = new Vector2(0.05f, 0.1f);
        [SerializeField] private Vector2 _riseClodLife = new Vector2(1.6f, 2.4f);
        [SerializeField] private Vector2 _riseDustOut = new Vector2(0.4f, 1f);
        [SerializeField] private Vector2 _riseDustUp = new Vector2(0.3f, 0.8f);
        [SerializeField] private Vector2 _riseDustSize = new Vector2(0.45f, 0.7f);
        [SerializeField] private Vector2 _riseDustLife = new Vector2(0.8f, 1.3f);

        [Header("Mouth hit")]
        [SerializeField] private int _mouthSpray = 8;
        [SerializeField] private int _mouthDrops = 5;
        [SerializeField] private float _mouthSpread = 0.6f;
        [SerializeField] private float _mouthLift = 2f;
        [SerializeField] private Vector2 _mouthDropLife = new Vector2(2.5f, 3.5f);

        [Header("Mouth closed")]
        [SerializeField] private int _closedSpray = 36;
        [SerializeField] private int _closedDrops = 28;
        [SerializeField] private int _closedDust = 16;
        [SerializeField] private int _closedSmoke = 5;
        [SerializeField] private Vector2 _closedInner = new Vector2(0f, 0.8f);
        [SerializeField] private Vector2 _closedRim = new Vector2(0.5f, 1f);
        [SerializeField] private Vector2 _closedSmokeArea = new Vector2(0f, 0.6f);
        [SerializeField] private Vector2 _closedSprayOut = new Vector2(1f, 3f);
        [SerializeField] private Vector2 _closedSprayUp = new Vector2(3f, 6f);
        [SerializeField] private Vector2 _closedSpraySize = new Vector2(0.045f, 0.08f);
        [SerializeField] private Vector2 _closedSprayLife = new Vector2(0.35f, 0.6f);
        [SerializeField] private Vector2 _closedDropOut = new Vector2(1.5f, 3.5f);
        [SerializeField] private Vector2 _closedDropUp = new Vector2(2.5f, 4.5f);
        [SerializeField] private Vector2 _closedDropSize = new Vector2(0.06f, 0.11f);
        [SerializeField] private Vector2 _closedDustOut = new Vector2(1f, 2.4f);
        [SerializeField] private Vector2 _closedDustUp = new Vector2(0.2f, 0.6f);
        [SerializeField] private Vector2 _closedDustSize = new Vector2(0.9f, 1.4f);
        [SerializeField] private Vector2 _closedDustLife = new Vector2(1.2f, 1.8f);
        [SerializeField] private Vector2 _smokeHeight = new Vector2(0.2f, 0.5f);
        [SerializeField] private Vector2 _closedSmokeOut = new Vector2(0.05f, 0.25f);
        [SerializeField] private Vector2 _closedSmokeUp = new Vector2(0.25f, 0.55f);
        [SerializeField] private Vector2 _closedSmokeSize = new Vector2(0.8f, 1.3f);
        [SerializeField] private Vector2 _closedSmokeLife = new Vector2(2.6f, 3.6f);

        [Header("Layers, applied when FxSetup builds the scene")]
        [SerializeField] private int _sprayMax = 96;
        [SerializeField] private int _dropsMax = 256;
        [SerializeField] private int _dustMax = 256;
        [SerializeField] private int _smokeMax = 16;
        [SerializeField] private int _sparksMax = 48;
        [SerializeField] private float _sprayGravity = 1.6f;
        [SerializeField] private float _dropGravity = 1.6f;
        [SerializeField] private float _sparkGravity = 0.8f;
        [SerializeField] private float _smokeGravity = -0.03f;
        [SerializeField] private float _sprayDrag = 1.5f;
        [SerializeField] private float _dustDrag = 3f;
        [SerializeField] private float _sparkDrag = 3f;
        [SerializeField] private float _smokeDrag = 0.4f;
        [SerializeField] private Vector2 _sprayStretch = new Vector2(0.035f, 1.2f);
        [SerializeField] private Vector2 _sparkStretch = new Vector2(0.025f, 1f);
        [SerializeField] private float _sprayFadeFrom = 0.6f;
        [SerializeField] private float _dropFadeFrom = 0.8f;
        [SerializeField] private float _sparkFadeFrom = 0.35f;
        [SerializeField] private Vector2 _dustGrow = new Vector2(0.6f, 1.6f);
        [SerializeField] private Vector2 _smokeGrow = new Vector2(0.6f, 1.8f);
        [SerializeField] private Vector2 _smokeNoise = new Vector2(0.15f, 0.4f);
        [SerializeField] private float _dropBounce = 0f;
        [SerializeField] private float _dropDampen = 0.9f;
        [SerializeField] private float _dustSoftFade = 0.12f;

        public Color BloodDark => _bloodDark;
        public Color BloodLight => _bloodLight;
        public Color PoolDark => _poolDark;
        public Color PoolLight => _poolLight;
        public Color GunkDark => _gunkDark;
        public Color GunkLight => _gunkLight;
        public Color Dust => _dust;
        public Color PitDust => _pitDust;
        public Color EarthDark => _earthDark;
        public Color EarthLight => _earthLight;
        public Color SparkHot => _sparkHot;
        public Color SparkWarm => _sparkWarm;
        public Color SparkCool => _sparkCool;
        public Color Smoke => _smoke;

        public float HeavyCount => _heavyCount;
        public float HeavySpeed => _heavySpeed;
        public int HeavyDust => _heavyDust;
        public float BackSplash => _backSplash;
        public float Jitter => _jitter;
        public int FleshSpray => _fleshSpray;
        public int FleshDrops => _fleshDrops;
        public int FleshDust => _fleshDust;
        public int ArmorSparks => _armorSparks;
        public int ArmorDrops => _armorDrops;
        public Vector2 SpraySpeed => _spraySpeed;
        public Vector2 SpraySize => _spraySize;
        public Vector2 SprayLife => _sprayLife;
        public float SpraySpread => _spraySpread;
        public float SprayLift => _sprayLift;
        public Vector2 DropSpeed => _dropSpeed;
        public Vector2 DropSize => _dropSize;
        public Vector2 DropLife => _dropLife;
        public float DropSpread => _dropSpread;
        public float DropLift => _dropLift;
        public Vector2 HitDustSpeed => _hitDustSpeed;
        public Vector2 HitDustSize => _hitDustSize;
        public Vector2 HitDustLife => _hitDustLife;
        public float HitDustSpread => _hitDustSpread;
        public Vector2 SparkSpeed => _sparkSpeed;
        public Vector2 SparkSize => _sparkSize;
        public Vector2 SparkLife => _sparkLife;
        public float SparkSpread => _sparkSpread;
        public float SparkLift => _sparkLift;

        public float GroundHeight => _groundHeight;
        public Vector2 RingHeight => _ringHeight;

        public int DeathDust => _deathDust;
        public Vector2 DeathRadius => _deathRadius;
        public Vector2 DeathOut => _deathOut;
        public Vector2 DeathUp => _deathUp;
        public Vector2 DeathSize => _deathSize;
        public Vector2 DeathLife => _deathLife;

        public int DashDust => _dashDust;
        public int DashDirt => _dashDirt;
        public float DashBehind => _dashBehind;
        public float DashHeight => _dashHeight;
        public float DashSpread => _dashSpread;
        public Vector2 DashDustSpeed => _dashDustSpeed;
        public float DashDustLift => _dashDustLift;
        public Vector2 DashDustSize => _dashDustSize;
        public Vector2 DashDustLife => _dashDustLife;
        public Vector2 DashDirtSpeed => _dashDirtSpeed;
        public float DashDirtLift => _dashDirtLift;
        public Vector2 DashDirtSize => _dashDirtSize;
        public Vector2 DashDirtLife => _dashDirtLife;

        public int RiseClods => _riseClods;
        public int RiseDust => _riseDust;
        public Vector2 RiseRadius => _riseRadius;
        public Vector2 RiseClodOut => _riseClodOut;
        public Vector2 RiseClodUp => _riseClodUp;
        public Vector2 RiseClodSize => _riseClodSize;
        public Vector2 RiseClodLife => _riseClodLife;
        public Vector2 RiseDustOut => _riseDustOut;
        public Vector2 RiseDustUp => _riseDustUp;
        public Vector2 RiseDustSize => _riseDustSize;
        public Vector2 RiseDustLife => _riseDustLife;

        public int MouthSpray => _mouthSpray;
        public int MouthDrops => _mouthDrops;
        public float MouthSpread => _mouthSpread;
        public float MouthLift => _mouthLift;
        public Vector2 MouthDropLife => _mouthDropLife;

        public int ClosedSpray => _closedSpray;
        public int ClosedDrops => _closedDrops;
        public int ClosedDust => _closedDust;
        public int ClosedSmoke => _closedSmoke;
        public Vector2 ClosedInner => _closedInner;
        public Vector2 ClosedRim => _closedRim;
        public Vector2 ClosedSmokeArea => _closedSmokeArea;
        public Vector2 ClosedSprayOut => _closedSprayOut;
        public Vector2 ClosedSprayUp => _closedSprayUp;
        public Vector2 ClosedSpraySize => _closedSpraySize;
        public Vector2 ClosedSprayLife => _closedSprayLife;
        public Vector2 ClosedDropOut => _closedDropOut;
        public Vector2 ClosedDropUp => _closedDropUp;
        public Vector2 ClosedDropSize => _closedDropSize;
        public Vector2 ClosedDustOut => _closedDustOut;
        public Vector2 ClosedDustUp => _closedDustUp;
        public Vector2 ClosedDustSize => _closedDustSize;
        public Vector2 ClosedDustLife => _closedDustLife;
        public Vector2 SmokeHeight => _smokeHeight;
        public Vector2 ClosedSmokeOut => _closedSmokeOut;
        public Vector2 ClosedSmokeUp => _closedSmokeUp;
        public Vector2 ClosedSmokeSize => _closedSmokeSize;
        public Vector2 ClosedSmokeLife => _closedSmokeLife;

        public int SprayMax => _sprayMax;
        public int DropsMax => _dropsMax;
        public int DustMax => _dustMax;
        public int SmokeMax => _smokeMax;
        public int SparksMax => _sparksMax;
        public float SprayGravity => _sprayGravity;
        public float DropGravity => _dropGravity;
        public float SparkGravity => _sparkGravity;
        public float SmokeGravity => _smokeGravity;
        public float SprayDrag => _sprayDrag;
        public float DustDrag => _dustDrag;
        public float SparkDrag => _sparkDrag;
        public float SmokeDrag => _smokeDrag;
        public Vector2 SprayStretch => _sprayStretch;
        public Vector2 SparkStretch => _sparkStretch;
        public float SprayFadeFrom => _sprayFadeFrom;
        public float DropFadeFrom => _dropFadeFrom;
        public float SparkFadeFrom => _sparkFadeFrom;
        public Vector2 DustGrow => _dustGrow;
        public Vector2 SmokeGrow => _smokeGrow;
        public Vector2 SmokeNoise => _smokeNoise;
        public float DropBounce => _dropBounce;
        public float DropDampen => _dropDampen;
        public float DustSoftFade => _dustSoftFade;
    }
}
