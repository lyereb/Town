using UnityEngine;

/// <summary>
/// 建造倒计时。只计算本次游戏过程中的剩余时间，不写入存档。
/// </summary>
public class BuildingConstructTimer
{
    public float Remaining { get; private set; }

    public bool IsRunning { get; private set; }

    public void Start(float remaining)
    {
        Remaining = Mathf.Max(0f, remaining);
        IsRunning = Remaining > 0f;
    }

    public void Stop()
    {
        IsRunning = false;
    }

    /// <summary>返回 true 表示剩余时间已经走完。</summary>
    public bool Tick(float dt)
    {
        if (!IsRunning || dt <= 0f)
        {
            return false;
        }

        Remaining = Mathf.Max(0f, Remaining - dt);
        if (Remaining > 0f)
        {
            return false;
        }

        IsRunning = false;
        return true;
    }
}
