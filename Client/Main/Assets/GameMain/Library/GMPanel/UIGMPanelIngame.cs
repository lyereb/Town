using Dragon.Logic;
using UnityEngine;

namespace Dragon.Library
{
    /// <summary>
    /// GM 面板 InGame 页，随 Tab 内容显隐；由 <see cref="GameUI.UITabGroup"/> 控制激活。
    /// </summary>
    public class UIGMPanelIngame : MonoBehaviour
    {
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
                Debug.LogWarning($"[UIGMPanelIngame] SetCameraZoomMode ignored, CameraManager is null. mode={mode}");
                return;
            }

            cameraManager.SetZoomMode(mode);
        }
    }
}
