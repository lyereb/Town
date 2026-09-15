namespace Dragon.Library
{
    /// <summary>
    /// 字符串显示相关工具。
    /// </summary>
    public static class StringUtils
    {
        public const int DefaultPlayerNameMaxHalfWidth = 10;

        /// <summary>
        /// 用户名按半角宽度截断：英文字符计 1，中文等非 ASCII 计 2；
        /// 超过上限保留前 N 半角宽度并追加 ".."。
        /// 展示前会去掉未支持的 Unicode emoji。
        /// </summary>
        public static string FormatPlayerNameForDisplay(
            string userName,
            int maxHalfWidth = DefaultPlayerNameMaxHalfWidth)
        {
            userName = TmpEmojiSanitize.RemoveUnsupported(userName);
            if (string.IsNullOrEmpty(userName) || maxHalfWidth <= 0)
            {
                return userName;
            }

            int width = 0;
            int cutIndex = 0;
            for (int i = 0; i < userName.Length; i++)
            {
                int charWidth = GetHalfWidthLength(userName[i]);
                if (width + charWidth > maxHalfWidth)
                {
                    return userName.Substring(0, cutIndex) + "..";
                }

                width += charWidth;
                cutIndex = i + 1;
            }

            return userName;
        }

        public static int GetHalfWidthLength(char c)
        {
            return c <= 0x7F ? 1 : 2;
        }
    }
}
