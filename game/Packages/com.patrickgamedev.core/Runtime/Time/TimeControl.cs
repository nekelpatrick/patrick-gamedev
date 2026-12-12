using UnityEngine;

namespace PatrickGamedev.Core
{
    [DefaultExecutionOrder(-1000)]
    public sealed class TimeControl : MonoBehaviour
    {
        private static TimeControl _instance;

        public static TimeScaleArbiter Arbiter { get; } = new TimeScaleArbiter();

        public static void Ensure()
        {
            if (_instance != null)
            {
                return;
            }
            var host = new GameObject(nameof(TimeControl));
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<TimeControl>();
        }

        public static void Hitstop(float seconds)
        {
            Arbiter.RequestHitstop(Time.unscaledTime, seconds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            Arbiter.Reset();
        }

        private void Update()
        {
            Time.timeScale = Arbiter.Evaluate(Time.unscaledTime);
        }

        private void OnDestroy()
        {
            if (_instance != this)
            {
                return;
            }
            _instance = null;
            Time.timeScale = 1f;
        }
    }
}
