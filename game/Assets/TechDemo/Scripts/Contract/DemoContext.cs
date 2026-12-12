using UnityEngine;

namespace TechDemo
{
    public sealed class DemoContext
    {
        public Bounds PlayArea = WorldLayout.PlayArea;
        public Transform Root;
        public CameraRig CameraRig;
        public DemoLighting Lighting;
        public RustField Rust;
        public Arena Arena;
        public VfxLibrary Vfx;
        public DemoAudio Audio;
        public HitStop HitStop;
        public DemoGame Game;
    }
}
