using UnityEngine;

namespace Slice
{
    public sealed class SliceFx : MonoBehaviour
    {
        private const float MinDirection = 0.0001f;
        private const float FullTurn = Mathf.PI * 2f;

        [SerializeField] private SliceFxTuning _tuning;
        [SerializeField] private ParticleSystem _spray;
        [SerializeField] private ParticleSystem _drops;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private ParticleSystem _smoke;
        [SerializeField] private ParticleSystem _sparks;

        public void Hit(Vector3 point, Vector3 direction, HitKind kind, bool heavy)
        {
            var t = _tuning;
            if (t == null)
            {
                return;
            }
            var forward = Heading(direction);
            var countScale = heavy ? t.HeavyCount : 1f;
            var speedScale = heavy ? t.HeavySpeed : 1f;
            var dropSpeed = t.DropSpeed * speedScale;
            if (heavy)
            {
                Ring(_dust, Ground(point), t.HeavyDust, t.DeathRadius, t.RingHeight, t.DeathOut, t.DeathUp, t.DeathSize, t.DeathLife, t.Dust, t.Dust);
            }
            if (kind == HitKind.Armor)
            {
                // Sparks glance back off the plate instead of vanishing inside the knight.
                Spray(_sparks, point, -forward, Scaled(t.ArmorSparks, countScale), t.SparkSpeed * speedScale, t.SparkSpread, t.SparkLift, t.SparkSize, t.SparkLife, t.SparkHot, t.SparkWarm);
                Spray(_drops, point, forward, Scaled(t.ArmorDrops, countScale), dropSpeed, t.DropSpread, t.DropLift, t.DropSize, t.DropLife, t.PoolDark, t.PoolLight);
                return;
            }
            var spray = Scaled(t.FleshSpray, countScale);
            var back = Mathf.RoundToInt(spray * t.BackSplash);
            var spraySpeed = t.SpraySpeed * speedScale;
            Spray(_spray, point, forward, spray - back, spraySpeed, t.SpraySpread, t.SprayLift, t.SpraySize, t.SprayLife, t.BloodDark, t.BloodLight);
            Spray(_spray, point, -forward, back, spraySpeed, t.SpraySpread, t.SprayLift, t.SpraySize, t.SprayLife, t.BloodDark, t.BloodLight);
            Spray(_drops, point, forward, Scaled(t.FleshDrops, countScale), dropSpeed, t.DropSpread, t.DropLift, t.DropSize, t.DropLife, t.PoolDark, t.PoolLight);
            Spray(_dust, point, forward, Scaled(t.FleshDust, countScale), t.HitDustSpeed * speedScale, t.HitDustSpread, 0f, t.HitDustSize, t.HitDustLife, t.Dust, t.Dust);
        }

        public void Death(Vector3 position)
        {
            var t = _tuning;
            if (t == null)
            {
                return;
            }
            Ring(_dust, Ground(position), t.DeathDust, t.DeathRadius, t.RingHeight, t.DeathOut, t.DeathUp, t.DeathSize, t.DeathLife, t.Dust, t.Dust);
        }

        public void Dash(Vector3 position, Vector3 direction)
        {
            var t = _tuning;
            if (t == null)
            {
                return;
            }
            var back = Heading(new Vector3(-direction.x, 0f, -direction.z));
            var feet = Ground(position) + back * t.DashBehind + Vector3.up * t.DashHeight;
            Spray(_dust, feet, back, t.DashDust, t.DashDustSpeed, t.DashSpread, t.DashDustLift, t.DashDustSize, t.DashDustLife, t.Dust, t.Dust);
            Spray(_drops, feet, back, t.DashDirt, t.DashDirtSpeed, t.DashSpread, t.DashDirtLift, t.DashDirtSize, t.DashDirtLife, t.EarthDark, t.EarthLight);
        }

        public void Rise(Vector3 position)
        {
            var t = _tuning;
            if (t == null)
            {
                return;
            }
            var center = Ground(position);
            Ring(_drops, center, t.RiseClods, t.RiseRadius, t.RingHeight, t.RiseClodOut, t.RiseClodUp, t.RiseClodSize, t.RiseClodLife, t.EarthDark, t.EarthLight);
            Ring(_dust, center, t.RiseDust, t.RiseRadius, t.RingHeight, t.RiseDustOut, t.RiseDustUp, t.RiseDustSize, t.RiseDustLife, t.Dust, t.Dust);
        }

        public void MouthHit(Vector3 point, Vector3 direction)
        {
            var t = _tuning;
            if (t == null)
            {
                return;
            }
            var forward = Heading(direction);
            Spray(_spray, point, forward, t.MouthSpray, t.SpraySpeed, t.MouthSpread, t.MouthLift, t.SpraySize, t.SprayLife, t.GunkDark, t.GunkLight);
            Spray(_drops, point, forward, t.MouthDrops, t.DropSpeed, t.MouthSpread, t.MouthLift, t.DropSize, t.MouthDropLife, t.GunkDark, t.GunkLight);
        }

        public void MouthClosed(Vector3 position, float radius)
        {
            var t = _tuning;
            if (t == null)
            {
                return;
            }
            var center = Ground(position);
            var inner = t.ClosedInner * radius;
            Ring(_spray, center, t.ClosedSpray, inner, t.RingHeight, t.ClosedSprayOut, t.ClosedSprayUp, t.ClosedSpraySize, t.ClosedSprayLife, t.GunkDark, t.GunkLight);
            Ring(_drops, center, t.ClosedDrops, inner, t.RingHeight, t.ClosedDropOut, t.ClosedDropUp, t.ClosedDropSize, t.DropLife, t.GunkDark, t.GunkLight);
            Ring(_dust, center, t.ClosedDust, t.ClosedRim * radius, t.RingHeight, t.ClosedDustOut, t.ClosedDustUp, t.ClosedDustSize, t.ClosedDustLife, t.PitDust, t.Dust);
            Ring(_smoke, center, t.ClosedSmoke, t.ClosedSmokeArea * radius, t.SmokeHeight, t.ClosedSmokeOut, t.ClosedSmokeUp, t.ClosedSmokeSize, t.ClosedSmokeLife, t.Smoke, t.Smoke);
        }

        private void Spray(ParticleSystem system, Vector3 origin, Vector3 forward, int count, Vector2 speed, float spread, float lift, Vector2 size, Vector2 life, Color a, Color b)
        {
            if (system == null || count <= 0)
            {
                return;
            }
            Wake(system);
            var jitter = _tuning.Jitter;
            var emit = new ParticleSystem.EmitParams();
            for (var i = 0; i < count; i++)
            {
                var heading = (forward + Random.insideUnitSphere * spread).normalized;
                emit.position = origin + Random.insideUnitSphere * jitter;
                emit.velocity = heading * Random.Range(speed.x, speed.y) + Vector3.up * Random.Range(0f, lift);
                emit.startSize = Random.Range(size.x, size.y);
                emit.startLifetime = Random.Range(life.x, life.y);
                emit.startColor = Color.Lerp(a, b, Random.value);
                system.Emit(emit, 1);
            }
        }

        private static void Ring(ParticleSystem system, Vector3 center, int count, Vector2 radius, Vector2 height, Vector2 outward, Vector2 up, Vector2 size, Vector2 life, Color a, Color b)
        {
            if (system == null || count <= 0)
            {
                return;
            }
            Wake(system);
            var emit = new ParticleSystem.EmitParams();
            var step = FullTurn / count;
            var turn = Random.value * FullTurn;
            for (var i = 0; i < count; i++)
            {
                var angle = turn + (i + Random.value) * step;
                var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                emit.position = center + side * Random.Range(radius.x, radius.y) + Vector3.up * Random.Range(height.x, height.y);
                emit.velocity = side * Random.Range(outward.x, outward.y) + Vector3.up * Random.Range(up.x, up.y);
                emit.startSize = Random.Range(size.x, size.y);
                emit.startLifetime = Random.Range(life.x, life.y);
                emit.startColor = Color.Lerp(a, b, Random.value);
                system.Emit(emit, 1);
            }
        }

        private static void Wake(ParticleSystem system)
        {
            if (!system.isPlaying)
            {
                system.Play(false);
            }
        }

        private Vector3 Ground(Vector3 position)
        {
            return new Vector3(position.x, _tuning.GroundHeight, position.z);
        }

        private static Vector3 Heading(Vector3 direction)
        {
            return direction.sqrMagnitude > MinDirection ? direction.normalized : Vector3.forward;
        }

        private static int Scaled(int count, float scale)
        {
            return Mathf.RoundToInt(count * scale);
        }
    }
}
