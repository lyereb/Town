using Dragon.Library;
using Dragon.GameUI;
using Dragon.GameInput;

namespace Dragon.Logic
{
    /// <summary>
    /// 场景切换状态
    /// </summary>
    public class GameLoadingState : GameStateBase
    {
        private GameLoadingParam _param;
        private bool _sceneReadyReached;
        private float _postReadyElapsed;

        protected override int OnStateId()
        {
            return (int)GameStateCode.Loading;
        }

        protected override string OnStateName()
        {
            return GameStateCode.Loading.ToString();
        }

        protected override void OnEnter(object data)
        {
            InputManager.Instance.SetInputContext(InputManager.InputContextState.Disabled);
            _param = (GameLoadingParam)data;
            _sceneReadyReached = false;
            _postReadyElapsed = 0f;

            _ = GameUIManager.Instance.OpenMainUI<UILoading, UILoadingData>("main_loading", new UILoadingData() { LoadingText = "加载中..." });

            if (_param.WaitForSceneReady)
            {
                TimeOut = -1;
            }
            else
            {
                TimeOut = _param.LoadingTime;
            }

        }

        protected override void OnExit()
        {
            _sceneReadyReached = false;
            _postReadyElapsed = 0f;
        }

        protected override void OnUpdate(float deltaTime)
        {
            if (!_param.WaitForSceneReady)
            {
                base.OnUpdate(deltaTime);
                return;
            }

            if (!_sceneReadyReached)
            {
                if (!MapSceneManager.Instance.IsEntityLoaded)
                {
                    return;
                }

                _sceneReadyReached = true;
                _postReadyElapsed = 0f;
            }

            _postReadyElapsed += deltaTime;
            if (_postReadyElapsed >= _param.PostReadyDelay)
            {
                ChangeToState(_param.TargetState);
            }

        }

        protected override bool OnIsCanTransTo(int id)
        {
            return true;
        }

        protected override void OnTimeOut()
        {
            ChangeToState(_param.TargetState);
        }
    }
}
