using UnityEngine;

namespace TechDemo
{
    public sealed class CystWallState
    {
        private float _defenderTimer;
        private int _owed;

        public CystWallState(CystPulse pulse, int hitsToBreak, int defenderCap, float firstDefender, float defenderEvery, int pulseDefenders = 0)
        {
            Pulse = pulse;
            HitsToBreak = Mathf.Max(1, hitsToBreak);
            DefenderCap = Mathf.Max(0, defenderCap);
            FirstDefender = Mathf.Max(0f, firstDefender);
            DefenderEvery = Mathf.Max(0.1f, defenderEvery);
            PulseDefenders = Mathf.Max(0, pulseDefenders);
        }

        public int PulseDefenders { get; }

        public CystPulse Pulse { get; }

        public int HitsToBreak { get; }

        public int DefenderCap { get; }

        public float FirstDefender { get; }

        public float DefenderEvery { get; }

        public bool Awake { get; private set; }

        public bool Broken { get; private set; }

        public int Hits { get; private set; }

        public int Glances { get; private set; }

        public float AwakeSeconds { get; private set; }

        public float FirstHitAt { get; private set; } = -1f;

        public bool Fighting => Awake && !Broken;

        public bool Pulsing => Fighting && Pulse.Pulsing;

        public float Swell01 => Fighting ? Pulse.Swell01 : 0f;

        public float Strength01 => Broken ? 0f : 1f - Mathf.Clamp01((float)Hits / HitsToBreak);

        public void Wake()
        {
            if (Awake || Broken)
            {
                return;
            }
            Awake = true;
            AwakeSeconds = 0f;
            Pulse.Restart();
            _defenderTimer = FirstDefender;
        }

        public bool Tick(float deltaTime)
        {
            if (!Fighting || deltaTime <= 0f)
            {
                return false;
            }
            AwakeSeconds += deltaTime;
            _defenderTimer -= deltaTime;
            if (!Pulse.Tick(deltaTime))
            {
                return false;
            }
            _owed = PulseDefenders;
            return true;
        }

        public WallHit Strike()
        {
            if (!Fighting)
            {
                return WallHit.None;
            }
            if (!Pulse.Pulsing)
            {
                Glances++;
                return WallHit.Glanced;
            }
            if (FirstHitAt < 0f)
            {
                FirstHitAt = AwakeSeconds;
            }
            Hits++;
            if (Hits < HitsToBreak)
            {
                return WallHit.Landed;
            }
            Broken = true;
            return WallHit.Broke;
        }

        public void Open()
        {
            Broken = true;
        }

        public bool DefenderDue(int alive)
        {
            if (!Fighting || alive >= DefenderCap)
            {
                return false;
            }
            if (_owed > 0)
            {
                _owed--;
                return true;
            }
            if (_defenderTimer > 0f)
            {
                return false;
            }
            _defenderTimer = DefenderEvery;
            return true;
        }
    }
}
