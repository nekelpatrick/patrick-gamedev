using UnityEditor;

namespace PatrickGamedev.Core.Tests
{
    public static class TempAssetFolder
    {
        public const string Name = "CoreSetupTestTemp";
        public const string Root = "Assets/" + Name;

        public static void Recreate()
        {
            Delete();
            AssetDatabase.CreateFolder("Assets", Name);
        }

        public static void Delete()
        {
            if (AssetDatabase.IsValidFolder(Root))
            {
                AssetDatabase.DeleteAsset(Root);
            }
        }
    }
}
