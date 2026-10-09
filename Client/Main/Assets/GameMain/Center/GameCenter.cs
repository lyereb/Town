using UnityEngine;
using Dragon.Logic;
using Dragon.Resource;
using Dragon.Config;
using Dragon.GameInput;
using Dragon.GameUI;
using Dragon.Audio;
using Dragon.Localization;
using Cysharp.Threading.Tasks;

namespace Dragon.Library
{
    public class GameCenter : MonoBehaviour
    {
        #region//私有变量
        private static bool _isInitialized = false;
        public static bool IsInitialized { get { return _isInitialized; } }
        #endregion

        #region//游戏中内核逻辑管理器
        public static ResourceManager ResourceManager = null;
        public static ResourcePreloadService ResourcePreloadService = null;
        public static ConfigManager ConfigManager = null;
        public static GameStateManager StateManager = null;
        public static EventManager EventManager = null;
        public static InputManager InputManager = null;
        public static GameUIManager GameUIManager = null;
        public static PopupManager PopupManager = null;
        public static ToastManager ToastManager = null;
        public static DanmakuManager DanmakuManager = null;
        public static UIQueueManager UIQueueManager = null;
        public static JSBManager JSBManager = null;
        public static UserSessionManager UserSessionManager = null;
        public static GMPanelManager GMPanelManager = null;
        public static HttpService GameHttpService = null;
        #endregion

        #region //游戏逻辑管理器
        public static LocalManager LocalManager = null;
        public static LocalSettingManager LocalSettingManager = null;
        public static AudioManager AudioManager = null;
        public static MapSceneManager MapSceneManager = null;
        public static TutorialManager TutorialManager = null;
        public static ChatRoomManager ChatRoomManager = null;
        #endregion

        #region //初始化以及卸载处理
        public static void CreateSystem()
        {
            Application.targetFrameRate = 30;
            NewCoreSystem();
            NewLogicSystem();
            Debug.Log("GameCenter Create Finished!!");
        }

        public static void Initialize()
        {
            _isInitialized = false;
            InitializeAsync().Forget();
        }

        public static void Uninitialize()
        {
            ResetGameSpeedRate();
            LogicUninitialize();
            CoreUninitialize();
            Debug.Log("GameCenter Uninitialize Finished!!");
        }

        public static void ResetLogicSystem()
        {
            LogicUninitialize();
            NewLogicSystem();
            LogicInitialize();
        }
        #endregion

        #region 游戏速度
        public static void SetPause(bool isPause)
        {
        }

        public static bool IsPaused()
        {
            return false;
        }

        public static void SetGameSpeedRate(float speed)
        {
            TimeUtils.SetGameSpeedRate(speed);
        }

        public static void ResetGameSpeedRate()
        {
            TimeUtils.SetGameSpeedRate(1f);
        }
        #endregion

        #region//心跳处理
        public static void Update(float deltaTime)
        {
            if (!_isInitialized) return;
            StateManager.Update(deltaTime);
            MapSceneManager.Update(deltaTime);
        }

        public static void LateUpdate(float deltaTime)
        {
            if (!_isInitialized) return;
            MapSceneManager.LateUpdate(deltaTime);
        }

        public static void FixedUpdate(float deltaTime)
        {
            if (!_isInitialized) return;
        }
        #endregion

        #region//应用程序退出操作
        public static void ApplicationQuit()
        {
            Uninitialize();
            _isInitialized = false;
        }
        #endregion

        #region//私有函数处理

        #region//Core系统的方法
        private static void NewCoreSystem()
        {
            StateManager = new GameStateManager();
            EventManager = EventManager.Instance;
            InputManager = InputManager.Instance;
            ResourceManager = ResourceManager.Instance;
            ResourcePreloadService = ResourcePreloadService.Instance;
            ConfigManager = ConfigManager.Instance;
            GameUIManager = GameUIManager.Instance;
            PopupManager = PopupManager.Instance;
            ToastManager = ToastManager.Instance;
            DanmakuManager = DanmakuManager.Instance;
            UIQueueManager = UIQueueManager.Instance;
            UserSessionManager = UserSessionManager.Instance;
            UserSessionManager.Init();
            JSBManager.Instance.Init();
            JSBManager.Instance.RegisterGlobalHandlers();
            JSBManager = JSBManager.Instance;
            GMPanelManager = GMPanelManager.Instance;
            GMPanelManager.Init();
            GameHttpService = HttpService.Instance;
            GameHttpService.Init();

            Debug.Log("NewCoreSystem Finished!!");
        }

        private static async UniTaskVoid InitializeAsync()
        {
            Debug.Log("GameCenter Start CoreInitialize!");
            await UniTask.Yield();

            StateManager.Initialize();
            ResourceManager.Initialize();
            InputManager.Init();

            Debug.Log("启动资源准备完成");

            Debug.Log("开始预加载配置资源...");
            ConfigManager.OnLoadProgress = null;
            await ConfigManager.Init();
            Debug.Log("游戏配置加载完成");

            Debug.Log("开始加载用户数据");
            Debug.Log("用户数据加载完成");

            await UniTask.Yield();

            LogicInitialize();
            _isInitialized = true;
            ResetGameSpeedRate();
            StateManager.ChangeState(GameStateCode.Init);
            Debug.Log("GameCenter End CoreInitialize!");
        }

        private static void CoreUninitialize()
        {
            StateManager.Uninitialize();
            EventManager.ClearAllEvent();
            InputManager.Shutdown();
            ResourceManager.ClearAll();
            UserSessionManager?.Clear();
            JSBManager.ClearHandlers();
            GameHttpService?.ClearApiToken();
            GMPanelManager?.Shutdown();
            GMPanelManager = null;
        }
        #endregion

        #region //游戏逻辑的处理
        private static void NewLogicSystem()
        {
            LocalManager = LocalManager.Instance;
            LocalSettingManager = LocalSettingManager.Instance;
            AudioManager = AudioManager.Instance;
            MapSceneManager = MapSceneManager.Instance;
            TutorialManager = TutorialManager.Instance;
            ChatRoomManager = ChatRoomManager.Instance;
            Debug.Log("NeLogicSystem Finished!!");
        }

        private static void LogicInitialize()
        {
            Debug.Log("GameCenter Start LogicInitialize!");
            LocalManager.Init();
            AudioManager.Init();
            LocalSettingManager.Init();
            MapSceneManager.Init();
            TutorialManager.Init();
            ChatRoomManager.Init();
            Debug.Log("GameCenter End LogicInitialize!");
        }

        /// <summary>
        /// 强制进入 Main 状态。
        /// </summary>
        public static void ForceEnterMainState()
        {
            if (!IsInitialized || StateManager == null)
            {
                Debug.LogWarning("[GameCenter] ForceEnterMainState ignored, game is not initialized.");
                return;
            }

            StateManager.ChangeState(GameStateCode.Main);
        }

        public static void OnBackgroundEnter()
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("[GameCenter] OnBackgroundEnter ignored, not initialized.");
                return;
            }

            Debug.Log("[GameCenter] OnBackgroundEnter");
            AudioManager?.SetBackgroundMuted(true);
            CloseBackgroundSensitivePopupsIfOpen();
        }

        private static void CloseBackgroundSensitivePopupsIfOpen()
        {
            if (PopupManager == null)
            {
                return;
            }

            ClosePopupIfOpen(PopupBigTimer.PopupAddress);
        }

        private static void ClosePopupIfOpen(string popupAddress)
        {
            if (PopupManager.TryGetOpenedPopup(popupAddress, out PopupBase popup) && popup != null)
            {
                popup.Close();
            }
        }

        public static void OnForegroundResume()
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("[GameCenter] OnForegroundResume ignored, not initialized.");
                return;
            }

            Debug.Log("[GameCenter] OnForegroundResume");
            AudioManager?.SetBackgroundMuted(false);
        }

        private static void LogicUninitialize()
        {
            ChatRoomManager.Clear();
            AudioManager.Shutdown();
            LocalSettingManager.Clear();
            MapSceneManager.Clear();
            TutorialManager.Clear();
        }
        #endregion

        #endregion
    }
}
