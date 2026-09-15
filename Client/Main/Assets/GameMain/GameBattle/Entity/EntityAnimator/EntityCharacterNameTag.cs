using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class EntityCharacterNameTag : MonoBehaviour
{
    private static readonly Color LocalSelfColor = new Color(0.22f, 1f, 0f, 1f);
    private static readonly Color CivilianColor = new Color(0.55f, 0.85f, 1f, 1f);
    private static readonly Color NpcColor = new Color(1f, 0.85f, 0.35f, 1f);
    private static readonly Color DeadColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    [SerializeField] private TextMeshPro _text;

    private void Awake()
    {
        if (_text == null)
        {
            _text = GetComponentInChildren<TextMeshPro>(true);
        }
    }

    public void SetName(string name)
    {
        if (_text == null)
        {
            return;
        }

        bool hasName = !string.IsNullOrEmpty(name);
        _text.text = hasName ? name : string.Empty;
        gameObject.SetActive(hasName);
    }

    public void SetColor(Color color)
    {
        if (_text == null)
        {
            return;
        }

        _text.color = color;
    }

    public static Color ResolveColor(Character character)
    {
        if (character == null)
        {
            return Color.white;
        }

        if (character.IsDead && character.CharacterType == CharacterType.Player)
        {
            return DeadColor;
        }

        if (character.Authority == ControlAuthority.LocalHuman)
        {
            return LocalSelfColor;
        }

        return character.CharacterType switch
        {
            CharacterType.Player => CivilianColor,
            CharacterType.Npc => NpcColor,
            _ => Color.white,
        };
    }

    public void SetVisible(bool visible)
    {
        if (_text == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(visible && !string.IsNullOrEmpty(_text.text));
    }
}
