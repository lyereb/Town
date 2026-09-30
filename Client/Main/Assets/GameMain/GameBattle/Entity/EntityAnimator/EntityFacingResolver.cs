using UnityEngine;

public readonly struct EntityFacingResult
{
    public EntityFacingView View { get; }
    public bool FlipX { get; }

    public EntityFacingResult(EntityFacingView view, bool flipX)
    {
        View = view;
        FlipX = flipX;
    }
}

public static class EntityFacingResolver
{
    // 上/下各 60°，左/右各 120°。侧向素材朝左，左不翻转，右翻转。
    private const float UpCenterAngle = 90f;
    private const float DownCenterAngle = 270f;
    private const float LeftCenterAngle = 180f;
    private const float UpDownHalfAngle = 30f;
    private const float SideHalfAngle = 60f;

    public static EntityFacingResult Resolve(Vector2 direction)
    {
        float angle = NormalizeAngle(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        if (IsInSector(angle, UpCenterAngle, UpDownHalfAngle))
        {
            return new EntityFacingResult(EntityFacingView.Up, false);
        }

        if (IsInSector(angle, DownCenterAngle, UpDownHalfAngle))
        {
            return new EntityFacingResult(EntityFacingView.Down, false);
        }

        if (IsInSector(angle, LeftCenterAngle, SideHalfAngle))
        {
            return new EntityFacingResult(EntityFacingView.Side, false);
        }

        return new EntityFacingResult(EntityFacingView.Side, true);
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle < 0f)
        {
            angle += 360f;
        }

        return angle;
    }

    private static bool IsInSector(float angle, float center, float halfAngle)
    {
        float min = center - halfAngle;
        float max = center + halfAngle;

        if (min < 0f)
        {
            return angle >= min + 360f || angle < max;
        }

        if (max >= 360f)
        {
            return angle >= min || angle < max - 360f;
        }

        return angle >= min && angle < max;
    }
}
