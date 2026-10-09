using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 聊天室定型文快捷按钮：点击后直接发送子节点 TMP 文本。
/// </summary>
public class UIChatRapidMessageButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _label;

    private UIChatRoom _chatRoom;
    private bool _bound;

    public void Bind(UIChatRoom chatRoom)
    {
        if (_bound)
        {
            return;
        }

        _chatRoom = chatRoom;
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        if (_button == null)
        {
            Debug.LogWarning("[UIChatRapidMessageButton] Button is not assigned.");
            return;
        }

        if (_label == null)
        {
            _label = GetComponentInChildren<TMP_Text>();
        }

        _button.onClick.AddListener(OnClick);
        _bound = true;
    }

    public void Unbind()
    {
        if (!_bound || _button == null)
        {
            _bound = false;
            _chatRoom = null;
            return;
        }

        _button.onClick.RemoveListener(OnClick);
        _bound = false;
        _chatRoom = null;
    }

    private void OnClick()
    {
        if (_label == null)
        {
            _label = GetComponentInChildren<TMP_Text>();
        }

        string content = _label != null ? _label.text.Trim() : string.Empty;
        if (string.IsNullOrWhiteSpace(content))
        {
            Debug.LogWarning("[UIChatRapidMessageButton] TMP label text is empty.");
            return;
        }

        _chatRoom?.SendRapidMessage(content);
    }

    private void OnDestroy()
    {
        Unbind();
    }
}
