using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class PopupBuildingListData : PopupBaseData
{
    public List<int> buildingIds = new List<int>();
    public Foundation foundation;
}

/// <summary>
/// 建造列表。挂在预制体 popup_buildling_list 根节点上。
/// </summary>
public class PopupBuildingList : PopupBase<PopupBuildingListData>
{
    public const string PopupAddress = "popup_buildling_list";

    [SerializeField] private PopupBuildingListSlot _slotPrefab;
    [SerializeField] private RectTransform _container;

    private readonly List<PopupBuildingListSlot> _slots = new List<PopupBuildingListSlot>();
    private PopupBuildingListSlot _selectedSlot;
    private Foundation _foundation;

    protected override void OnOpen(PopupBuildingListData data)
    {
        RebuildSlots(data != null ? data.buildingIds : null);
        _foundation = data?.foundation;
    }

    protected override void OnClose()
    {
        ClearSlots();
        _foundation = null;
    }

    public void OnConfirm()
    {
        Foundation foundation = _foundation;
        int buildingId = _selectedSlot != null ? _selectedSlot.BuildingId : 0;
        Close();
        if (foundation == null || buildingId <= 0)
        {
            Debug.Log("[PopupBuildingList] Confirm, no building selected.");
            return;
        }

        BuildingConstruction.BuildAsync(foundation, buildingId).Forget();
    }

    private void RebuildSlots(IReadOnlyList<int> buildingIds)
    {
        ClearSlots();
        if (_slotPrefab == null || _container == null)
        {
            Debug.LogWarning("[PopupBuildingList] Slot prefab or container is not assigned.");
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
