using UnityEngine;

namespace Prototype
{
    public sealed class Hud
    {
        private const float XpBarHeight = 10f;
        private const float LineTop = 20f;
        private const float LineHeight = 28f;
        private const float HealthBarWidth = 64f;
        private const float HealthBarHeight = 7f;
        private const float HealthBarDrop = 0.95f;
        private const float CardWidth = 250f;
        private const float CardHeight = 270f;
        private const float CardGap = 24f;
        private const float CardEdge = 3f;
        private const float ComboWidth = 220f;
        private const float ComboTop = 96f;
        private const float ComboHeight = 64f;
        private const int ComboCache = 10000;
        private const string ComboOverflow = "9999+";
        private const int AirCache = 16;
        private const float ComboShadow = 3f;

        private GUIStyle _line;
        private GUIStyle _center;
        private GUIStyle _hint;
        private GUIStyle _number;
        private GUIStyle _bigNumber;
        private GUIStyle _banner;
        private GUIStyle _cardTitle;
        private GUIStyle _cardText;
        private GUIStyle _cardKey;
        private GUIStyle _combo;
        private GUIStyle _comboLabel;
        private GUIStyle _comboShadow;
        private GUIStyle _comboAir;
        private readonly string[] _airTexts = new string[AirCache];
        private readonly Color _accent;
        private static readonly string[] ComboTexts = new string[ComboCache];

        public Hud() : this(Theme.BigNumberColor)
        {
        }

        public Hud(Color accent)
        {
            _accent = accent;
        }

        public void EnsureStyles()
        {
            if (_line != null)
            {
                return;
            }
            _line = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            _line.normal.textColor = Color.white;
            _center = new GUIStyle(_line) { fontSize = 28, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _hint = new GUIStyle(_line) { fontSize = 17, alignment = TextAnchor.UpperCenter };
            _hint.normal.textColor = Theme.CardKeyColor;
            _number = new GUIStyle(_line) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _bigNumber = new GUIStyle(_number) { fontSize = 24 };
            _bigNumber.normal.textColor = _accent;
            _banner = new GUIStyle(_line) { fontSize = 26, alignment = TextAnchor.UpperCenter };
            _banner.normal.textColor = _accent;
            _cardTitle = new GUIStyle(_line) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
            _cardTitle.normal.textColor = _accent;
            _cardText = new GUIStyle(_line) { fontSize = 17, alignment = TextAnchor.UpperCenter, wordWrap = true };
            _cardKey = new GUIStyle(_hint) { fontSize = 15 };
            _combo = new GUIStyle(_line) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            _combo.normal.textColor = _accent;
            _comboLabel = new GUIStyle(_line) { fontSize = 18, alignment = TextAnchor.UpperRight };
            _comboLabel.normal.textColor = Theme.CardKeyColor;
            _comboShadow = new GUIStyle(_combo);
            _comboShadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            _comboAir = new GUIStyle(_comboLabel) { fontStyle = FontStyle.Bold };
            _comboAir.normal.textColor = _accent;
        }

        public void DrawNumbers(FloatingNumbers numbers, Camera camera)
        {
            numbers.Draw(camera, _number, _bigNumber);
        }

        public void DrawXpBar(float fraction)
        {
            Fill(new Rect(0f, 0f, Screen.width, XpBarHeight), Theme.XpBackColor);
            Fill(new Rect(0f, 0f, Screen.width * Mathf.Clamp01(fraction), XpBarHeight), Theme.XpFillColor);
        }

        public void DrawHealthBar(Camera camera, Vector3 worldPosition, float fraction)
        {
            var screen = camera.WorldToScreenPoint(worldPosition + Vector3.down * HealthBarDrop);
            var rect = new Rect(screen.x - HealthBarWidth * 0.5f, Screen.height - screen.y, HealthBarWidth, HealthBarHeight);
            Fill(rect, Theme.HealthBackColor);
            rect.width *= Mathf.Clamp01(fraction);
            Fill(rect, Theme.HealthFillColor);
        }

        public void DrawLines(string[] lines)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i] != null)
                {
                    GUI.Label(new Rect(16f, LineTop + LineHeight * i, 1600f, LineHeight), lines[i], _line);
                }
            }
        }

        public void DrawFooter(string text)
        {
            GUI.Label(new Rect(16f, Screen.height - 40f, Screen.width - 32f, LineHeight), text, _line);
        }

        public void DrawBanner(string text, float alpha)
        {
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(0f, 170f, Screen.width, 40f), text, _banner);
            GUI.color = previous;
        }

        public void DrawEnd(string text)
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), Theme.DimColor);
            GUI.Label(new Rect(Screen.width * 0.1f, 0f, Screen.width * 0.8f, Screen.height), text, _center);
        }

        public int DrawCards(string header, string[] titles, string[] bodies, int focus, out int hover)
        {
            hover = -1;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), Theme.DimColor);
            var count = titles.Length;
            var left = (Screen.width - (count * CardWidth + (count - 1) * CardGap)) * 0.5f;
            var top = (Screen.height - CardHeight) * 0.5f;
            GUI.Label(new Rect(0f, top - 64f, Screen.width, 40f), header, _center);
            var mouse = Event.current.mousePosition;
            var clicked = -1;
            for (var i = 0; i < count; i++)
            {
                var rect = new Rect(left + i * (CardWidth + CardGap), top, CardWidth, CardHeight);
                if (rect.Contains(mouse))
                {
                    hover = i;
                }
                Fill(new Rect(rect.x - CardEdge, rect.y - CardEdge, rect.width + CardEdge * 2f, rect.height + CardEdge * 2f), i == focus ? Theme.CardFocusColor : Theme.CardEdgeColor);
                Fill(rect, Theme.CardColor);
                GUI.Label(new Rect(rect.x, rect.y + 12f, rect.width, 22f), Theme.CardKeys[i], _cardKey);
                GUI.Label(new Rect(rect.x, rect.y + 36f, rect.width, 34f), titles[i], _cardTitle);
                GUI.Label(new Rect(rect.x + 14f, rect.y + 80f, rect.width - 28f, rect.height - 88f), bodies[i], _cardText);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    clicked = i;
                }
            }
            GUI.Label(new Rect(0f, top + CardHeight + 20f, Screen.width, LineHeight), Theme.CardsHint, _hint);
            return clicked;
        }

        public void DrawCombo(int count, float windowLeft, int airHits)
        {
            var left = Screen.width - ComboWidth - 32f;
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.4f + 0.6f * Mathf.Clamp01(windowLeft));
            var digits = ComboText(count);
            GUI.Label(new Rect(left + ComboShadow, ComboTop + ComboShadow, ComboWidth, ComboHeight), digits, _comboShadow);
            GUI.Label(new Rect(left, ComboTop, ComboWidth, ComboHeight), digits, _combo);
            GUI.Label(new Rect(left, ComboTop + ComboHeight - 4f, ComboWidth, LineHeight), Theme.ComboLabel, _comboLabel);
            if (airHits > 0)
            {
                GUI.Label(new Rect(left, ComboTop + ComboHeight - 4f + LineHeight, ComboWidth, LineHeight), AirText(airHits), _comboAir);
            }
            GUI.color = previous;
            var bar = ComboWidth * 0.6f;
            Fill(new Rect(left + ComboWidth - bar, ComboTop + ComboHeight + 24f, bar, 4f), Theme.XpBackColor);
            Fill(new Rect(left + ComboWidth - bar * Mathf.Clamp01(windowLeft), ComboTop + ComboHeight + 24f, bar * Mathf.Clamp01(windowLeft), 4f), _accent);
        }

        private string AirText(int hits)
        {
            if (hits < 0 || hits >= _airTexts.Length)
            {
                return string.Format(Theme.AirHitsFormat, hits);
            }
            if (_airTexts[hits] == null)
            {
                _airTexts[hits] = string.Format(Theme.AirHitsFormat, hits);
            }
            return _airTexts[hits];
        }

        private static string ComboText(int count)
        {
            if (count >= ComboCache)
            {
                return ComboOverflow;
            }
            count = Mathf.Max(0, count);
            if (ComboTexts[count] == null)
            {
                ComboTexts[count] = count.ToString();
            }
            return ComboTexts[count];
        }

        private static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
