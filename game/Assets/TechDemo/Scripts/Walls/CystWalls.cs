using System.Globalization;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class CystWalls
    {
        private readonly CystWallTuning _tuning;
        private readonly CystWallState[] _states = new CystWallState[WorldLayout.WallCount];
        private readonly float[] _brokeAt = new float[WorldLayout.WallCount];
        private readonly int[] _defendersOut = new int[WorldLayout.WallCount];
        private readonly Unit[] _defenders;
        private readonly int[] _defenderIds;
        private readonly DemoContext _context;
        private readonly Combat _combat;
        private readonly HordeBrain _horde;
        private readonly GameHud _hud;
        private readonly bool _speaks;
        private bool _lessonShown;
        private float _clock;

        public CystWalls(CystWallTuning tuning, DemoContext context, Combat combat, HordeBrain horde, GameHud hud)
        {
            _tuning = tuning ?? new CystWallTuning();
            _context = context;
            _combat = combat;
            _horde = horde;
            _hud = hud;
            _speaks = CommandLine.Has("-autopilot");
            var cap = Mathf.Max(1, _tuning.DefenderCap);
            _defenders = new Unit[WorldLayout.WallCount * cap];
            _defenderIds = new int[_defenders.Length];
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                _states[w] = _tuning.NewState(w);
                _brokeAt[w] = -1f;
            }
        }

        public int Engaged { get; private set; } = -1;

        public bool Pulsing => Engaged >= 0 && _states[Engaged].Pulsing;

        public float HitRadius => _tuning.HitRadius;

        public CystWallState State(int wall)
        {
            return _states[Mathf.Clamp(wall, 0, WorldLayout.WallCount - 1)];
        }

        public bool IsBroken(int wall)
        {
            return Valid(wall) && _states[wall].Broken;
        }

        public float SinceBroken(int wall)
        {
            return Valid(wall) && _brokeAt[wall] >= 0f ? _clock - _brokeAt[wall] : -1f;
        }

        public void Wake(int wall)
        {
            if (!Valid(wall) || _states[wall].Awake || _states[wall].Broken)
            {
                return;
            }
            _states[wall].Wake();
            if (_context.Arena != null)
            {
                _context.Arena.WakeWall(wall);
            }
            Say("wall " + wall + " woke at " + Seconds(Now) + " s");
        }

        public void Open(int wall)
        {
            if (!Valid(wall) || _states[wall].Broken)
            {
                return;
            }
            _states[wall].Open();
            _brokeAt[wall] = _clock;
        }

        public void Tick(float deltaTime, Unit commander)
        {
            _clock += deltaTime;
            Engaged = -1;
            var arena = _context.Arena;
            var near = float.MaxValue;
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                var state = _states[w];
                if (!state.Fighting)
                {
                    continue;
                }
                if (state.Tick(deltaTime) && arena != null)
                {
                    arena.PulseWall(w);
                }
                if (arena != null)
                {
                    arena.SetWallSwell(w, state.Swell01);
                }
                if (commander == null)
                {
                    continue;
                }
                var distance = NearestCyst(w, commander.Position, out _);
                if (distance <= _tuning.EngageRange && distance < near)
                {
                    near = distance;
                    Engaged = w;
                }
                if (!_lessonShown && distance <= _tuning.LessonRange)
                {
                    _lessonShown = true;
                    _hud.Banner(GameText.WallLesson, false);
                }
                SpawnDefenders(w, distance);
            }
        }

        public bool Deflected { get; private set; }

        public int Strike(Vector2 origin, Vector2 facing, float reach, float arc, Unit striker = null, bool cutFoes = false)
        {
            Deflected = false;
            var cosHalf = Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad);
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                var state = _states[w];
                if (Skips(state, cutFoes))
                {
                    continue;
                }
                var count = CystWallLayout.CystCount(w);
                for (var c = 0; c < count; c++)
                {
                    var center = CystWallLayout.Cyst(w, c);
                    var offset = center - origin;
                    var distance = offset.magnitude;
                    if (distance > reach + _tuning.HitRadius)
                    {
                        continue;
                    }
                    var toward = distance > 0.001f ? offset / distance : facing;
                    if (distance > _tuning.HitRadius && Vector2.Dot(toward, facing) < cosHalf)
                    {
                        continue;
                    }
                    var hit = state.Strike();
                    Feedback(w, c, hit, center - toward * _tuning.HitRadius * 0.85f, facing);
                    if (striker == null)
                    {
                        return hit == WallHit.Landed || hit == WallHit.Broke ? 1 : 0;
                    }
                    if (hit == WallHit.Glanced)
                    {
                        Deflect(striker, center);
                        return 0;
                    }
                    if (hit == WallHit.Landed && _context.HitStop != null)
                    {
                        _context.HitStop.Freeze(_tuning.LandHitstop);
                    }
                    return hit == WallHit.Landed || hit == WallHit.Broke ? 1 : 0;
                }
            }
            return 0;
        }

        public bool HoldSpot(int slot, out Vector2 spot, out Vector2 aim)
        {
            spot = Vector2.zero;
            aim = Vector2.zero;
            var wall = Engaged;
            if (wall < 0 || slot < 0)
            {
                return false;
            }
            var count = CystWallLayout.CystCount(wall);
            var cyst = slot % count;
            var rank = slot / count;
            if (rank >= CystWallTuning.HoldSlots)
            {
                return false;
            }
            aim = CystWallLayout.Cyst(wall, cyst);
            spot = CystWallLayout.Hold(wall, cyst, rank, _tuning.HoldDepth, _tuning.HoldSpacing, _tuning.RowGap);
            return true;
        }

        public bool Approach(Vector2 position, out Vector2 spot, out Vector2 cyst)
        {
            spot = Vector2.zero;
            cyst = Vector2.zero;
            var best = float.MaxValue;
            var found = false;
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                if (!_states[w].Fighting || position.y > WorldLayout.WallZ(w))
                {
                    continue;
                }
                var distance = NearestCyst(w, position, out var center);
                if (distance >= best)
                {
                    continue;
                }
                best = distance;
                found = true;
                cyst = center;
                spot = new Vector2(center.x, WorldLayout.WallZ(w) - _tuning.HoldDepth - 0.1f);
            }
            return found;
        }

        public bool NearestCyst(Vector2 position, float range, out Vector2 cyst)
        {
            cyst = Vector2.zero;
            var best = range;
            var found = false;
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                if (!_states[w].Fighting)
                {
                    continue;
                }
                var distance = NearestCyst(w, position, out var center);
                if (distance <= best)
                {
                    best = distance;
                    cyst = center;
                    found = true;
                }
            }
            return found;
        }

        public bool Blocking(int region, Vector2 position, out int wall, out Vector2 cyst)
        {
            wall = -1;
            cyst = Vector2.zero;
            var from = WorldLayout.RegionAt(new Vector3(position.x, 0f, position.y));
            for (var w = Mathf.Max(0, from); w < Mathf.Min(region, WorldLayout.WallCount); w++)
            {
                if (_states[w].Broken)
                {
                    continue;
                }
                if (!_states[w].Fighting)
                {
                    return false;
                }
                wall = w;
                NearestCyst(w, position, out cyst);
                return true;
            }
            return false;
        }

        private float NearestCyst(int wall, Vector2 position, out Vector2 cyst)
        {
            var count = CystWallLayout.CystCount(wall);
            var best = float.MaxValue;
            cyst = CystWallLayout.Cyst(wall, 0);
            for (var c = 0; c < count; c++)
            {
                var center = CystWallLayout.Cyst(wall, c);
                var distance = (center - position).magnitude;
                if (distance < best)
                {
                    best = distance;
                    cyst = center;
                }
            }
            return best;
        }

        private void Feedback(int wall, int cyst, WallHit hit, Vector2 rim, Vector2 facing)
        {
            var at = new Vector3(rim.x, 1.1f, rim.y);
            var push = new Vector3(facing.x, 0.4f, facing.y);
            var arena = _context.Arena;
            switch (hit)
            {
                case WallHit.Glanced:
                    if (_context.Vfx != null)
                    {
                        _context.Vfx.Deflect(at, -push, 0.7f);
                    }
                    _combat.Sound(SfxKind.HitMetal, at, 0.45f, 0.12f);
                    break;
                case WallHit.Landed:
                    _combat.Effect(VfxKind.Blood, at, push, 0.85f);
                    _combat.Sound(SfxKind.HitFlesh, at, 0.85f, 0.05f);
                    if (arena != null)
                    {
                        arena.FlinchWall(wall, cyst, 1f);
                    }
                    if (_states[wall].Hits == 1)
                    {
                        Say("wall " + wall + " first pulse hit at " + Seconds(Now) + " s, " + Seconds(_states[wall].AwakeSeconds) + " s after it woke");
                    }
                    break;
                case WallHit.Broke:
                    Burst(wall);
                    break;
            }
        }

        private void Deflect(Unit striker, Vector2 cyst)
        {
            Deflected = true;
            ApplyGlance(striker, cyst, _tuning);
        }

        internal static bool Skips(CystWallState state, bool cutFoes)
        {
            return !state.Fighting || (cutFoes && !state.Pulsing);
        }

        internal static void ApplyGlance(Unit striker, Vector2 cyst, CystWallTuning tuning)
        {
            var away = striker.Position - cyst;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : -striker.Facing;
            striker.Knock += away * tuning.GlanceKnockSpeed;
            striker.StunTimer = Mathf.Max(striker.StunTimer, tuning.GlanceStagger);
        }

        private void Burst(int wall)
        {
            var state = _states[wall];
            _brokeAt[wall] = _clock;
            var count = CystWallLayout.CystCount(wall);
            for (var c = 0; c < count; c++)
            {
                var center = CystWallLayout.Cyst(wall, c);
                var at = new Vector3(center.x, 1.2f, center.y);
                _combat.Effect(VfxKind.Blood, at, Vector3.up, 2.6f);
                _combat.Effect(VfxKind.Blood, at + new Vector3(-1.6f, -0.5f, -0.6f), new Vector3(-0.6f, 0.6f, -0.5f), 1.6f);
                _combat.Effect(VfxKind.Blood, at + new Vector3(1.6f, -0.5f, -0.6f), new Vector3(0.6f, 0.6f, -0.5f), 1.6f);
                _combat.Sound(SfxKind.Kill, at, 1f, 0.05f);
            }
            _combat.Sound(SfxKind.Groan, new Vector3(CystWallLayout.LaneX(wall), 1f, WorldLayout.WallZ(wall)), 0.8f, 0.2f);
            var striking = state.FirstHitAt >= 0f ? state.AwakeSeconds - state.FirstHitAt : 0f;
            Say("wall " + wall + " broke at " + Seconds(Now) + " s, " + Seconds(striking) + " s of striking, " + Seconds(state.AwakeSeconds) + " s awake, " + state.Hits + " pulse hits, " + state.Glances + " glances, " + state.Pulse.Count + " pulses, " + _defendersOut[wall] + " defenders");
        }

        private void SpawnDefenders(int wall, float commanderDistance)
        {
            if (_horde == null || commanderDistance > _tuning.DefenderRange)
            {
                return;
            }
            var cap = _defenders.Length / WorldLayout.WallCount;
            var first = wall * cap;
            var alive = 0;
            var free = -1;
            for (var i = first; i < first + cap; i++)
            {
                var unit = _defenders[i];
                if (unit != null && unit.Alive && unit.Id == _defenderIds[i])
                {
                    alive++;
                }
                else if (free < 0)
                {
                    free = i;
                }
            }
            if (free < 0 || !_states[wall].DefenderDue(alive))
            {
                return;
            }
            var sac = CystWallLayout.Sac(wall, _defendersOut[wall] % 6);
            var spawned = _horde.Spawn(UnitKind.Enferrujado, sac, Vector2.down);
            _defenders[free] = spawned;
            _defenderIds[free] = spawned.Id;
            _defendersOut[wall]++;
            var at = new Vector3(sac.x, 0.6f, sac.y);
            _combat.Effect(VfxKind.Blood, at, Vector3.up, 1.1f);
            _combat.Sound(SfxKind.Rise, at, 0.6f, 0.2f);
            if (_context.Arena != null)
            {
                _context.Arena.FlinchWall(wall, 0, 0.4f);
            }
        }

        private void Say(string line)
        {
            if (_speaks)
            {
                Debug.Log("Pace: " + line);
            }
        }

        private float Now => _context.Game != null ? _context.Game.Run.Seconds : Time.timeSinceLevelLoad;

        private static string Seconds(float value)
        {
            return value.ToString("F1", CultureInfo.InvariantCulture);
        }

        private static bool Valid(int wall)
        {
            return wall >= 0 && wall < WorldLayout.WallCount;
        }
    }
}
