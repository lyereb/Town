using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class PopupConfirmData : PopupBaseData
{
    public Action onConfirm;
    public string title;
    public string content;
}

public class PopupConfirm : PopupBase<PopupConfirmData>
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI contentText;
    private PopupConfirmData _data;
    
    protected override void OnOpen(PopupConfirmData data)
    {
        _data = data;
        titleText.text = data.title;
        contentText.text = data.content;
    }

    public void OnConfirm()
    {
        _data.onConfirm?.Invoke();
        Close();
    }
}