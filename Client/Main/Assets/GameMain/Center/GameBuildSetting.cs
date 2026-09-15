using UnityEngine;
using UnityEngine.Serialization;

namespace Dragon.Library
{
    /// <summary>
    /// 正式 / 测试环境配置（ScriptableObject，放在 Assets/Resources，会打进包）。
    /// 编辑器通过 Tools/Debug 菜单切换；运行时与出包均读此资源。
    /// </summary>
    [CreateAssetMenu(fileName = "GameBuildSetting", menuName = "Game/Build Setting")]
    public class GameBuildSetting : ScriptableObject
    {
        public const string AssetPath = "Assets/Resources/GameBuildSetting.asset";
        public const string ResourcesLoadPath = "GameBuildSetting";

        private const string DefaultProductionApiBaseUrl = "https://api.whackgroup.com";
        private const string DefaultTestApiBaseUrl = "https://api-test.whackgroup.com";

        [Header("Environment")]
        [SerializeField]
        [Tooltip("勾选 = 正式环境（隐藏 Debug UI 等）；不勾 = 测试环境。")]
        private bool _isProduction;

        [SerializeField]
        [Tooltip("正式环境 HTTP API 根地址（不含末尾斜杠）。")]
        private string _productionApiBaseUrl = DefaultProductionApiBaseUrl;

        [FormerlySerializedAs("_apiBaseUrl")]
        [SerializeField]
        [Tooltip("测试环境 HTTP API 根地址（不含末尾斜杠）。")]
        private string _testApiBaseUrl = DefaultTestApiBaseUrl;

        [Header("Logging")]
        [SerializeField]
        [Tooltip("关闭后屏蔽 Debug.Log / LogWarning / LogError 等 Unity 日志。")]
        private bool _enableUnityLog = true;

        private static GameBuildSetting _instance;

        /// <summary>是否按正式环境处理（隐藏 Debug UI 等）。</summary>
        public static bool IsProduction => Get().IsProductionValue;

        /// <summary>是否允许保留 Debug 专用对象 / 入口。</summary>
        public static bool AllowDebugUi => !IsProduction;

        /// <summary>当前环境对应的 HTTP API 根地址（不含末尾斜杠）。</summary>
        public static string ApiBaseUrl => Get().ApiBaseUrlValue;

        /// <summary>是否输出 Unity Debug 日志。</summary>
        public static bool EnableUnityLog => Get().EnableUnityLogValue;

        public bool IsProductionValue => _isProduction;

        public string ApiBaseUrlValue
        {
            get
            {
                string url = _isProduction ? _productionApiBaseUrl : _testApiBaseUrl;
                string fallback = _isProduction ? DefaultProductionApiBaseUrl : DefaultTestApiBaseUrl;
                return string.IsNullOrEmpty(url) ? fallback : url.TrimEnd('/');
            }
        }

        public bool EnableUnityLogValue => _enableUnityLog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnLoad()
        {
            ApplyRuntimeSettings();
        }

        /// <summary>按当前配置应用到运行时（日志开关等）。</summary>
        public static void ApplyRuntimeSettings()
        {
            var setting = Get();
            string env = setting.IsProductionValue ? "Production" : "Test";
            string apiUrl = setting.ApiBaseUrlValue;

            // 进游戏时始终打印当前环境与 API，不受 EnableUnityLog 影响
            Debug.unityLogger.logEnabled = true;
            Debug.Log($"[GameBuildSetting] 当前环境={env}, ApiBaseUrl={apiUrl}");
            Debug.unityLogger.logEnabled = setting.EnableUnityLogValue;
        }

        private static GameBuildSetting Get()
        {
            if (_instance != null)
            {
                return _instance;
            }

            _instance = Resources.Load<GameBuildSetting>(ResourcesLoadPath);

#if UNITY_EDITOR
            if (_instance == null)
            {
                _instance = UnityEditor.AssetDatabase.LoadAssetAtPath<GameBuildSetting>(AssetPath);
            }
#endif

            if (_instance == null)
            {
                _instance = CreateInstance<GameBuildSetting>();
                ApplyDefaultValues(_instance);
            }

            return _instance;
        }

#if UNITY_EDITOR
        /// <summary>编辑器获取或创建会进包的配置资源。</summary>
        public static GameBuildSetting GetOrCreateAsset()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameBuildSetting>(AssetPath);
            if (asset != null)
            {
                _instance = asset;
                return asset;
            }

            EnsureResourcesFolder();
            asset = CreateInstance<GameBuildSetting>();
            ApplyDefaultValues(asset);
            UnityEditor.AssetDatabase.CreateAsset(asset, AssetPath);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
            _instance = asset;
            Debug.Log($"[GameBuildSetting] 已创建配置资源：{AssetPath}");
            return asset;
        }

        public void SetIsProduction(bool isProduction)
        {
            if (_isProduction == isProduction)
            {
                return;
            }

            _isProduction = isProduction;
            SaveAsset();
        }

        public void SetEnableUnityLog(bool enableUnityLog)
        {
            if (_enableUnityLog == enableUnityLog)
            {
                return;
            }

            _enableUnityLog = enableUnityLog;
            SaveAsset();
            ApplyRuntimeSettings();
        }

        private void SaveAsset()
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            _instance = this;
        }

        private static void EnsureResourcesFolder()
        {
            if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                UnityEditor.AssetDatabase.CreateFolder("Assets", "Resources");
            }
        }
#endif

        private static void ApplyDefaultValues(GameBuildSetting setting)
        {
            setting._isProduction = false;
            setting._productionApiBaseUrl = DefaultProductionApiBaseUrl;
            setting._testApiBaseUrl = DefaultTestApiBaseUrl;
            setting._enableUnityLog = true;
        }
    }
}
