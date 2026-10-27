using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dragon.Logic
{
    public enum ScenePointerGesture
    {
        Press,
        LongPress,
    }

    /// <summary>
    /// 场景实体点选。不使用碰撞体，把屏幕点转成菱形格子，再查格子占用。
    /// 只负责识别按下和长按，并把这一格上的实体交给 <see cref="MapSceneManager"/> 按当前界面处理。
    /// </summary>
    public class SceneEntityPointer
    {
        public const float LongPressSeconds = 0.3f;
        private const float DragThreshold = 25f;
        private const string SceneCatcherName = "TouchSwipeMoveInput";

        private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();
        private readonly List<Entity> _occupants = new List<Entity>();

        private bool _tracking;
        private int _pointerId = -1;
        private Vector2 _pressScreen;
        private float _pressTime;
        private bool _moved;
        private bool _longPressFired;

        public void Tick(DiamondGridSystem grid)
        {
            if (grid == null || Input.touchCount >= 2)
            {
                Cancel();
                return;
            }

            if (!_tracking)
            {
                if (TryGetPointerDown(out int pointerId, out Vector2 screen) && !IsBlockedByUi(screen))
                {
                    Begin(pointerId, screen);
                    Dispatch(grid, ScenePointerGesture.Press, screen);
                }

                return;
            }

            if (!TryGetTrackedPointer(out Vector2 currentScreen, out bool released))
            {
                Cancel();
                return;
            }

            if ((currentScreen - _pressScreen).sqrMagnitude >= DragThreshold * DragThreshold)
            {
                if (!_moved)
                {
                    MapSceneManager.Instance?.CancelCustomLongPressIndicator();
                }

                _moved = true;
            }

            if (released)
            {
                Cancel();
                return;
            }

            if (!_moved && !_longPressFired && Time.unscaledTime - _pressTime >= LongPressSeconds)
            {
                _longPressFired = true;
                Dispatch(grid, ScenePointerGesture.LongPress, _pressScreen);
            }
        }

        public void Cancel()
        {
            if (_tracking && !_longPressFired)
            {
                MapSceneManager.Instance?.CancelCustomLongPressIndicator();
            }

            _tracking = false;
            _pointerId = -1;
            _moved = false;
            _longPressFired = false;
        }

        private void Begin(int pointerId, Vector2 screen)
        {
            _tracking = true;
            _pointerId = pointerId;
            _pressScreen = screen;
            _pressTime = Time.unscaledTime;
            _moved = false;
            _longPressFired = false;
        }

        private void Dispatch(DiamondGridSystem grid, ScenePointerGesture gesture, Vector2 screen)
        {
            if (!TryScreenToWorld(screen, out Vector2 world))
            {
                return;
            }

            Vector2Int cell = grid.WorldToNearestCell(world);
            CollectOccupants(grid, cell);
            Entity handled = MapSceneManager.Instance?.HandleScenePointer(gesture, _occupants, screen);
            if (handled == null)
            {
                return;
            }

            Debug.Log($"[SceneEntityPointer] {gesture} {Describe(handled)} cell=({cell.x}, {cell.y})");
        }

        private void CollectOccupants(DiamondGridSystem grid, Vector2Int cell)
        {
            grid.CollectOccupants(cell, _occupants);
            for (int i = _occupants.Count - 1; i >= 0; i--)
            {
                if (_occupants[i] == null || _occupants[i].IsDead)
                {
                    _occupants.RemoveAt(i);
                }
            }

            _occupants.Sort(CompareFrontToBack);
        }

        private static int CompareFrontToBack(Entity left, Entity right)
        {
            return GetSortingOrder(right).CompareTo(GetSortingOrder(left));
        }

        private static int GetSortingOrder(Entity entity)
        {
            if (entity.Skin == null)
            {
                return int.MinValue;
            }

            SpriteRenderer[] renderers = entity.Skin.GetComponentsInChildren<SpriteRenderer>(true);
            int best = int.MinValue;
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer renderer = renderers[i];
                if (renderer != null && renderer.sortingOrder > best)
                {
                    best = renderer.sortingOrder;
                }
            }

            return best;
        }

        private static string Describe(Entity entity)
        {
            switch (entity)
            {
                case Building building when building.Data?.Config != null:
                    return $"Building id={building.Data.Config.Id} name={building.Data.Config.DisplayName}";
                case Foundation foundation when foundation.Data?.Config != null:
                    return $"Foundation id={foundation.Data.Config.Id} name={foundation.Data.Config.DisplayName}";
                case Block block when block.Data?.Config != null:
                    return $"Block id={block.Data.Config.Id} prefab={block.Data.Config.PrefabName}";
                case Character character:
                    return $"{character.CharacterType} name={character.GetDisplayName()} instance={character.EntityInstanceId}";
                default:
                    return entity.GetType().Name;
            }
        }

        private bool IsBlockedByUi(Vector2 screen)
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
            for (int i = 0; i < _raycastResults.Count; i++)
            {
                GameObject hit = _raycastResults[i].gameObject;
                if (hit == null || hit.name == SceneCatcherName)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static bool TryScreenToWorld(Vector2 screen, out Vector2 world)
        {
            world = default;
            Camera camera = Camera.main;
            if (camera == null)
            {
                return false;
            }

            float depth = Mathf.Abs(camera.transform.position.z);
            Vector3 point = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            world = point;
            return true;
        }

        private static bool TryGetPointerDown(out int pointerId, out Vector2 screen)
        {
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase != TouchPhase.Began)
                    {
                        continue;
                    }

                    pointerId = touch.fingerId;
                    screen = touch.position;
                    return true;
                }

                pointerId = -1;
                screen = default;
                return false;
            }

            if (Input.GetMouseButtonDown(0))
            {
                pointerId = -1;
                screen = Input.mousePosition;
                return true;
            }

            pointerId = -1;
            screen = default;
            return false;
        }

        private bool TryGetTrackedPointer(out Vector2 screen, out bool released)
        {
            if (_pointerId >= 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.fingerId != _pointerId)
                    {
                        continue;
                    }

                    screen = touch.position;
                    released = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                    return true;
                }

                screen = default;
                released = false;
                return false;
            }

            screen = Input.mousePosition;
            released = Input.GetMouseButtonUp(0);
            return released || Input.GetMouseButton(0);
        }
    }
}
