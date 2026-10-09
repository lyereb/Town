using Cysharp.Threading.Tasks;
using Dragon.GameUI;
using Dragon.Library;
using Dragon.Logic;
using UnityEngine;

public class UILoginData : UIBaseData
{
}

public class UILogin : UIBase<UILoginData>
{
    protected override void Init(UILoginData data)
    {
    }

    protected override void Show(UILoginData data)
    {
        Debug.Log("[UILogin] Show");
        BeginLogin().Forget();
    }

    public override void Hide()
    {
        Debug.Log("[UILogin] Hide");
    }

    /// <summary>
    /// 进入登录界面后的流程。后续在这里与服务器通信并取得进图信息；
    /// 通信完成后，再根据返回信息进入战斗并加载地图。
    /// 目前没有服务器数据，直接进入战斗。
    /// </summary>
    private async UniTaskVoid BeginLogin()
    {
        await UniTask.Yield();
        OnEnterFight();
    }

    /// <summary>进入战斗：加载地图并初始化实体。地图与玩家信息后续由服务器下发。</summary>
    public void OnEnterFight()
    {
        if (GameCenter.StateManager == null || GameCenter.MapSceneManager == null)
        {
            Debug.LogWarning("[UILogin] OnEnterFight ignored, StateManager or MapSceneManager is null.");
            return;
        }

        const int mapSceneId = 1;
        const long localNetworkPlayerId = 1;

        GameCenter.MapSceneManager.ResetEntityLoadState();
        GameCenter.MapSceneManager.LoadSceneAndSpawnAsync(mapSceneId, localNetworkPlayerId);
        GameCenter.StateManager.ChangeState(GameStateCode.Loading, new GameLoadingParam
        {
            TargetState = GameStateCode.Fight,
            WaitForSceneReady = true,
            PostReadyDelay = 0.3f,
        });
    }
}
