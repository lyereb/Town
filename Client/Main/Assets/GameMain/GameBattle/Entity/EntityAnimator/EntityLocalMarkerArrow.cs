using Dragon.Library;
using UnityEngine;

/// <summary>
/// 本机角色标记箭头：直接挂在箭头对象上即可。
/// </summary>
[DisallowMultipleComponent]
public class EntityLocalMarkerArrow : MonoBehaviour
{
    private const float DefaultDisplaySeconds = 5f;

    private UniTaskHelper.Handle _hideHandle = UniTaskHelper.Handle.Empty;

    private void OnDestroy()
    {
        CancelHideTask();
    }

    public void ShowTemporarily(float durationSeconds = DefaultDisplaySeconds)
    {
        CancelHideTask();
        gameObject.SetActive(true);

        if (durationSeconds <= 0f)
        {
            return;
        }

        _hideHandle = UniTaskHelper.Delay(durationSeconds, Hide, this);
    }

    public void Hide()
    {
        CancelHideTask();
        gameObject.SetActive(false);
    }

    private void CancelHideTask()
    {
        if (_hideHandle.IsEmpty || _hideHandle.IsCancelled)
        {
            _hideHandle = UniTaskHelper.Handle.Empty;
            return;
        }

        _hideHandle.Cancel();
        _hideHandle = UniTaskHelper.Handle.Empty;
    }
}
