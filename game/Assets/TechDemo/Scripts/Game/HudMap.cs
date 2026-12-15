using UnityEngine;
using UnityEngine.UI;

namespace TechDemo
{
    internal sealed class HudMap
    {
        private const float MapWidth = 148f;
        private const float Pad = 12f;
        private const float Margin = 28f;
        private const float ShareHeight = 30f;
        private const float DotMove = 0.35f;
        private const float DotSize = 10f;
        private const int DotTexels = 32;
        private const float DotRim = 4f;

        private static readonly Color MapTint = new Color(0.46f, 0.46f, 0.44f, 1f);

        private readonly Texture2D _dotTexture;
        private readonly Sprite _dotSprite;
        private readonly RawImage _image;
        private readonly RectTransform _commander;
        private readonly Image[] _mouths = new Image[WorldLayout.RegionCount];
        private readonly bool[] _mouthAlive = new bool[WorldLayout.RegionCount];
        private readonly GameObject[] _walls = new GameObject[WorldLayout.WallCount];
        private readonly bool[] _wallClosed = new bool[WorldLayout.WallCount];
        private readonly Text _share;
        private readonly Vector2 _min;
        private readonly Vector2 _span;
        private readonly float _mapHeight;
        private Texture _texture;
        private Vector2 _shownDot = new Vector2(-1000f, -1000f);
        private int _shownShare = -1;

        public HudMap(Transform root, Font font)
        {
            var area = WorldLayout.PlayArea;
            _min = new Vector2(area.min.x, area.min.z);
            _span = new Vector2(Mathf.Max(1f, area.size.x), Mathf.Max(1f, area.size.z));
            _mapHeight = Mathf.Round(MapWidth * _span.y / _span.x);
            var panelSize = new Vector2(MapWidth + Pad * 2f, _mapHeight + Pad * 2f + ShareHeight);
            var panel = HudKit.Box("Map", root, new Vector2(1f, 0f), new Vector2(-Margin - panelSize.x, Margin + panelSize.y), panelSize, GamePalette.Panel).rectTransform;
            panel.gameObject.AddComponent<Canvas>();
            HudKit.Box("Frame", panel, new Vector2(0f, 1f), new Vector2(Pad - 3f, -Pad + 3f), new Vector2(MapWidth + 6f, _mapHeight + 6f), GamePalette.PanelEdge);
            HudKit.Box("Back", panel, new Vector2(0f, 1f), new Vector2(Pad - 2f, -Pad + 2f), new Vector2(MapWidth + 4f, _mapHeight + 4f), GamePalette.MapFrame);
            var field = HudKit.Rect("Field", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Pad, -Pad), new Vector2(MapWidth, _mapHeight));
            _image = field.gameObject.AddComponent<RawImage>();
            _image.color = GamePalette.MapBack;
            _image.raycastTarget = false;
            for (var w = 0; w < _walls.Length; w++)
            {
                var y = MapY(WorldLayout.WallZ(w));
                var line = HudKit.Rect("Thorns", field, Vector2.zero, new Vector2(0f, 0.5f), new Vector2(0f, y), new Vector2(MapWidth, 3f));
                var image = line.gameObject.AddComponent<Image>();
                image.color = GamePalette.Thorns;
                image.raycastTarget = false;
                _walls[w] = line.gameObject;
                _wallClosed[w] = true;
            }
            var camp = HudKit.Mark("Camp", field, 7f, GamePalette.Gold, true);
            camp.rectTransform.anchoredPosition = MapPoint(WorldLayout.Camp);
            HudKit.Outline(camp, 1f);
            for (var r = 0; r < _mouths.Length; r++)
            {
                var mouth = HudKit.Mark("Mouth", field, 9f, GamePalette.Ember, true);
                mouth.rectTransform.anchoredPosition = MapPoint(WorldLayout.MouthPosition(r));
                HudKit.Outline(mouth, 1f);
                _mouths[r] = mouth;
                _mouthAlive[r] = true;
            }
            _dotTexture = DotTexture();
            _dotSprite = Sprite.Create(_dotTexture, new Rect(0f, 0f, DotTexels, DotTexels), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _dotSprite.name = "Commander Dot";
            var dot = HudKit.Mark("Commander", field, DotSize, GamePalette.Bone, false);
            dot.sprite = _dotSprite;
            _commander = dot.rectTransform;
            _share = HudKit.Label(font, "Clean Land", panel, new Vector2(0f, 1f), new Vector2(0f, -(Pad + _mapHeight + 6f)), new Vector2(panelSize.x, ShareHeight - 4f), HudType.Body, GamePalette.Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            HudKit.Shade(_share, 2f);
        }

        public bool HasTexture => _texture != null;

        public void SetTexture(Texture texture)
        {
            if (texture == null || ReferenceEquals(texture, _texture))
            {
                return;
            }
            _texture = texture;
            _image.texture = texture;
            _image.color = MapTint;
        }

        public void SetCommander(Vector3 world)
        {
            var point = MapPoint(world);
            if ((point - _shownDot).sqrMagnitude < DotMove * DotMove)
            {
                return;
            }
            _shownDot = point;
            _commander.anchoredPosition = point;
        }

        public void SetMouth(int region, bool alive, float pulse)
        {
            if (region < 0 || region >= _mouths.Length)
            {
                return;
            }
            var mouth = _mouths[region];
            if (alive != _mouthAlive[region])
            {
                _mouthAlive[region] = alive;
                mouth.color = alive ? GamePalette.Ember : GamePalette.Gold;
                mouth.rectTransform.sizeDelta = alive ? new Vector2(9f, 9f) : new Vector2(7f, 7f);
                mouth.canvasRenderer.SetAlpha(1f);
            }
            if (alive)
            {
                mouth.canvasRenderer.SetAlpha(0.45f + 0.55f * Mathf.Clamp01(pulse));
            }
        }

        public void SetWall(int wall, bool closed)
        {
            if (wall < 0 || wall >= _walls.Length || closed == _wallClosed[wall])
            {
                return;
            }
            _wallClosed[wall] = closed;
            _walls[wall].SetActive(closed);
        }

        public void SetShare(int percent)
        {
            if (percent == _shownShare)
            {
                return;
            }
            _shownShare = percent;
            _share.text = NumberText.CleanLand(percent);
            _share.color = percent >= 100 ? GamePalette.Gold : GamePalette.Bone;
        }

        public void Release()
        {
            if (_dotSprite != null)
            {
                Object.Destroy(_dotSprite);
            }
            if (_dotTexture != null)
            {
                Object.Destroy(_dotTexture);
            }
        }

        private static Texture2D DotTexture()
        {
            var texture = new Texture2D(DotTexels, DotTexels, TextureFormat.RGBA32, true, false);
            texture.name = "Commander Dot";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.hideFlags = HideFlags.DontSave;
            var pixels = new Color32[DotTexels * DotTexels];
            var center = (DotTexels - 1) * 0.5f;
            var outer = DotTexels * 0.5f - 0.5f;
            var inner = outer - DotRim;
            for (var y = 0; y < DotTexels; y++)
            {
                for (var x = 0; x < DotTexels; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var cover = Mathf.Clamp01(outer - distance + 0.5f);
                    var fill = Mathf.Clamp01(inner - distance + 0.5f);
                    var shade = (byte)Mathf.RoundToInt(255f * fill);
                    var alpha = (byte)Mathf.RoundToInt(255f * cover * Mathf.Lerp(0.85f, 1f, fill));
                    pixels[y * DotTexels + x] = new Color32(shade, shade, shade, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private Vector2 MapPoint(Vector3 world)
        {
            var u = Mathf.Clamp01((world.x - _min.x) / _span.x);
            var v = Mathf.Clamp01((world.z - _min.y) / _span.y);
            return new Vector2(u * MapWidth, v * _mapHeight);
        }

        private float MapY(float z)
        {
            return Mathf.Clamp01((z - _min.y) / _span.y) * _mapHeight;
        }
    }
}
