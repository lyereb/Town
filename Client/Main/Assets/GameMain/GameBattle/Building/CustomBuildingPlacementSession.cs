using System.Collections.Generic;
using Dragon.Logic;
using Dragon.Resource;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 自定义建造的摆放过程。由 <see cref="MapSceneManager"/> 持有并每帧驱动。
/// 商店选中建筑后生成预览，确认时打日志并清掉，取消或点到其他界面也清掉。
/// </summary>
public class CustomBuildingPlacementSession
{
    public const string PrefabAddress = "CustomBuilding";

    private const string EntityRootName = "EntityRoot";

    private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();

    private CustomBuildingPlacement _placement;
    private int _requestVersion;
    private bool _waiting;
    private bool _ignoreUntilRelease;

    public void Begin(int buildingId)
    {
        if (buildingId <= 0)
        {
            Debug.LogWarning("[CustomBuildingPlacement] Begin ignored, building id is invalid.");
            return;
        }

        StopActive();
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
            });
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
            return;
        }

        _placement = placement;
        placement.Confirmed += OnConfirmed;
        placement.Canceled += OnCanceled;
        placement.Begin(buildingId, GetSpawnWorldPosition());
    }

    private void OnConfirmed(CustomBuildingPlacement placement)
    {
        if (placement != _placement)
        {
            return;
        }

        Debug.Log(
            $"[CustomBuildingPlacement] Confirm buildingId={placement.BuildingId}, " +
            $"logicPosition={placement.LogicPosition}, anchor={placement.Anchor}, canPlace={placement.CanPlace}");
        _placement = null;
    }

    private void OnCanceled(CustomBuildingPlacement placement)
    {
        if (placement == _placement)
        {
            _placement = null;
        }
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
