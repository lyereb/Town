using Dragon.GameUI;
using Dragon.Library;
using Dragon.Logic;
using UnityEngine;

public class UIFightData : UIBaseData
{
}

public class UIFight : UIBase<UIFightData>
{
    protected override void Init(UIFightData data)
    {
        TouchSwipeMoveInput swipeMoveInput = TouchSwipeMoveInput.Create(transform);
        TouchPinchZoomInput.Create(transform, swipeMoveInput);
    }

    protected override void Show(UIFightData data)
    {
        Debug.Log("[UIFight] Show");
    }

    public override void Hide()
    {
        Debug.Log("[UIFight] Hide");
    }

    /// <summary>返回大厅（绑定按钮 OnClick）。</summary>
    public void OnBackToLobby()
    {
        if (GameCenter.StateManager == null)
        {
            Debug.LogWarning("[UIFight] OnBackToLobby ignored, StateManager is null.");
            return;
        }

        GameCenter.StateManager.ChangeState(GameStateCode.Main);
    }

    /// <summary>切换到全地图镜头（绑定按钮 OnClick）。</summary>
    public void OnSwitchCameraFullMap()
    {
        SetCameraZoomMode(CameraZoomMode.FullMap);
    }

    /// <summary>切换到 2 倍缩放镜头（绑定按钮 OnClick）。</summary>
    public void OnSwitchCameraZoom2x()
    {
        SetCameraZoomMode(CameraZoomMode.Zoom2x);
    }

    private static void SetCameraZoomMode(CameraZoomMode mode)
    {
        CameraManager cameraManager = GameCenter.MapSceneManager?.CameraManager;
        if (cameraManager == null)
        {
            Debug.LogWarning($"[UIFight] SetCameraZoomMode ignored, CameraManager is null. mode={mode}");
            return;
        }

        cameraManager.SetZoomMode(mode);
    }
}
