using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class CystWall
    {
        private const float SegmentWidth = 6f;
        private const float BankReach = 4f;
        private const float BankInset = 0.6f;
        private const float ShrivelSeconds = 1.4f;
        private const float BurstSeconds = 0.4f;
        private const float SpreadSpeed = 26f;
        private const float SwellScale = 0.1f;
        private const float CrownLift = 0.16f;
        private const float WrapReach = 0.08f;
        private const float NearReach = 0.035f;
        private const float NearSpan = 4.5f;
        private const float FlinchSeconds = 0.18f;
        private const float VeinGlow = 10f;
        private const float RestWet = 0.85f;
        private const float PulseWet = 0.94f;
        private const float LightHeight = 0.35f;
        private const float LightAhead = 0f;
        private const float BodyBump = 0.9f;

        private static readonly int FleshColorId = Shader.PropertyToID("_FleshColor");
        private static readonly int DarkColorId = Shader.PropertyToID("_DarkColor");
        private static readonly int UmberColorId = Shader.PropertyToID("_UmberColor");
        private static readonly int VeinColorId = Shader.PropertyToID("_VeinColor");
        private static readonly int VeinGlowId = Shader.PropertyToID("_VeinGlow");
        private static readonly int FlashGlowId = Shader.PropertyToID("_FlashGlow");
        private static readonly int CreaseGlowId = Shader.PropertyToID("_CreaseGlow");
        private static readonly int KnotId = Shader.PropertyToID("_KnotAmount");
        private static readonly int WetId = Shader.PropertyToID("_WetSmoothness");
        private static readonly int DryId = Shader.PropertyToID("_DrySmoothness");

        public static readonly Color RestColor = Hex(0x1c, 0x10, 0x0e);
        public static readonly Color FleshTone = Hex(0x22, 0x13, 0x10);
        public static readonly Color VeinColor = Hex(0x4a, 0x1c, 0x1a);
        public static readonly Color GlowColor = Hex(0x92, 0x23, 0x20);
        public static readonly Color PulseTone = Hex(0x22, 0x0a, 0x0a);
        public static readonly Color CrownTone = Hex(0x9a, 0x86, 0x6a);

        private static readonly int BoneColorId = Shader.PropertyToID("_BoneColor");
        private static readonly int CystColorId = Shader.PropertyToID("_CystColor");
        private static readonly int CystShareId = Shader.PropertyToID("_CystShare");
        private static readonly int CystSmoothId = Shader.PropertyToID("_CystSmoothness");
        private static readonly int CystPulseGlowId = Shader.PropertyToID("_CystPulseGlow");
        private static readonly int BumpId = Shader.PropertyToID("_Bump");

        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Transform[] _bodies;
        private readonly Renderer[] _bodyRenderers;
        private readonly Transform[] _crowns;
        private readonly Transform[] _wraps;
        private readonly Light[] _lights;
        private readonly Vector3[] _crownHome;
        private readonly float[] _flinch;
        private readonly float[] _flinchStrength;
        private readonly Transform[] _pieces;
        private readonly Vector3[] _pieceHome;
        private readonly float[] _pieceDelay;
        private readonly bool[] _pieceNear;
        private readonly float _lightIntensity;
        private float _swell;
        private float _shownSwell = -1f;
        private float _twitch;
        private float _openTime;
        private bool _done;

        private CystWall(Transform[] bodies, Renderer[] bodyRenderers, Transform[] crowns, Transform[] wraps, Light[] lights, Transform[] pieces, float[] pieceX, float lightIntensity, int wall)
        {
            _bodies = bodies;
            _bodyRenderers = bodyRenderers;
            _crowns = crowns;
            _wraps = wraps;
            _lights = lights;
            _lightIntensity = lightIntensity;
            _crownHome = new Vector3[crowns.Length];
            _flinch = new float[bodies.Length];
            _flinchStrength = new float[bodies.Length];
            for (var c = 0; c < crowns.Length; c++)
            {
                _crownHome[c] = crowns[c].localPosition;
            }
            _pieces = pieces;
            _pieceHome = new Vector3[pieces.Length];
            _pieceDelay = new float[pieces.Length];
            _pieceNear = new bool[pieces.Length];
            for (var i = 0; i < pieces.Length; i++)
            {
                _pieceHome[i] = pieces[i].localPosition;
                var gap = float.MaxValue;
                for (var c = 0; c < bodies.Length; c++)
                {
                    gap = Mathf.Min(gap, Mathf.Abs(pieceX[i] - CystWallLayout.Cyst(wall, c).x));
                }
                _pieceDelay[i] = BurstSeconds * 0.5f + gap / SpreadSpeed;
                _pieceNear[i] = gap < NearSpan;
            }
            Apply(0f);
        }

        public bool IsOpen { get; private set; }

        public bool Awake { get; private set; }

        public static CystWall Create(ArenaKit kit, int wall, float spanHalf, float lightIntensity, float lightRange)
        {
            var z = WorldLayout.WallZ(wall);
            var group = kit.Group("Cyst Wall " + wall, kit.DynamicRoot);
            var random = new SeededRandom(kit.Seed * 13 + wall * 977 + 5);
            var materials = kit.Materials;
            var sinew = Pick(BlightMaterials.Sinew(materials), materials.IronBlack);
            var flesh = Pick(BlightMaterials.Flesh(materials), materials.TumorBlack);
            var bone = Pick(BlightMaterials.Bone(materials), flesh);
            var count = CystWallLayout.CystCount(wall);
            var bodies = new Transform[count];
            var bodyRenderers = new Renderer[count];
            var crowns = new Transform[count];
            var wraps = new Transform[count];
            var lights = new Light[count];
            for (var c = 0; c < count; c++)
            {
                var spot = CystWallLayout.Cyst(wall, c);
                var foot = new Vector3(spot.x, 0f, spot.y);
                var body = kit.Piece("Cyst", group, foot, Quaternion.Euler(0f, random.Range(-25f, 25f), 0f), CystMesh(kit.Mesh, random), ArenaMaterials.Set(flesh), true, false);
                bodies[c] = body.transform;
                bodyRenderers[c] = body.GetComponent<MeshRenderer>();
                crowns[c] = kit.Piece("Cyst Crown", body.transform, foot, Quaternion.identity, CrownMesh(kit.Mesh, random), ArenaMaterials.Set(bone), true, false).transform;
                wraps[c] = kit.Piece("Cyst Tendrils", group, foot, Quaternion.identity, WrapMesh(kit.Mesh, random, spot.x, spanHalf), ArenaMaterials.Set(sinew), true, false).transform;
                var light = kit.PointLight("Cyst Glow", group, foot + new Vector3(0f, LightHeight, -LightAhead), GlowColor, 0f, lightRange, false);
                light.enabled = false;
                lights[c] = light;
                Dead(kit, random, group, spot, flesh, bone, sinew);
            }
            var segments = Mathf.Max(1, Mathf.CeilToInt(spanHalf * 2f / SegmentWidth));
            var width = spanHalf * 2f / segments;
            var pieces = new Transform[segments];
            var pieceX = new float[segments];
            for (var s = 0; s < segments; s++)
            {
                var x = -spanHalf + (s + 0.5f) * width;
                pieceX[s] = x;
                var mesh = SegmentMesh(kit.Mesh, random, wall, x, width, 1f, false);
                pieces[s] = kit.Piece("Cyst Wall Mass", group, new Vector3(x, 0f, z), Quaternion.identity, mesh, ArenaMaterials.Set(sinew, bone), true, false).transform;
            }
            Banks(kit, random, group, wall, z, spanHalf, sinew, bone);
            Calm(group, bodyRenderers, crowns);
            return new CystWall(bodies, bodyRenderers, crowns, wraps, lights, pieces, pieceX, lightIntensity, wall);
        }

        private static void Calm(Transform group, Renderer[] bodies, Transform[] crowns)
        {
            var calm = new MaterialPropertyBlock();
            calm.SetFloat(FlashGlowId, 0f);
            calm.SetFloat(CreaseGlowId, 0f);
            var crown = new MaterialPropertyBlock();
            crown.SetFloat(FlashGlowId, 0f);
            crown.SetColor(BoneColorId, CrownTone);
            var renderers = group.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (System.Array.IndexOf(bodies, renderer) >= 0)
                {
                    continue;
                }
                renderer.SetPropertyBlock(System.Array.IndexOf(crowns, renderer.transform) >= 0 ? crown : calm);
            }
        }

        public void Wake()
        {
            Awake = true;
        }

        public void Pulse()
        {
            if (!IsOpen)
            {
                _twitch = 1f;
            }
        }

        public void SetSwell(float swell01)
        {
            _swell = IsOpen ? 0f : Mathf.Clamp01(swell01);
        }

        public void Flinch(int cyst, float strength)
        {
            if (IsOpen || cyst < 0 || cyst >= _flinch.Length)
            {
                return;
            }
            _flinch[cyst] = FlinchSeconds;
            _flinchStrength[cyst] = Mathf.Clamp01(strength);
        }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }
            IsOpen = true;
            _swell = 0f;
            _openTime = 0f;
            Apply(0f);
            for (var c = 0; c < _lights.Length; c++)
            {
                _lights[c].enabled = false;
            }
        }

        public void Tick(float deltaTime)
        {
            if (_done)
            {
                return;
            }
            if (IsOpen)
            {
                TickOpen(deltaTime);
                return;
            }
            _twitch = Mathf.Max(0f, _twitch - deltaTime * 3f);
            if (Mathf.Abs(_swell - _shownSwell) > 0.004f)
            {
                Apply(_swell);
            }
            var twitch = _twitch * _twitch * Mathf.Sin(_twitch * 40f);
            for (var c = 0; c < _bodies.Length; c++)
            {
                var flinch = 0f;
                if (_flinch[c] > 0f)
                {
                    _flinch[c] -= deltaTime;
                    flinch = Mathf.Max(0f, _flinch[c]) / FlinchSeconds * _flinchStrength[c];
                }
                var grow = 1f + SwellScale * _swell - 0.06f * flinch;
                _bodies[c].localScale = new Vector3(grow + 0.03f * flinch, grow, grow + 0.03f * flinch);
                _crowns[c].localPosition = _crownHome[c] + Vector3.up * (CrownLift * _swell + 0.05f * flinch);
                var reach = 1f + WrapReach * _swell + 0.03f * twitch;
                _wraps[c].localScale = new Vector3(reach, 1f + 0.5f * WrapReach * _swell, reach);
            }
            var near = 1f + NearReach * _swell + 0.015f * twitch;
            for (var i = 0; i < _pieces.Length; i++)
            {
                if (_pieceNear[i])
                {
                    _pieces[i].localScale = new Vector3(1f, near, near);
                }
            }
        }

        private void TickOpen(float deltaTime)
        {
            _openTime += deltaTime;
            var burst = Mathf.Clamp01(_openTime / BurstSeconds);
            for (var c = 0; c < _bodies.Length; c++)
            {
                var grow = burst < 0.3f ? 1f + 0.25f * burst / 0.3f : Mathf.Lerp(1.25f, 0.12f, (burst - 0.3f) / 0.7f);
                _bodies[c].localScale = new Vector3(grow * 1.1f, grow, grow * 1.1f);
                _bodies[c].localPosition = new Vector3(_bodies[c].localPosition.x, -0.6f * burst * burst, _bodies[c].localPosition.z);
                _wraps[c].localScale = Shrivel(Ease(_openTime / ShrivelSeconds));
                if (burst >= 1f && _bodies[c].gameObject.activeSelf)
                {
                    _bodies[c].gameObject.SetActive(false);
                }
            }
            var finished = burst >= 1f;
            for (var i = 0; i < _pieces.Length; i++)
            {
                var t = Mathf.Clamp01((_openTime - _pieceDelay[i]) / ShrivelSeconds);
                var e = Ease(t);
                _pieces[i].localScale = Shrivel(e);
                _pieces[i].localPosition = _pieceHome[i] + Vector3.down * (0.3f * e);
                if (t >= 1f)
                {
                    if (_pieces[i].gameObject.activeSelf)
                    {
                        _pieces[i].gameObject.SetActive(false);
                    }
                }
                else
                {
                    finished = false;
                }
            }
            if (finished && _openTime > ShrivelSeconds)
            {
                for (var c = 0; c < _wraps.Length; c++)
                {
                    _wraps[c].gameObject.SetActive(false);
                }
                _done = true;
            }
        }

        private void Apply(float swell)
        {
            _shownSwell = swell;
            _block.Clear();
            var body = BodyTone(swell);
            _block.SetColor(FleshColorId, Color.Lerp(FleshTone, PulseTone, swell));
            _block.SetColor(DarkColorId, body);
            _block.SetColor(UmberColorId, body);
            _block.SetColor(VeinColorId, VeinColor);
            _block.SetFloat(VeinGlowId, VeinGlow * swell);
            _block.SetColor(CystColorId, body);
            _block.SetFloat(CystShareId, 1f);
            _block.SetFloat(CystSmoothId, RestWet);
            _block.SetFloat(CystPulseGlowId, 0f);
            _block.SetFloat(BumpId, BodyBump);
            _block.SetFloat(FlashGlowId, 0f);
            _block.SetFloat(CreaseGlowId, 0f);
            _block.SetFloat(KnotId, 0f);
            _block.SetFloat(WetId, Mathf.Lerp(RestWet, PulseWet, swell));
            _block.SetFloat(DryId, Mathf.Lerp(RestWet - 0.05f, PulseWet - 0.05f, swell));
            for (var c = 0; c < _bodyRenderers.Length; c++)
            {
                if (_bodyRenderers[c] != null)
                {
                    _bodyRenderers[c].SetPropertyBlock(_block);
                }
                var on = swell > 0.01f;
                if (_lights[c].enabled != on)
                {
                    _lights[c].enabled = on;
                }
                _lights[c].intensity = _lightIntensity * swell;
            }
        }

        internal static Color BodyTone(float swell)
        {
            return Color.Lerp(RestColor, PulseTone, Mathf.Clamp01(swell));
        }

        private static Vector3 Shrivel(float e)
        {
            return new Vector3(Mathf.Lerp(1f, 0.6f, e), Mathf.Lerp(1f, 0.08f, e), Mathf.Lerp(1f, 0.55f, e));
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static Mesh CystMesh(MeshBuilder mesh, SeededRandom random)
        {
            mesh.Begin(1);
            mesh.Tile(1.1f);
            var radius = CystWallLayout.CystRadius;
            var height = CystWallLayout.CystHeight;
            BlightShapes.Nodule(mesh, new Vector3(0f, height * 0.52f, 0f), new Vector3(radius, height * 0.52f, radius * 0.92f), random.Range(0, 100000), 0.22f, 0.12f, 2, 0.9f);
            for (var i = 0; i < 3; i++)
            {
                var angle = random.Range(0f, 360f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(angle) * radius * 0.7f, random.Range(0.35f, 0.8f), Mathf.Sin(angle) * radius * 0.7f);
                var size = random.Range(0.38f, 0.55f);
                BlightShapes.Nodule(mesh, at, new Vector3(size, size * 0.85f, size), random.Range(0, 100000), 0.25f, 0.4f, 1, 0.8f);
            }
            return mesh.ToMesh("Cyst");
        }

        private static Mesh CrownMesh(MeshBuilder mesh, SeededRandom random)
        {
            mesh.Begin(1);
            mesh.Tile(0.6f);
            var top = CystWallLayout.CystHeight * 1.1f;
            var count = 8;
            for (var i = 0; i < count; i++)
            {
                var angle = (i + random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
                var ring = random.Range(0.1f, 0.45f);
                var at = new Vector3(Mathf.Cos(angle) * ring, top - ring * 0.35f, Mathf.Sin(angle) * ring);
                var size = random.Range(0.12f, 0.2f);
                BlightShapes.Nodule(mesh, at, new Vector3(size, size * 1.2f, size), random.Range(0, 100000), 0.2f, 0.2f, 0);
            }
            return mesh.ToMesh("Cyst Crown");
        }

        private static Mesh WrapMesh(MeshBuilder mesh, SeededRandom random, float x, float spanHalf)
        {
            mesh.Begin(1);
            mesh.Tile(1.1f);
            var radius = CystWallLayout.CystRadius;
            var height = CystWallLayout.CystHeight;
            for (var i = 0; i < 3; i++)
            {
                var swing = random.Range(-0.5f, 0.5f);
                var from = new Vector3(-radius - 0.3f, 0.1f, swing);
                var to = new Vector3(radius + 0.3f, 0.1f, -swing);
                BlightShapes.Cord(mesh, random, from, to, random.Range(0.1f, 0.16f), -(height + 0.15f), 7);
            }
            for (var i = 0; i < 6; i++)
            {
                var side = (i & 1) == 0 ? -1f : 1f;
                var top = new Vector3(side * random.Range(0.2f, 0.6f), height * random.Range(0.8f, 0.95f), random.Range(-0.4f, 0.3f));
                var reach = Mathf.Min(random.Range(3.5f, 6.5f), spanHalf + 4f - Mathf.Abs(x));
                var end = new Vector3(side * reach, random.Range(0.6f, 2.6f), random.Range(-0.6f, 0.8f));
                BlightShapes.Cord(mesh, random, top, end, random.Range(0.08f, 0.14f), random.Range(0.2f, 0.6f), 6);
            }
            for (var i = 0; i < 5; i++)
            {
                var angle = random.Range(200f, 340f) * Mathf.Deg2Rad;
                var root = new Vector3(Mathf.Cos(angle) * (radius + 0.2f), 0f, Mathf.Sin(angle) * (radius + 0.2f));
                BlightShapes.Tendril(mesh, random, root, new Vector3(root.x, 0f, root.z), random.Range(1f, 1.8f), random.Range(0.07f, 0.12f), random.Range(120f, 220f), 6);
            }
            return mesh.ToMesh("Cyst Tendrils");
        }

        private static Mesh SegmentMesh(MeshBuilder mesh, SeededRandom random, int wall, float centerX, float width, float height, bool bank)
        {
            mesh.Begin(2);
            mesh.Tile(1.1f);
            var half = width * 0.5f;
            var bundles = bank ? 6 : 7;
            for (var i = 0; i < bundles; i++)
            {
                var x = -half + (i + 0.5f) * (width / bundles) + random.Range(-0.3f, 0.3f);
                if (!bank && NearCyst(wall, centerX + x, 1.7f))
                {
                    continue;
                }
                var root = new Vector3(x, -0.1f, random.Range(-0.6f, 1.1f));
                var heading = new Vector3(random.Range(-0.6f, 0.6f), 0f, random.Range(-0.8f, 0.4f));
                var length = random.Range(bank ? 4.2f : 2.4f, bank ? 6.2f : 3.8f) * height;
                BlightShapes.Bundle(mesh, random, root, heading, length, random.Range(0.24f, 0.36f), random.Range(40f, 120f), 3, 6);
            }
            for (var i = 0; i < 5; i++)
            {
                var root = new Vector3(random.Range(-half, half), 0f, random.Range(-1.1f, 1.1f));
                var heading = new Vector3(random.Range(-0.5f, 0.5f), 0f, random.Value() < 0.7f ? -1f : 1f);
                BlightShapes.Tendril(mesh, random, root, heading, random.Range(1.2f, 2.4f), random.Range(0.08f, 0.14f), random.Range(150f, 280f), 6);
            }
            for (var i = 0; i < 5; i++)
            {
                var from = new Vector3(-half - 0.5f, random.Range(0.25f, 1.6f) * height, random.Range(-1f, 1f));
                var to = new Vector3(half + 0.5f, random.Range(0.25f, 1.6f) * height, random.Range(-1f, 1f));
                BlightShapes.Cord(mesh, random, from, to, random.Range(0.09f, 0.15f), random.Range(0.1f, 0.4f), 6);
            }
            var sacs = bank ? 2 : 3;
            for (var i = 0; i < sacs; i++)
            {
                var x = -half + (i + 0.5f) * (width / sacs) + random.Range(-0.5f, 0.5f);
                if (!bank && NearCyst(wall, centerX + x, 1.9f))
                {
                    continue;
                }
                var size = random.Range(0.35f, 0.6f);
                var center = new Vector3(x, size * random.Range(0.5f, 1.4f), random.Range(-0.5f, 0.3f));
                BlightShapes.BoundSac(mesh, random, center, new Vector3(size, size * random.Range(0.8f, 1.05f), size * 0.9f), -center.y, random.Range(0, 100000), 1, 0, 1, 3);
                mesh.Submesh(0);
            }
            return mesh.ToMesh(bank ? "Cyst Wall Bank" : "Cyst Wall Mass");
        }

        private static void Banks(ArenaKit kit, SeededRandom random, Transform group, int wall, float z, float spanHalf, Material sinew, Material bone)
        {
            var outer = WorldLayout.HalfWidth + BankReach;
            var reach = outer - spanHalf;
            if (reach <= 0.5f)
            {
                return;
            }
            var segments = Mathf.Max(1, Mathf.CeilToInt(reach / SegmentWidth));
            var width = reach / segments;
            for (var side = -1; side <= 1; side += 2)
            {
                for (var s = 0; s < segments; s++)
                {
                    var x = side * (spanHalf + (s + 0.5f) * width);
                    var climb = s == 0 ? 1.15f : random.Range(0.8f, 1f);
                    var mesh = SegmentMesh(kit.Mesh, random, wall, x, width, climb, true);
                    kit.Piece("Cyst Wall Bank", group, new Vector3(x, 0f, z), Quaternion.identity, mesh, ArenaMaterials.Set(sinew, bone), true, false);
                }
                var inner = side * (spanHalf + BankInset);
                var edge = side * (WorldLayout.HalfWidth - BankInset);
                kit.Obstacles.AddLine(new Vector3(inner, 0f, z), new Vector3(edge, 0f, z), 1.6f);
            }
        }

        private static void Dead(ArenaKit kit, SeededRandom random, Transform group, Vector2 spot, Material flesh, Material bone, Material sinew)
        {
            var mesh = kit.Mesh;
            mesh.Begin(3);
            mesh.Tile(1f);
            for (var k = 0; k < 2; k++)
            {
                var side = k == 0 ? -1f : 1f;
                var at = new Vector3(side * random.Range(1.7f, 2.6f), 0.22f, random.Range(-1.3f, -0.9f) - CystWallLayout.CystBehind);
                var turn = Quaternion.Euler(0f, random.Range(60f, 120f) * side, 0f);
                mesh.Submesh(0);
                BlightShapes.Nodule(mesh, at, turn * new Vector3(0.3f, 0.24f, 0.82f), random.Range(0, 100000), 0.25f, 0.5f, 1, 0.4f);
                mesh.Submesh(1);
                var head = at + turn * new Vector3(0f, 0.02f, 0.92f);
                BlightShapes.Nodule(mesh, head, new Vector3(0.15f, 0.14f, 0.17f), random.Range(0, 100000), 0.15f, 0.4f, 0);
                mesh.Submesh(2);
                for (var i = 0; i < 3; i++)
                {
                    var along = turn * new Vector3(0f, 0f, random.Range(-0.6f, 0.6f));
                    BlightShapes.Cord(mesh, random, at + along + turn * new Vector3(-0.45f, -0.2f, 0f), at + along + turn * new Vector3(0.45f, -0.2f, 0.1f), random.Range(0.05f, 0.08f), -0.42f, 5);
                }
            }
            kit.Piece("Cyst Wall Dead", group, new Vector3(spot.x, 0f, spot.y), Quaternion.identity, mesh.ToMesh("Cyst Wall Dead"), ArenaMaterials.Set(flesh, bone, sinew), true, false);
        }

        private static bool NearCyst(int wall, float x, float gap)
        {
            var count = CystWallLayout.CystCount(wall);
            for (var c = 0; c < count; c++)
            {
                if (Mathf.Abs(x - CystWallLayout.Cyst(wall, c).x) < gap)
                {
                    return true;
                }
            }
            return false;
        }

        private static Material Pick(Material material, Material fallback)
        {
            return material != null ? material : fallback;
        }

        private static Color Hex(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }
    }
}
