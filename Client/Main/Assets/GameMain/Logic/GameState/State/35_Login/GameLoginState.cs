using Dragon.GameInput;
using Dragon.GameUI;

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
            InputManager.Instance.SetInputContext(InputManager.InputContextState.Menu);
            _ = GameUIManager.Instance.OpenMainUI<UILogin, UILoginData>("main_login", new UILoginData());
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
