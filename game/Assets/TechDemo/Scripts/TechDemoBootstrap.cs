using UnityEngine;

namespace TechDemo
{
    public sealed class TechDemoBootstrap : MonoBehaviour
    {
        public DemoContext Context { get; private set; }

        private void Start()
        {
            Hittables.Clear();
            var context = new DemoContext();
            context.Root = transform;
            context.CameraRig = Create<CameraRig>("Camera Rig");
            context.Lighting = Create<DemoLighting>("Lighting");
            context.Rust = Create<RustField>("Rust Field");
            context.Arena = Create<Arena>("Arena");
            context.Vfx = Create<VfxLibrary>("Vfx");
            context.Audio = Create<DemoAudio>("Audio");
            context.HitStop = Create<HitStop>("Hit Stop");
            context.Game = Create<DemoGame>("Game");
            Context = context;
            context.CameraRig.Build(context);
            context.Lighting.Build(context);
            context.Rust.Build(context);
            context.Arena.Build(context);
            context.Vfx.Build(context);
            context.Audio.Build(context);
            context.HitStop.Build(context);
            context.Game.Build(context);
        }

        private void OnDestroy()
        {
            Hittables.Clear();
        }

        private T Create<T>(string objectName) where T : Component
        {
            var host = new GameObject(objectName);
            host.transform.SetParent(transform, false);
            return host.AddComponent<T>();
        }
    }
}
