using UnityEditor;
using UnityEngine;

public static class GridCollisionPrefabBaker
{
    private const string GridPrefabPath = "Assets/Prefab/Grid.prefab";

    [MenuItem("Tools/源起骑士/Rebuild Grid Colliders")]
    public static void BakeGridPrefabColliders()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(GridPrefabPath);

        try
        {
            GridCollisionSetup setup = root.GetComponent<GridCollisionSetup>();
            if (setup == null)
            {
                setup = root.AddComponent<GridCollisionSetup>();
            }

            setup.ConfigureColliders();
            PrefabUtility.SaveAsPrefabAsset(root, GridPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
