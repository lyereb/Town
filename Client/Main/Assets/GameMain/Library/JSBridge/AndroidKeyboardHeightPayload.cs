using System;

namespace Dragon.Library
{
    /// <summary>
    /// Android 原生通过 onKeyboardHeightChanged 推送的软键盘高度。
    /// height 为与 Unity Screen 像素同系的键盘遮挡高度。
    /// </summary>
    [Serializable]
    public class AndroidKeyboardHeightPayload
    {
        public float height;

        public bool isOpen;

        public int orientation;
    }
}
