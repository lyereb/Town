using System;
using Dragon.Library;
using UnityEngine;

namespace Dragon.GameUI
{
    /// <summary>
    /// 正式环境下 Awake 隐藏自身；测试环境保留。
    /// 判定见 <see cref="GameBuildSetting"/>；挂在 Debug 按钮等节点即可。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/Debug Only Object")]
    public sealed class DebugOnlyObject : MonoBehaviour
    {
        /// <summary>聊天口令：匹配时不发消息，正式环境下恢复所有 Debug 节点。</summary>
        public const string UnlockCommand = "/vdebugv";

        private void Awake()
        {
            if (GameBuildSetting.IsProduction)
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 尝试处理 Debug 解锁口令；命中时本地恢复 Debug 节点且不向外发送聊天。
        /// </summary>
        public static bool TryHandleUnlockCommand(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            if (!string.Equals(content.Trim(), UnlockCommand, StringComparison.Ordinal))
            {
                return false;
            }

            if (GameBuildSetting.IsProduction)
            {
                RevealAll();
            }

            return true;
        }

        /// <summary>恢复场景中所有 <see cref="DebugOnlyObject"/> 节点显示。</summary>
        public static void RevealAll()
        {
            DebugOnlyObject[] instances = UnityEngine.Object.FindObjectsOfType<DebugOnlyObject>(true);
            for (int i = 0; i < instances.Length; i++)
            {
                DebugOnlyObject item = instances[i];
                if (item != null)
                {
                    item.gameObject.SetActive(true);
                }
            }

            Debug.Log($"[DebugOnlyObject] Revealed {instances.Length} debug object(s).");
        }
    }
}
