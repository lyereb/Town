using System;

namespace Dragon.Library
{
    /// <summary>
    /// H5 页面通过 visualViewport 测量的软键盘高度。
    /// height / layoutHeight 均为同一套 CSS 像素；Unity 侧按比例映射到 Screen 像素。
    /// </summary>
    [Serializable]
    public class MobileKeyboardHeightPayload
    {
        /// <summary>键盘遮挡高度（CSS 像素）。</summary>
        public float height;

        /// <summary>测量时使用的布局高度基准（CSS 像素，通常为锁定的窗口高度）。</summary>
        public float layoutHeight;

        public bool focused;
    }
}
