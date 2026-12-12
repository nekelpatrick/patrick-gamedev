using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class BatchSilence
    {
        public static void Apply(bool silent)
        {
            if (!silent)
            {
                return;
            }
            AudioListener.volume = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Boot()
        {
            Apply(Application.isEditor && Application.isBatchMode);
        }
    }
}
