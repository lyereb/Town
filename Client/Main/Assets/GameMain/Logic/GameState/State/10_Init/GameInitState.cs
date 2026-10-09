using Dragon.Library;

namespace Dragon.Logic
{
    public class GameInitState : GameStateBase
    {
        protected override int OnStateId()
        {
            return (int)GameStateCode.Init;
        }

        protected override string OnStateName()
        {
            return GameStateCode.Init.ToString();
        }

        protected override void OnEnter(object data)
        {
            ChangeToState(GameStateCode.Login);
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
    }
}
