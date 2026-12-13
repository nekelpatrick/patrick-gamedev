using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public sealed class CardKindAssets
    {
        private const int TintSteps = 24;
        private const int WhiteKey = TintSteps | (TintSteps << 6) | (TintSteps << 12);
        private const int ClipSlots = 5;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int GridId = Shader.PropertyToID("_Grid");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        private readonly Material[] _tintMaterials;
        private readonly Color[] _tintColors;
        private readonly int[] _tintKeys;
        private readonly Material[] _pieceSources;
        private readonly Material[] _pieceMaterials;
        private readonly Material[] _framedSources;
        private readonly CardClip[] _framedClips;
        private readonly Material[] _framedMaterials;
        private readonly CardClip[] _outlineClips = new CardClip[ClipSlots];
        private readonly Material[] _outlineMaterials = new Material[ClipSlots];
        private readonly List<Object> _owned;
        private int _outlineCount;
        private int _tintCount;
        private int _pieceCount;
        private int _framedCount;

        public CardKindAssets(UnitKind kind, CardKindStyle style, int tintCapacity, List<Object> owned)
        {
            Kind = kind;
            Style = style;
            Traits = CardKindTraits.For(kind);
            Height = style.Height;
            _tintMaterials = new Material[tintCapacity];
            _tintColors = new Color[tintCapacity];
            _tintKeys = new int[tintCapacity];
            _pieceSources = new Material[tintCapacity + 4];
            _pieceMaterials = new Material[tintCapacity + 4];
            _framedSources = new Material[(tintCapacity + 1) * ClipSlots];
            _framedClips = new CardClip[(tintCapacity + 1) * ClipSlots];
            _framedMaterials = new Material[(tintCapacity + 1) * ClipSlots];
            _owned = owned;
        }

        public UnitKind Kind { get; }

        public CardKindStyle Style { get; }

        public CardKindTraits Traits { get; }

        public Texture2D Texture { get; set; }

        public float Height { get; set; }

        public float Width { get; set; } = 1f;

        public float Aspect { get; set; } = 1f;

        public float PivotU { get; set; } = 0.5f;

        public float MinU { get; set; } = 0.18f;

        public float MaxU { get; set; } = 0.82f;

        public float FeetMinU { get; set; } = 0.36f;

        public float FeetMaxU { get; set; } = 0.64f;

        public bool Analyzed { get; set; }

        public bool[] Opaque { get; set; }

        public int GridWidth { get; set; }

        public int GridHeight { get; set; }

        public float[] Ember { get; set; }

        public int EmberWidth { get; set; }

        public int EmberHeight { get; set; }

        public float EmberCoverage { get; set; }

        public Mesh CardMesh { get; set; }

        public Mesh PieceMesh { get; set; }

        public Mesh LowerMesh { get; set; }

        public Mesh UpperMesh { get; set; }

        public float HipHeight { get; set; } = 0.85f;

        public Vector2 BodyCenter { get; set; }

        public Vector2 BodySize { get; set; } = Vector2.one;

        public float BlobWidth { get; set; } = 0.8f;

        public float BlobDepth { get; set; } = 0.55f;

        public Material BaseMaterial { get; set; }

        public Material OutlineMaterial { get; set; }

        public Color BaseColor { get; set; } = Color.white;

        public bool Emission { get; set; }

        public bool HasMask { get; set; }

        public Color BaseEmission { get; private set; } = Color.black;

        public CardShardLayout[] Layouts { get; set; }

        public Material CharMaterial { get; set; }

        public Material CharRimMaterial { get; set; }

        public CardBurnMap Burn { get; set; }

        public CardClip Idle { get; set; }

        public CardClip Walk { get; set; }

        public CardClip Attack { get; set; }

        public CardClip Bound { get; set; }

        public CardClip Release { get; set; }

        public Texture2D IdleMask { get; set; }

        public Texture2D WalkMask { get; set; }

        public Texture2D AttackMask { get; set; }

        public Texture2D BoundMask { get; set; }

        public Texture2D ReleaseMask { get; set; }

        public Mesh IdleMesh { get; set; }

        public Mesh WalkMesh { get; set; }

        public Mesh AttackMesh { get; set; }

        public Mesh BoundMesh { get; set; }

        public Mesh ReleaseMesh { get; set; }

        public Mesh[] IdleCells { get; set; }

        public Mesh[] WalkCells { get; set; }

        public Mesh[] AttackCells { get; set; }

        public Mesh[] BoundCells { get; set; }

        public Mesh[] ReleaseCells { get; set; }

        public bool HasFrames => Idle != null || Walk != null || Attack != null;

        public int FramedCount => _framedCount;

        public int TintCount => _tintCount;

        public int OutlineCount => _outlineCount;

        public void WarmFrames(Material source)
        {
            Framed(source, Idle);
            Framed(source, Walk);
            Framed(source, Attack);
            Framed(source, Bound);
            Framed(source, Release);
        }

        public void WarmOutlines()
        {
            Outline(Idle);
            Outline(Walk);
            Outline(Attack);
            Outline(Bound);
            Outline(Release);
        }

        public Mesh Cell(CardClip clip, int index)
        {
            Mesh[] cells = null;
            if (clip != null)
            {
                if (ReferenceEquals(clip, Idle))
                {
                    cells = IdleCells;
                }
                else if (ReferenceEquals(clip, Walk))
                {
                    cells = WalkCells;
                }
                else if (ReferenceEquals(clip, Attack))
                {
                    cells = AttackCells;
                }
                else if (ReferenceEquals(clip, Bound))
                {
                    cells = BoundCells;
                }
                else if (ReferenceEquals(clip, Release))
                {
                    cells = ReleaseCells;
                }
            }
            if (cells == null || cells.Length == 0)
            {
                return Framed(clip);
            }
            return cells[Mathf.Clamp(index, 0, cells.Length - 1)];
        }

        public int CellIndex(CardClip clip, Mesh mesh)
        {
            if (clip == null || mesh == null)
            {
                return -1;
            }
            for (int i = 0; i < clip.Frames; i++)
            {
                if (ReferenceEquals(Cell(clip, i), mesh))
                {
                    return i;
                }
            }
            return -1;
        }

        public Material Framed(Material source, CardClip clip)
        {
            if (source == null || clip == null || clip.Atlas == null)
            {
                return source;
            }
            for (int i = 0; i < _framedCount; i++)
            {
                if (ReferenceEquals(_framedSources[i], source) && ReferenceEquals(_framedClips[i], clip))
                {
                    return _framedMaterials[i];
                }
            }
            if (_framedCount == _framedMaterials.Length)
            {
                return source;
            }
            var material = new Material(source);
            material.name = source.name;
            if (material.HasProperty(BaseMapId))
            {
                material.SetTexture(BaseMapId, clip.Atlas);
            }
            if (HasMask && material.HasProperty(EmissionMapId))
            {
                var mask = Mask(clip);
                material.SetTexture(EmissionMapId, mask != null ? mask : Texture2D.blackTexture);
            }
            _owned.Add(material);
            _framedSources[_framedCount] = source;
            _framedClips[_framedCount] = clip;
            _framedMaterials[_framedCount] = material;
            _framedCount++;
            return material;
        }

        public Material Outline(CardClip clip)
        {
            if (OutlineMaterial == null || clip == null || clip.Atlas == null)
            {
                return OutlineMaterial;
            }
            for (int i = 0; i < _outlineCount; i++)
            {
                if (ReferenceEquals(_outlineClips[i], clip))
                {
                    return _outlineMaterials[i];
                }
            }
            if (_outlineCount == _outlineMaterials.Length)
            {
                return OutlineMaterial;
            }
            var material = new Material(OutlineMaterial);
            material.name = OutlineMaterial.name;
            material.SetTexture(BaseMapId, clip.Atlas);
            material.SetVector(GridId, new Vector4(clip.Cols, clip.Rows, 0f, 0f));
            _owned.Add(material);
            _outlineClips[_outlineCount] = clip;
            _outlineMaterials[_outlineCount] = material;
            _outlineCount++;
            return material;
        }

        public Mesh Framed(CardClip clip)
        {
            Mesh mesh = null;
            if (clip != null)
            {
                if (ReferenceEquals(clip, Idle))
                {
                    mesh = IdleMesh;
                }
                else if (ReferenceEquals(clip, Walk))
                {
                    mesh = WalkMesh;
                }
                else if (ReferenceEquals(clip, Attack))
                {
                    mesh = AttackMesh;
                }
                else if (ReferenceEquals(clip, Bound))
                {
                    mesh = BoundMesh;
                }
                else if (ReferenceEquals(clip, Release))
                {
                    mesh = ReleaseMesh;
                }
            }
            return mesh != null ? mesh : CardMesh;
        }

        public Texture2D Mask(CardClip clip)
        {
            if (clip == null)
            {
                return null;
            }
            if (ReferenceEquals(clip, Idle))
            {
                return IdleMask;
            }
            if (ReferenceEquals(clip, Walk))
            {
                return WalkMask;
            }
            if (ReferenceEquals(clip, Attack))
            {
                return AttackMask;
            }
            if (ReferenceEquals(clip, Bound))
            {
                return BoundMask;
            }
            return ReferenceEquals(clip, Release) ? ReleaseMask : null;
        }

        public void SetBaseEmission(Color color)
        {
            BaseEmission = color;
            if (BaseMaterial == null || !BaseMaterial.HasProperty(EmissionColorId))
            {
                return;
            }
            BaseMaterial.SetColor(EmissionColorId, color);
            for (int i = 0; i < _tintCount; i++)
            {
                _tintMaterials[i].SetColor(EmissionColorId, color);
            }
            for (int i = 0; i < _framedCount; i++)
            {
                _framedMaterials[i].SetColor(EmissionColorId, color);
            }
        }

        public Material TintMaterial(Color tint)
        {
            if (BaseMaterial == null)
            {
                return null;
            }
            int key = Quantize(tint.r) | (Quantize(tint.g) << 6) | (Quantize(tint.b) << 12);
            if (key == WhiteKey)
            {
                return BaseMaterial;
            }
            for (int i = 0; i < _tintCount; i++)
            {
                if (_tintKeys[i] == key)
                {
                    return _tintMaterials[i];
                }
            }
            if (_tintCount < _tintMaterials.Length)
            {
                var color = new Color((key & 63) / (float)TintSteps, ((key >> 6) & 63) / (float)TintSteps, ((key >> 12) & 63) / (float)TintSteps, 1f);
                var material = new Material(BaseMaterial);
                material.name = BaseMaterial.name;
                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, TintColor(color));
                }
                _owned.Add(material);
                _tintKeys[_tintCount] = key;
                _tintColors[_tintCount] = color;
                _tintMaterials[_tintCount] = material;
                _tintCount++;
                WarmFrames(material);
                return material;
            }
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < _tintCount; i++)
            {
                var other = _tintColors[i];
                float dr = other.r - tint.r;
                float dg = other.g - tint.g;
                float db = other.b - tint.b;
                float distance = dr * dr + dg * dg + db * db;
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            return _tintMaterials[nearest];
        }

        public Material PieceMaterial(Material source)
        {
            if (source == null || !source.HasProperty(CullId) || source.GetFloat(CullId) > 0.5f)
            {
                return source;
            }
            for (int i = 0; i < _pieceCount; i++)
            {
                if (ReferenceEquals(_pieceSources[i], source))
                {
                    return _pieceMaterials[i];
                }
            }
            if (_pieceCount == _pieceMaterials.Length)
            {
                return _pieceMaterials[_pieceCount - 1];
            }
            var material = SingleSided(source, _owned);
            _pieceSources[_pieceCount] = source;
            _pieceMaterials[_pieceCount] = material;
            _pieceCount++;
            return material;
        }

        public static Material SingleSided(Material source, List<Object> owned)
        {
            var material = new Material(source);
            material.name = source.name;
            if (material.HasProperty(CullId))
            {
                material.SetFloat(CullId, 2f);
            }
            owned.Add(material);
            return material;
        }

        public Color TintColor(Color tint)
        {
            var baseColor = BaseColor;
            return new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a);
        }

        public void ReleaseAnalysis()
        {
            Opaque = null;
            Ember = null;
        }

        private static int Quantize(float channel)
        {
            return Mathf.Clamp(Mathf.RoundToInt(channel * TintSteps), 0, 63);
        }
    }
}
