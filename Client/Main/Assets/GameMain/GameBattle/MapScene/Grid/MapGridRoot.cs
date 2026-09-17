using Dragon.Logic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 格子编辑根节点：统一管理 GridMapEditor 与 Scene Gizmo 子对象。
/// 编辑器与运行时共用 <see cref="EnsureInScene"/> 创建/补齐流程。
/// </summary>
[DisallowMultipleComponent]
[ExecuteAlways]
public class MapGridRoot : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("_walkabilityPainter")]
    private GridMapEditor _gridMapEditor;
    [SerializeField] private DiamondGridGizmoDrawer _diamondGridGizmo;
    [SerializeField] private GridBlockedCellsGizmoDrawer _blockedCellsGizmo;

    public GridMapEditor GridMapEditor => _gridMapEditor;
    public DiamondGridGizmoDrawer DiamondGridGizmo => _diamondGridGizmo;
    public GridBlockedCellsGizmoDrawer BlockedCellsGizmo => _blockedCellsGizmo;

    /// <summary>
    /// 查找场景中已有的 MapGridRoot（含仅存在 legacy 同名节点的情况）。
    /// </summary>
    public static MapGridRoot FindExisting()
    {
        MapGridRoot componentRoot = Object.FindObjectOfType<MapGridRoot>(true);
        if (componentRoot != null)
        {
            AttachToSceneRoot(componentRoot.transform);
            return componentRoot;
        }

        GameObject legacyRoot = GameObject.Find(MapGridUtility.MapGridRootName);
        if (legacyRoot == null)
        {
            return null;
        }

        AttachToSceneRoot(legacyRoot.transform);
        MapGridRoot root = legacyRoot.GetComponent<MapGridRoot>();
        if (root == null)
        {
            root = legacyRoot.AddComponent<MapGridRoot>();
        }

        return root;
    }

    /// <summary>
    /// 统一创建/补齐 MapGridRoot 及子对象。编辑器菜单与运行时进图共用。
    /// </summary>
    public static MapGridRoot EnsureInScene(bool createIfMissing = true)
    {
        MapGridRoot root = FindExisting();
        if (root == null && createIfMissing)
        {
            GameObject rootObject = new GameObject(MapGridUtility.MapGridRootName);
            AttachToSceneRoot(rootObject.transform);
            root = rootObject.AddComponent<MapGridRoot>();
        }

        root?.EnsureStructure();
        return root;
    }

    public static void DestroyInScene()
    {
        MapGridRoot root = FindExisting();
        if (root != null)
        {
            Object.Destroy(root.gameObject);
        }
    }

    public void EnsureStructure()
    {
        _gridMapEditor = EnsureGridMapEditor();
        _diamondGridGizmo = EnsureChildComponent<DiamondGridGizmoDrawer>(DiamondGridGizmoDrawer.ComponentName);
        _blockedCellsGizmo = EnsureChildComponent<GridBlockedCellsGizmoDrawer>(GridBlockedCellsGizmoDrawer.ComponentName);
    }

    public void BindRuntimeGrid(DiamondGridSystem gridSystem, MapData mapData = null)
    {
        _diamondGridGizmo?.Bind(gridSystem, mapData);
        _blockedCellsGizmo?.Bind(gridSystem);
    }

    public void UnbindRuntimeGrid()
    {
        _diamondGridGizmo?.Unbind();
        _blockedCellsGizmo?.Unbind();
    }

    public void ApplyWalkability(DiamondGridSystem gridSystem)
    {
        _gridMapEditor?.ApplyWalkabilityToGrid(gridSystem);
    }

    private GridMapEditor EnsureGridMapEditor()
    {
        Transform legacyTransform = transform.Find(GridMapEditor.LegacyComponentName);
        if (legacyTransform != null)
        {
            legacyTransform.name = GridMapEditor.ComponentName;
        }

        return EnsureChildComponent<GridMapEditor>(GridMapEditor.ComponentName);
    }

    private static void AttachToSceneRoot(Transform transform)
    {
        if (transform != null && transform.parent != null)
        {
            transform.SetParent(null);
        }
    }

    private T EnsureChildComponent<T>(string childName) where T : Component
    {
        Transform childTransform = transform.Find(childName);
        GameObject childObject = childTransform != null
            ? childTransform.gameObject
            : new GameObject(childName);

        childObject.transform.SetParent(transform, false);
        childObject.transform.localPosition = Vector3.zero;
        childObject.hideFlags = HideFlags.None;

        T component = childObject.GetComponent<T>();
        if (component == null)
        {
            component = childObject.AddComponent<T>();
        }

        return component;
    }
}
