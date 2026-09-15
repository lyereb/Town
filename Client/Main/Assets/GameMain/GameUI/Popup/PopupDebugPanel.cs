using System;
using System.Collections.Generic;
using Dragon.GameUI;
using Dragon.Library;
using Dragon.Localization;
using Newtonsoft.Json;
using UnityEngine;

public class PopupDebugPanelData : PopupBaseData
{
}

public class PopupDebugPanel : PopupBase<PopupDebugPanelData>
{
    private const string JsbTestEvent = "test";
    private Action<JSBMessage> _jsbTestMessageHandler;

    protected override void OnOpen(PopupDebugPanelData data)
    {
        RegisterJsbDebugListener();
    }

    protected override void OnClose()
    {
        UnregisterJsbDebugListener();
    }

    public void OnOpenDebugLogPopup()
    {
        GameCenter.DebugLogManager.OpenPopup();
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


    public void OnToggleLanguage()
    {
        LocalSettingManager settings = GameCenter.LocalSettingManager;
        LanguageType nextLanguage = settings.Language == LanguageType.English
            ? LanguageType.SimplifiedChinese
            : LanguageType.English;
        settings.SetLanguage(nextLanguage);
        Debug.Log($"[Debug] Language switched to {nextLanguage}");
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
