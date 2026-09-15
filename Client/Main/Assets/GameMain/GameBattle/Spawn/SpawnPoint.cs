using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [SerializeField] private EntityType _entityType = EntityType.Character;
    [SerializeField] private CharacterType _characterType = CharacterType.Player;
    [SerializeField] private InteractableType _interactableType = InteractableType.Block;
    [SerializeField] private int _configId = 1;
    [Tooltip("同阵营出生点排序，列表按此顺序依次分配。")]
    [SerializeField] private int _sortOrder;

    public EntityType EntityType => _entityType;
    public CharacterType CharacterType => _characterType;
    public int SortOrder => _sortOrder;
    public InteractableType InteractableType => _interactableType;
    public int ConfigId => _configId;

    public Vector3 SpawnLogicPosition
    {
        get
        {
            Vector3 renderPos = transform.position;
            return new Vector3(renderPos.x, renderPos.y, 0f);
        }
    }
}
