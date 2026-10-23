using System.Collections.Generic;
using cfg.entity.dragon;
using Dragon.Config;
using Dragon.Logic;
using UnityEngine;

public class PopupBuildingShopData : PopupBaseData
{
}

/// <summary>
/// 建造商店。挂在预制体 popup_buildling_shop 根节点上。
/// 打开时列出配置表中所有可自定义建造的建筑。
/// </summary>
public class PopupBuildingShop : PopupBase<PopupBuildingShopData>
{
    public const string PopupAddress = "popup_buildling_shop";

    [SerializeField] private PopupBuildingListSlot _slotPrefab;
    [SerializeField] private RectTransform _container;

    private readonly List<PopupBuildingListSlot> _slots = new List<PopupBuildingListSlot>();
    private PopupBuildingListSlot _selectedSlot;

    protected override void OnOpen(PopupBuildingShopData data)
    {
        RebuildSlots(CollectCustomBuildingIds());
    }

    protected override void OnClose()
    {
        ClearSlots();
    }

    private static List<int> CollectCustomBuildingIds()
    {
        List<int> buildingIds = new List<int>();
        IReadOnlyList<building> buildings = ConfigManager.Instance.Tables.Tbbuilding.DataList;
        if (buildings == null)
        {
            return buildingIds;
        }

        for (int i = 0; i < buildings.Count; i++)
        {
            building config = buildings[i];
            if (config != null && config.IsCustomBuilding)
            {
                buildingIds.Add(config.Id);
            }
        }

        return buildingIds;
    }

    private void RebuildSlots(IReadOnlyList<int> buildingIds)
    {
        ClearSlots();
        if (_slotPrefab == null || _container == null)
        {
            Debug.LogWarning("[PopupBuildingShop] Slot prefab or container is not assigned.");
            return;
        }

        if (buildingIds == null || buildingIds.Count == 0)
        {
            return;
        }

        for (int i = 0; i < buildingIds.Count; i++)
        {
            PopupBuildingListSlot slot = Instantiate(_slotPrefab, _container, false);
            slot.gameObject.SetActive(true);
            slot.Init(buildingIds[i], OnSlotClick);
            _slots.Add(slot);
        }

        OnSlotClick(_slots[0]);
    }

    private void OnSlotClick(PopupBuildingListSlot slot)
    {
        _selectedSlot = slot;
        for (int i = 0; i < _slots.Count; i++)
        {
            PopupBuildingListSlot current = _slots[i];
            if (current != null)
            {
                current.SetSelected(current == slot);
            }
        }
    }

    /// <summary>用当前选中的建筑进入摆放（绑定下方确认按钮 OnClick）。</summary>
    public void OnConfirm()
    {
        if (_selectedSlot == null || _selectedSlot.BuildingId <= 0)
        {
            Debug.Log("[PopupBuildingShop] Confirm, no building selected.");
            return;
        }

        int buildingId = _selectedSlot.BuildingId;
        Close();
        MapSceneManager.Instance.CustomBuildingPlacementSession?.Begin(buildingId);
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
