using Dragon.Resource;
using Dragon.GameUI;
using Dragon.GameInput;
using Dragon.Library;

namespace Dragon.Logic
{
    /// <summary>
    /// 主界面状态
    /// </summary>
    public class GameMainState : GameStateBase
    {

        #region//变量

        #endregion

        #region//重写父类BaseState的函数
        protected override int OnStateId()
        {
            return (int)GameStateCode.Main;
        }

        protected override string OnStateName()
        {
            return GameStateCode.Main.ToString();
        }

        protected override void OnEnter(object data)
        {
            InputManager.Instance.SetInputContext(InputManager.InputContextState.Menu);
            // 大厅可见后再后台预加载；断线重连跳过 Main，因此不会走这里。
            GameCenter.ResourcePreloadService?.EnsureBootstrapPreloadStarted();
            _ = GameUIManager.Instance.OpenMainUI<UILobby, UILobbyData>("main_lobby", new UILobbyData());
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
