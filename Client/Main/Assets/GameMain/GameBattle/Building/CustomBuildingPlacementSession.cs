using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Dragon.Library;
using Dragon.Logic;
using Dragon.Resource;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 自定义建造的摆放过程。由 <see cref="MapSceneManager"/> 持有并每帧驱动。
/// 商店选中建筑后生成预览。长按已有自定义建筑时先藏起原建筑再生成预览。
/// 确认时能放就落成建筑，不能放就提示并留下预览。取消、点到其他界面或离开自定义界面时清掉预览；若是在移动旧建筑，则把它放回原位。
/// </summary>
public class CustomBuildingPlacementSession
{
    public const string PrefabAddress = "CustomBuilding";

    private const string EntityRootName = "EntityRoot";
    private const string InvalidPlacementMessage = "这里不能摆放";

    private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();

    private CustomBuildingPlacement _placement;
    private Building _movingBuilding;
    private Vector3 _spawnWorldPosition;
    private bool _continueHeldDrag;
    private int _requestVersion;
    private bool _waiting;
    private bool _ignoreUntilRelease;

    public bool IsActive => _waiting || _placement != null;

    public void Begin(int buildingId)
    {
        if (buildingId <= 0)
        {
            Debug.LogWarning("[CustomBuildingPlacement] Begin ignored, building id is invalid.");
            return;
        }

        StopActive();
        _continueHeldDrag = false;
        BeginAt(buildingId, GetSpawnWorldPosition());
    }

    public void BeginMove(Building building)
    {
        if (building?.Data?.Config == null || building.IsDead || !building.Data.Config.IsCustomBuilding)
        {
            Debug.LogWarning("[CustomBuildingPlacement] BeginMove ignored, building cannot be moved.");
            return;
        }

        int buildingId = building.Data.Config.Id;
        Vector3 logicPosition = building.Data.Position.LogicPosition;
        StopActive();
        _movingBuilding = building;
        Lift(building);
        _continueHeldDrag = true;
        BeginAt(buildingId, logicPosition);
    }

    public void Stop()
    {
        StopActive();
        _ignoreUntilRelease = false;
    }

    public void Tick()
    {
        if (!_waiting && _placement == null)
        {
            return;
        }

        if (_ignoreUntilRelease)
        {
            if (!IsPointerHeld())
            {
                _ignoreUntilRelease = false;
            }

            return;
        }

        if (!TryGetPointerDown(out Vector2 screen) || !IsOtherUi(screen))
        {
            return;
        }

        if (_placement != null)
        {
            _placement.OnCancel();
            return;
        }

        StopActive();
    }

    private void Spawn(GameObject prefab, int buildingId)
    {
        GameObject entityRoot = GameObject.Find(EntityRootName);
        GameObject instance = Object.Instantiate(prefab, entityRoot != null ? entityRoot.transform : null);
        instance.name = prefab.name;
        CustomBuildingPlacement placement = instance.GetComponent<CustomBuildingPlacement>();
        if (placement == null)
        {
            Debug.LogError("[CustomBuildingPlacement] Prefab has no CustomBuildingPlacement.");
            Object.Destroy(instance);
            RestoreMovingBuilding();
            return;
        }

        _placement = placement;
        placement.Confirmed += OnConfirmed;
        placement.Canceled += OnCanceled;
        placement.Begin(buildingId, _spawnWorldPosition);
        if (_continueHeldDrag)
        {
            placement.GrabHeldPointer();
        }
    }

    private void OnConfirmed(CustomBuildingPlacement placement)
    {
        if (placement != _placement)
        {
            return;
        }

        if (!placement.CanPlace)
        {
            if (GameCenter.ToastManager == null)
            {
                Debug.LogWarning("[CustomBuildingPlacement] ToastManager is missing.");
                return;
            }

            GameCenter.ToastManager.Show(InvalidPlacementMessage);
            return;
        }

        int buildingId = placement.BuildingId;
        Vector3 logicPosition = placement.LogicPosition;
        bool moving = _movingBuilding != null;
        Detach(placement);
        Object.Destroy(placement.gameObject);
        if (moving)
        {
            PlaceMovingBuilding(logicPosition);
            return;
        }

        PlaceBuildingAsync(buildingId, logicPosition).Forget();
    }

    private async UniTaskVoid PlaceBuildingAsync(int buildingId, Vector3 logicPosition)
    {
        Building building = await EntitySpawnner.SpawnBuildingAsync(buildingId, logicPosition, false, 0f);
        if (building == null)
        {
            Debug.LogError($"[CustomBuildingPlacement] Spawn fail, buildingId={buildingId}");
            return;
        }

        EntityManager entityManager = MapSceneManager.Instance?.EntityManager;
        if (entityManager == null)
        {
            building.Uninitialize();
            if (building.Skin != null)
            {
                Object.Destroy(building.Skin);
            }

            Debug.LogWarning("[CustomBuildingPlacement] EntityManager is missing.");
            return;
        }

        entityManager.AddEntity(building);
    }

    private void Detach(CustomBuildingPlacement placement)
    {
        placement.Confirmed -= OnConfirmed;
        placement.Canceled -= OnCanceled;
        if (_placement == placement)
        {
            _placement = null;
        }
    }

    private void OnCanceled(CustomBuildingPlacement placement)
    {
        if (placement != _placement)
        {
            return;
        }

        _placement = null;
        RestoreMovingBuilding();
    }

    private void BeginAt(int buildingId, Vector3 worldPosition)
    {
        if (buildingId <= 0)
        {
            RestoreMovingBuilding();
            return;
        }

        _spawnWorldPosition = worldPosition;
        int version = _requestVersion;
        _waiting = true;
        _ignoreUntilRelease = true;
        ResourceManager.Instance.LoadAsync<GameObject>(
            PrefabAddress,
            prefab =>
            {
                if (version != _requestVersion)
                {
                    return;
                }

                _waiting = false;
                if (prefab == null)
                {
                    Debug.LogError($"[CustomBuildingPlacement] Prefab is missing. address={PrefabAddress}");
                    RestoreMovingBuilding();
                    return;
                }

                Spawn(prefab, buildingId);
            },
            exception =>
            {
                if (version != _requestVersion)
                {
                    return;
                }

                _waiting = false;
                Debug.LogError($"[CustomBuildingPlacement] Load fail. address={PrefabAddress}, error={exception.Message}");
                RestoreMovingBuilding();
            });
    }

    private static void Lift(Building building)
    {
        MapSceneManager.Instance?.DiamondGridSystem?.UnregisterEntity(building);
        building.SetSkinVisible(false);
    }

    private void PlaceMovingBuilding(Vector3 logicPosition)
    {
        Building building = _movingBuilding;
        _movingBuilding = null;
        if (building?.Data?.Position == null)
        {
            return;
        }

        Vector3 position = logicPosition;
        position.z = building.Data.Position.LogicPosition.z;
        building.Data.Position.SetLogicPosition(position);
        ShowBuilding(building);
    }

    private void RestoreMovingBuilding()
    {
        Building building = _movingBuilding;
        _movingBuilding = null;
        if (building == null)
        {
            return;
        }

        ShowBuilding(building);
    }

    private static void ShowBuilding(Building building)
    {
        building.SetSkinVisible(true);
        MapSceneManager.Instance?.DiamondGridSystem?.RegisterEntity(building, true);
        MapSceneManager.Instance?.EntityManager?.SyncEntitySkinTransform(building);
    }

    private bool IsOtherUi(Vector2 screen)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return false;
        }

        PointerEventData eventData = new PointerEventData(eventSystem)
        {
            position = screen,
        };
        _raycastResults.Clear();
        eventSystem.RaycastAll(eventData, _raycastResults);
        if (_raycastResults.Count == 0)
        {
            return false;
        }

        GameObject hit = _raycastResults[0].gameObject;
        return _placement == null || hit == null || !hit.transform.IsChildOf(_placement.transform);
    }

    private void StopActive()
    {
        _requestVersion++;
        _waiting = false;
        _continueHeldDrag = false;
        RestoreMovingBuilding();
        if (_placement == null)
        {
            return;
        }

        CustomBuildingPlacement placement = _placement;
        _placement = null;
        placement.Confirmed -= OnConfirmed;
        placement.Canceled -= OnCanceled;
        Object.Destroy(placement.gameObject);
    }

    private static Vector3 GetSpawnWorldPosition()
    {
        Camera camera = Camera.main;
        if (camera != null)
        {
            float depth = Mathf.Abs(camera.transform.position.z);
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, depth));
            world.z = 0f;
            return world;
        }

        Character player = MapSceneManager.Instance != null ? MapSceneManager.Instance.LocalControlledEntity : null;
        if (player != null && player.Skin != null)
        {
            Vector3 position = player.Skin.transform.position;
            position.z = 0f;
            return position;
        }

        return Vector3.zero;
    }

    private static bool TryGetPointerDown(out Vector2 screen)
    {
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    screen = touch.position;
                    return true;
                }
            }

            screen = default;
            return false;
        }

        if (Input.GetMouseButtonDown(0))
        {
            screen = Input.mousePosition;
            return true;
        }

        screen = default;
        return false;
    }

    private static bool IsPointerHeld()
    {
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                TouchPhase phase = Input.GetTouch(i).phase;
                if (phase != TouchPhase.Ended && phase != TouchPhase.Canceled)
                {
                    return true;
                }
            }

            return false;
        }

        return Input.GetMouseButton(0);
    }
}
