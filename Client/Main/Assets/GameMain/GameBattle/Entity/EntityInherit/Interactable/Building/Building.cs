using UnityEngine;
using Dragon.Config;
using Dragon.Logic;
using Dragon.Resource;
using cfg.entity.dragon;
using Cysharp.Threading.Tasks;

public class Building : Interactable
{
    public new BuildingData Data => GetData<BuildingData>();

    private string _stateBeforeChange = "null";
    private SpriteRenderer _skinRenderer;
    private Sprite _builtSprite;
    private int _constructSpriteVersion;

    protected override EntityData CreateEntityData(EntityInitContext context)
    {
        BuildingData data = new BuildingData();
        ApplyEntityData(data, context);
        return data;
    }

    protected override void ApplyInteractableData(InteractableData data, InteractableInitContext context)
    {
        base.ApplyInteractableData(data, context);
        if (data is BuildingData buildingData && context is BuildingInitContext buildingContext)
        {
            ApplyBuildingData(buildingData, buildingContext);
        }
    }

    protected virtual void ApplyBuildingData(BuildingData data, BuildingInitContext context)
    {
        building config = ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Building.ApplyBuildingData fail, id={context.EntityConfigId}");
            return;
        }
        data.Config = config;
        data.SetGridFootprint(
            config.GridX,
            config.GridY,
            DiamondGridSystem.DefaultCellWidth,
            DiamondGridSystem.DefaultCellHeight);
        data.isRigidbody = config.IsRigidBody;
        data.Level = 1;
        data.IsUpgrading = false;
        data.IsConstructing = context.IsConstructing;
        data.ConstructRemainingTime = Mathf.Max(0f, context.ConstructRemainingTime);
        data.ResolveRemainingFromServer = context.ResolveRemainingFromServer;
    }

    protected override string GetSkinPrefabName(EntityInitContext context)
    {
        building config = ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Building.GetSkinPrefabName fail, id={context.EntityConfigId}");
            return null;
        }
        return config.PrefabName;
    }

    protected override InteractableType GetInteractableType()
    {
        return InteractableType.Building;
    }

    protected override bool OnFSMSetup()
    {
        FSM.Register(new BuildingNormalState());
        FSM.Register(new BuildingConstructingState());
        return true;
    }

    protected override bool OnInitAfter()
    {
        if (Data != null && Data.ResolveRemainingFromServer)
        {
            BuildingConstruction.RefreshRemainingAsync(this).Forget();
            return true;
        }

        EnterStateFromData();
        return true;
    }

    protected override void OnStateChangeBefore(EntityStateCode code)
    {
        base.OnStateChangeBefore(code);
        _stateBeforeChange = GetCurrentStateName();
    }

    protected override void OnStateChangeAfter(EntityStateCode code, bool isSuccess)
    {
        base.OnStateChangeAfter(code, isSuccess);
        int buildingId = Data?.Config?.Id ?? 0;
        Debug.Log(
            $"[Building] state {_stateBeforeChange} -> {code}, success={isSuccess}, buildingId={buildingId}");
    }

    public void EnterNormalState()
    {
        ChangeToState(EntityStateCode.BuildingNormal);
    }

    public void EnterConstructingState()
    {
        ChangeToState(EntityStateCode.BuildingConstructing);
    }

    public void BeginUpgrade(float remainingSeconds)
    {
        if (Data == null)
        {
            return;
        }

        Data.IsUpgrading = true;
        Data.ConstructRemainingTime = Mathf.Max(0f, remainingSeconds);
        if (Data.ConstructRemainingTime <= 0f)
        {
            CompleteConstruction();
            return;
        }

        Data.IsConstructing = true;
        EnterConstructingState();
    }

    public void CompleteConstruction()
    {
        if (Data != null)
        {
            if (Data.IsUpgrading)
            {
                Data.IsUpgrading = false;
                int maxLevel = Data.Config != null ? Data.Config.MaxLevel : int.MaxValue;
                if (Data.Level < maxLevel)
                {
                    Data.Level++;
                }

                Debug.Log($"[Building] upgrade complete, id={Data.Config?.Id}, level={Data.Level}");
            }

            Data.IsConstructing = false;
            Data.ConstructRemainingTime = 0f;
        }

        if (!IsCurrentState(EntityStateCode.BuildingNormal))
        {
            EnterNormalState();
        }
    }

    public void RestartConstructTimer()
    {
        if (FSM.GetState((int)EntityStateCode.BuildingConstructing) is BuildingConstructingState state)
        {
            state.Restart(Data != null ? Data.ConstructRemainingTime : 0f);
        }
    }

    public void ShowConstructSprite()
    {
        if (!TryCacheSkinRenderer())
        {
            return;
        }

        string spriteName = Data?.Config?.ConsSpriteName;
        if (string.IsNullOrEmpty(spriteName))
        {
            Debug.LogWarning($"[Building] Construct sprite is empty. id={Data?.Config?.Id}");
            return;
        }

        int version = ++_constructSpriteVersion;
        ResourceManager.Instance.LoadAsync<Sprite>(
            spriteName,
            sprite =>
            {
                if (version != _constructSpriteVersion || sprite == null || _skinRenderer == null
                    || !IsCurrentState(EntityStateCode.BuildingConstructing))
                {
                    return;
                }

                _skinRenderer.sprite = sprite;
            },
            exception =>
            {
                Debug.LogError($"[Building] Load construct sprite failed: {exception.Message}");
            });
    }

    public void RestoreBuiltSprite()
    {
        _constructSpriteVersion++;
        if (_skinRenderer != null && _builtSprite != null)
        {
            _skinRenderer.sprite = _builtSprite;
        }
    }

    private bool TryCacheSkinRenderer()
    {
        if (_skinRenderer != null)
        {
            return true;
        }

        if (Skin == null)
        {
            return false;
        }

        _skinRenderer = Skin.GetComponentInChildren<SpriteRenderer>(true);
        if (_skinRenderer == null)
        {
            Debug.LogWarning("[Building] Skin SpriteRenderer is missing.");
            return false;
        }

        _builtSprite = _skinRenderer.sprite;
        return true;
    }

    private void EnterStateFromData()
    {
        bool constructing = Data != null && Data.IsConstructing && Data.ConstructRemainingTime > 0f;
        if (Data != null && !constructing)
        {
            Data.IsConstructing = false;
            Data.ConstructRemainingTime = 0f;
        }

        ChangeToState(constructing
            ? EntityStateCode.BuildingConstructing
            : EntityStateCode.BuildingNormal);
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
    }

    protected override void OnLateUpdate(float dt)
    {
        base.OnLateUpdate(dt);
    }
}
