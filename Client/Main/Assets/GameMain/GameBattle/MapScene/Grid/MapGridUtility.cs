using UnityEngine;

public static class MapGridUtility
{
    public const string MapGridRootName = "MapGridRoot";

    public static Transform FindMapGridRoot(Transform from = null)
    {
        if (from != null)
        {
            MapGridRoot rootFromHierarchy = from.GetComponentInParent<MapGridRoot>();
            if (rootFromHierarchy != null)
            {
                return rootFromHierarchy.transform;
            }

            Transform current = from;
            while (current != null)
            {
                if (current.name == MapGridRootName)
                {
                    return current;
                }

                current = current.parent;
            }
        }

        MapGridRoot root = Object.FindObjectOfType<MapGridRoot>();
        if (root != null)
        {
            return root.transform;
        }

        GameObject gridRoot = GameObject.Find(MapGridRootName);
        return gridRoot != null ? gridRoot.transform : null;
    }

    public static Vector3 GetGridWorldOrigin(Transform from = null)
    {
        Transform gridRoot = FindMapGridRoot(from);
        return gridRoot != null ? gridRoot.position : Vector3.zero;
    }

    public static Vector2 ToGridLocalWorld(Vector2 world, Transform from = null)
    {
        Vector3 origin = GetGridWorldOrigin(from);
        return world - new Vector2(origin.x, origin.y);
    }
}
