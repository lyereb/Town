using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PositionData
{
    #region 位置
    /// <summary>逻辑位置，与渲染根节点一致；占格按 footprint 几何中心计算。</summary>
    public float X { get; private set; }
    public float Y { get; private set; }
    public float Z { get; private set; }

    public Vector3 LogicPosition => new Vector3(X, Y, Z);
    #endregion

    public PositionData()
    {
        SetLogicPosition(0f, 0f, 0f);
    }

    public void SetLogicPosition(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public void SetLogicPosition(Vector3 logicPosition)
    {
        SetLogicPosition(logicPosition.x, logicPosition.y, logicPosition.z);
    }

    public Vector3 GetRenderPosition()
    {
        return new Vector3(X, Y, 0f);
    }
}
