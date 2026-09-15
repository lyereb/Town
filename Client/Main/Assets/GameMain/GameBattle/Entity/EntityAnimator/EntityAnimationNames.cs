public static class EntityAnimationNames
{
    public const string Idle = "idle";
    public const string Move = "move";
    public const string IdleUp = "idle_up";
    public const string MoveUp = "move_up";
    public const string IdleDown = "idle_down";
    public const string MoveDown = "move_down";
    public const string Attack = "attack";
    public const string Death = "death";

    public static string ResolveClipName(string action, EntityFacingView view)
    {
        if (action == Death)
        {
            return action;
        }

        switch (view)
        {
            case EntityFacingView.Up:
                if (action == Idle)
                {
                    return IdleUp;
                }

                if (action == Move)
                {
                    return MoveUp;
                }

                return action + "_up";

            case EntityFacingView.Down:
                if (action == Idle)
                {
                    return IdleDown;
                }

                if (action == Move)
                {
                    return MoveDown;
                }

                return action + "_down";

            default:
                return action;
        }
    }
}
