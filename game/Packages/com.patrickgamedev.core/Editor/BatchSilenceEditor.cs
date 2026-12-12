using UnityEditor;
using UnityEngine;

namespace PatrickGamedev.Core.Editor
{
    [InitializeOnLoad]
    public static class BatchSilenceEditor
    {
        static BatchSilenceEditor()
        {
            BatchSilence.Apply(Application.isBatchMode);
        }
    }
}
