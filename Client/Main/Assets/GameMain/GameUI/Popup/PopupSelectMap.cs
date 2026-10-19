using System.Collections.Generic;
using cfg.dragon;
using Dragon.Config;
using UnityEngine;

public class PopupSelectMapData : PopupBaseData
{
}

/// <summary>
/// 选择地图。挂在预制体 popup_select_map 根节点上。
/// </summary>
public class PopupSelectMap : PopupBase<PopupSelectMapData>
{
    public const string PopupAddress = "popup_select_map";

    [SerializeField] private PopupSelectMapSlot _slotPrefab;
    [SerializeField] private RectTransform _container;

    private readonly List<PopupSelectMapSlot> _slots = new List<PopupSelectMapSlot>();
    private PopupSelectMapSlot _selectedSlot;

    protected override void OnOpen(PopupSelectMapData data)
    {
        RebuildSlots();
    }

    protected override void OnClose()
    {
        ClearSlots();
    }

    public void OnConfirm()
    {
        if (_selectedSlot == null)
        {
            Debug.Log("[PopupSelectMap] Confirm, no map selected.");
            return;
        }

        Debug.Log($"[PopupSelectMap] Confirm mapId={_selectedSlot.MapId}");
    }

    private void RebuildSlots()
    {
        ClearSlots();
        if (_slotPrefab == null || _container == null)
        {
            Debug.LogWarning("[PopupSelectMap] Slot prefab or container is not assigned.");
            return;
        }

        IReadOnlyList<map> maps = ConfigManager.Instance.Tables.Tbmap.DataList;
        if (maps == null || maps.Count == 0)
        {
            return;
        }

        for (int i = 0; i < maps.Count; i++)
        {
            map mapConfig = maps[i];
            if (mapConfig == null)
            {
                continue;
            }

            PopupSelectMapSlot slot = Instantiate(_slotPrefab, _container, false);
            slot.gameObject.SetActive(true);
            slot.Init(mapConfig.Id, OnSlotClick);
            _slots.Add(slot);
        }
    }

    private void OnSlotClick(PopupSelectMapSlot slot)
    {
        _selectedSlot = slot;
        for (int i = 0; i < _slots.Count; i++)
        {
            PopupSelectMapSlot current = _slots[i];
            if (current != null)
            {
                current.SetSelected(current == slot);
            }
        }
    }

    private void ClearSlots()
    {
        if (_container != null)
        {
            for (int i = _container.childCount - 1; i >= 0; i--)
            {
                Transform child = _container.GetChild(i);
                if (_slotPrefab != null && child == _slotPrefab.transform)
                {
                    child.gameObject.SetActive(false);
                    continue;
                }

                Destroy(child.gameObject);
            }
        }

        _slots.Clear();
        _selectedSlot = null;
    }
}
