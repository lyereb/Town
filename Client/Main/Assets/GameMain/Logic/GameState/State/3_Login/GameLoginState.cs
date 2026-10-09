using Cysharp.Threading.Tasks;
using Dragon.GameInput;
using Dragon.GameUI;
using Dragon.Library;
using UnityEngine;

namespace Dragon.Logic
{
    /// <summary>
    /// 登录状态。本游戏没有大厅，初始化完成后进入这里。
    /// </summary>
    public class GameLoginState : GameStateBase
    {
        #region//变量

        #endregion

        #region//重写父类BaseState的函数
        protected override int OnStateId()
        {
            return (int)GameStateCode.Login;
        }

        protected override string OnStateName()
        {
            return GameStateCode.Login.ToString();
        }

        protected override void OnEnter(object data)
        {
            BeginLogin().Forget();
        }

        /// <summary>
        /// 登录流程。后续在这里与服务器通信并取得进图信息；
        /// 通信完成后，再根据返回信息进入战斗并加载地图。
        /// 目前没有服务器数据，打开登录界面后直接进入战斗。
        /// </summary>
        private async UniTaskVoid BeginLogin()
        {
            await GameUIManager.Instance.OpenMainUI<UILogin, UILoginData>("main_login", new UILoginData());
            EnterFight();
        }

        /// <summary>进入战斗：加载地图并初始化实体。地图与玩家信息后续由服务器下发。</summary>
        private void EnterFight()
        {
            if (GameCenter.StateManager == null || GameCenter.MapSceneManager == null)
            {
                Debug.LogWarning("[GameLoginState] EnterFight ignored, StateManager or MapSceneManager is null.");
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

        protected override void OnExit()
        {
        }

        protected override void OnUpdate(float deltaTime)
        {
            base.OnUpdate(deltaTime);
        }

        protected override bool OnIsCanTransTo(int id)
        {
            return true;
        }
        protected override void OnTimeOut()
        {
        }

        #endregion

    }
}
