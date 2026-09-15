using System;
using UnityEngine;

[Serializable]
public class SpriteAnimationClip
{
    public string Name;
    public Sprite[] Frames;
    public float FrameRate = 10f;
    public bool Loop = true;
}
