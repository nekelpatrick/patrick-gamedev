using System;
using PatrickGamedev.Core.Animation;
using UnityEngine;

namespace TechDemo
{
    public sealed class CardClip
    {
        private readonly float _atlasWidth;
        private readonly float _atlasHeight;

        public CardClip(Texture2D atlas, AtlasClip source)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Atlas = atlas;
            _atlasWidth = atlas != null ? atlas.width : 0f;
            _atlasHeight = atlas != null ? atlas.height : 0f;
        }

        public Texture2D Atlas { get; }

        public AtlasClip Source { get; }

        public Vector4 CardRect => Source.CardRect;

        public int Frames => Source.Frames;

        public int Cols => Source.Cols;

        public int Rows => Source.Rows;

        public float Fps => Source.Fps;

        public int PeakFrame => Source.PeakFrame;

        public float Seconds => Source.Seconds;

        public Vector4 Cell(int index)
        {
            return Source.Cell(index, _atlasWidth, _atlasHeight, AtlasFrames.HalfTexel);
        }
    }
}
