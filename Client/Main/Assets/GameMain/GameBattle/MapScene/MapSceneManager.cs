using UnityEngine;
using UnityEngine.SceneManagement;
using Dragon.Config;
using cfg.dragon;

namespace Dragon.Logic
{
    public class MapSceneManager
    {
        #region //静态变量
        protected static MapSceneManager _instance = null;

        public static MapSceneManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new MapSceneManager();
                }
                return _instance;
            }
        }
        #endregion

        public MapData MapData { get; private set; }

        private bool _isSceneLoaded = false;

        public bool IsSceneLoaded => _isSceneLoaded;

        public void LoadSceneAsync(int mapId, LoadSceneMode loadSceneMode = LoadSceneMode.Single)
        {
            map mapConfig = ConfigManager.Instance.Tables.Tbmap.Get(mapId);
            if (mapConfig == null)
            {
                Debug.LogError($"MapSceneManager.LoadSceneAsync fail, can not find tbmap config by mapId: {mapId}");
                return;
            }

            string sceneName = mapConfig.SceneName;
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError($"MapSceneManager.LoadSceneAsync fail, sceneName is null or empty. mapId: {mapId}");
                return;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, loadSceneMode);
            if (op == null)
            {
                Debug.LogError($"MapSceneManager.LoadSceneAsync fail, can not load scene: {sceneName}");
                return;
            }

            MapData = new MapData();
            MapData.Initialize(mapConfig);
            _isSceneLoaded = false;

            op.completed += _ => { _isSceneLoaded = true; };
        }

        public void Init()
        {
            Debug.Log("MapSceneManager Init");
        }

        public void Clear()
        {
            _isSceneLoaded = false;
            MapData = null;
            Debug.Log("MapSceneManager Clear");
        }

        public void Update(float deltaTime)
        {
            if (!_isSceneLoaded)
            {
                return;
            }
        }

        public void LateUpdate(float deltaTime)
        {
            if (!_isSceneLoaded)
            {
                return;
            }
        }

        public void QuitMap()
        {
            _isSceneLoaded = false;
            MapData = null;
            SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        }
    }
}
