using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public sealed class SetupFieldFixture : ScriptableObject
    {
        [SerializeField] private bool _flag;
        [SerializeField] private int _count;
        [SerializeField] private long _id;
        [SerializeField] private float _distance = 50f;
        [SerializeField] private Vector2 _split;
        [SerializeField] private Color _tint = Color.white;
        [SerializeField] private string _label = string.Empty;
        [SerializeField] private Object _link;
        [SerializeField] private FilterMode _filter = FilterMode.Point;

        public bool Flag => _flag;
        public int Count => _count;
        public long Id => _id;
        public float Distance => _distance;
        public Vector2 Split => _split;
        public Color Tint => _tint;
        public string Label => _label;
        public Object Link => _link;
        public FilterMode Filter => _filter;
    }
}
