using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Dragon.Library
{
    /// <summary>
    /// GM 面板 Server 页，随 Tab 内容显隐；由 <see cref="GameUI.UITabGroup"/> 控制激活。
    /// </summary>
    public class UIGMPanelServer : MonoBehaviour
    {
        private const string JsbTestEvent = "test";

        private Action<JSBMessage> _jsbTestMessageHandler;

        private void OnEnable()
        {
            RegisterJsbDebugListener();
        }

        private void OnDisable()
        {
            UnregisterJsbDebugListener();
        }

        public void OnJsbMessageTest()
        {
            var fakeCoord = new Dictionary<string, object>
            {
                ["playerId"] = 1001,
                ["x"] = 12.34f,
                ["y"] = 56.78f,
                ["seq"] = 1,
                ["t"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            JSBManager.Instance.SendMessage(JsbTestEvent, fakeCoord);
            Debug.Log($"[Send] event: {JsbTestEvent}\ndata: {JsonConvert.SerializeObject(fakeCoord)}");
        }

        private void RegisterJsbDebugListener()
        {
            if (_jsbTestMessageHandler != null)
            {
                return;
            }

            _jsbTestMessageHandler = OnTestJsbMessage;
            JSBManager.Instance.RegisterMessageHandler(JsbTestEvent, _jsbTestMessageHandler);
        }

        private void UnregisterJsbDebugListener()
        {
            if (_jsbTestMessageHandler == null)
            {
                return;
            }

            JSBManager.Instance.UnregisterMessageHandler(JsbTestEvent);
            _jsbTestMessageHandler = null;
        }

        private void OnTestJsbMessage(JSBMessage message)
        {
            if (message == null)
            {
                return;
            }

            Debug.Log($"[Recv] event: {message.Event}\ndata: {message.Data}");
        }
    }
}
