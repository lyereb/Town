using System;
using Dragon.GameUI;
using Dragon.Library;
using UnityEngine;

namespace Dragon.Logic
{
    /// <summary>
    /// 简易教程：按弹窗资源名打开一次，已读标记经 <see cref="LocalSettingManager"/> 持久化。
    /// </summary>
    public class TutorialManager
    {
        #region Singleton

        private static TutorialManager _instance;

        public static TutorialManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new TutorialManager();
                }

                return _instance;
            }
        }

        #endregion

        private bool _initialized;

        public void Init()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            Debug.Log("TutorialManager Init");
        }

        public void Clear()
        {
            _initialized = false;
            Debug.Log("TutorialManager Clear");
        }

        /// <summary>
        /// 是否已打开过该教程弹窗。
        /// </summary>
        public bool HasShown(string popupName)
        {
            return LocalSettingManager.Instance.HasTutorialShown(popupName);
        }

        /// <summary>
        /// 打开教程弹窗（默认 PopupTutorialSlideData）。已看过则返回 false 且不打开。
        /// </summary>
        /// <returns>true 表示本次发起了打开；false 表示已看过或参数无效。</returns>
        public bool TryOpenTutorial(string popupName, Action<PopupBase> onOpened = null)
        {
            return TryOpenTutorial(popupName, new PopupTutorialSlideData(), onOpened);
        }

        /// <summary>
        /// 打开指定数据类型的教程弹窗。已看过则返回 false 且不打开。
        /// 成功实例化后写入本地设置。
        /// </summary>
        public bool TryOpenTutorial<TData>(string popupName, TData data, Action<PopupBase> onOpened = null)
            where TData : PopupBaseData
        {
            if (string.IsNullOrEmpty(popupName))
            {
                Debug.LogWarning("TutorialManager: popupName 为空，忽略打开");
                onOpened?.Invoke(null);
                return false;
            }

            if (HasShown(popupName))
            {
                onOpened?.Invoke(null);
                return false;
            }

            if (data == null)
            {
                Debug.LogError($"TutorialManager: 打开 {popupName} 失败，data 为空");
                onOpened?.Invoke(null);
                return false;
            }

            PopupManager.Instance.OpenPopup(popupName, data, popup =>
            {
                if (popup != null)
                {
                    LocalSettingManager.Instance.MarkTutorialShown(popupName);
                }

                onOpened?.Invoke(popup);
            });

            return true;
        }

        /// <summary>
        /// 清除指定教程的已读记录（便于调试重看）。
        /// </summary>
        public void ClearShown(string popupName)
        {
            LocalSettingManager.Instance.ClearTutorialShown(popupName);
        }
    }
}
