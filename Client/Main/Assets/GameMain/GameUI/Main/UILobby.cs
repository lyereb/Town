using Dragon.GameUI;
using Dragon.Library;
using Dragon.Logic;
using UnityEngine;

public class UILobbyData : UIBaseData
{
}

public class UILobby : UIBase<UILobbyData>
{
    protected override void Init(UILobbyData data)
    {
    }

    protected override void Show(UILobbyData data)
    {
        Debug.Log("[UILobby] Show");
    }

    public override void Hide()
    {
        Debug.Log("[UILobby] Hide");
    }

    /// <summary>进入战斗（绑定按钮 OnClick）：加载 map_001 并初始化实体。</summary>
    public void OnEnterFight()
    {
        if (GameCenter.StateManager == null || GameCenter.MapSceneManager == null)
        {
            Debug.LogWarning("[UILobby] OnEnterFight ignored, StateManager or MapSceneManager is null.");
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
