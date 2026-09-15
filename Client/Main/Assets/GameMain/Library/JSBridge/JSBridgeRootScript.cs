using UnityEngine;

namespace Dragon.Library
{
    /// <summary>
    /// JSBridge 生命周期挂接，保证 DontDestroyOnLoad。
    /// </summary>
    internal class JSBridgeRootScript : MonoBehaviour
    {
        private const string RootName = "[JSBridge]";
        private static JSBridgeRootScript _instance;
        private static JSBManager _manager;

        internal static void Create(JSBManager manager)
        {
            _manager = manager;
            if (_instance != null)
            {
                return;
            }

            var go = new GameObject(RootName);
            _instance = go.AddComponent<JSBridgeRootScript>();
            DontDestroyOnLoad(go);
            _manager.Init();
        }

        private void OnDestroy()
        {
            _manager?.ClearHandlers();
            _manager = null;
            _instance = null;
        }
    }
}
