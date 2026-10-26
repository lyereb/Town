using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Dragon.Config;
using cfg.dragon;
using Cysharp.Threading.Tasks;

namespace Dragon.Logic
{
    /// <summary>
    /// 战场场景 Facade：地图加载、实体生成、相机与光照。
    /// </summary>
    public class MapSceneManager
    {
        #region //静态变量
        protected static MapSceneManager _instance;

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

        public EntitySpawnner EntitySpawnner { get; private set; }

        public EntityManager EntityManager { get; private set; }

        public CameraManager CameraManager { get; private set; }

        public Lighting2DManager Lighting2DManager { get; private set; }

        public BattleSession BattleSession { get; private set; }

        public DiamondGridSystem DiamondGridSystem { get; private set; }

        public CustomBuildingPlacementSession CustomBuildingPlacementSession { get; private set; }

        public IReadOnlyList<HomeAreaHandler> HomeAreaHandlers => _homeAreaHandlers;

        public Character LocalControlledEntity => BattleSession?.LocalControlledEntity;

        private readonly SceneEntityPointer _sceneEntityPointer = new SceneEntityPointer();

        private CustomPlacementAreaView _customPlacementArea;
        private bool _showCustomPlacementArea;

        private bool _isEntityLoaded;

        private readonly List<HomeAreaHandler> _homeAreaHandlers = new List<HomeAreaHandler>();

        private AsyncOperationHandle<SceneInstance> _mapSceneHandle;
        private bool _mapSceneHandleValid;
        private int _pendingLocalNetworkPlayerId;

        public bool IsEntityLoaded => _isEntityLoaded;

        public void ResetEntityLoadState()
        {
            _isEntityLoaded = false;
        }

        public void Init()
        {
            CustomBuildingPlacementSession = new CustomBuildingPlacementSession();
            Debug.Log("[MapSceneManager] Init");
        }

        public void Clear()
        {
            _isEntityLoaded = false;
            CustomBuildingPlacementSession?.Stop();
            _sceneEntityPointer.Cancel();
            CameraManager?.Clear();
            Lighting2DManager?.Clear();
            Debug.Log("[MapSceneManager] Clear");
        }

        public void Update(float deltaTime)
        {
            CustomBuildingPlacementSession?.Tick();
            SyncCustomPlacementArea();
            TickSceneEntityPointer();
            if (!_isEntityLoaded || EntityManager == null)
            {
                return;
            }

            EntityManager.Update(deltaTime);
        }

        public void LateUpdate(float deltaTime)
        {
            if (!_isEntityLoaded)
            {
                return;
            }

            EntityManager?.LateUpdate(deltaTime);
            CameraManager?.LateUpdate(deltaTime);
        }

        public void LoadSceneAndSpawnAsync(
            int sceneId,
            long localNetworkPlayerId,
            LoadSceneMode loadSceneMode = LoadSceneMode.Single)
        {
            LoadSceneAndSpawnInternalAsync(sceneId, localNetworkPlayerId, loadSceneMode).Forget();
        }

        private void TickSceneEntityPointer()
        {
            if (CustomBuildingPlacementSession != null && CustomBuildingPlacementSession.IsActive)
            {
                _sceneEntityPointer.Cancel();
                return;
            }

            _sceneEntityPointer.Tick(DiamondGridSystem);
        }

        public void SetCustomPlacementAreaVisible(bool visible)
        {
            _showCustomPlacementArea = visible;
            _customPlacementArea?.SetVisible(visible);
        }

        public void TryBeginMoveCustomBuilding(Entity entity)
        {
            if (!_showCustomPlacementArea || CustomBuildingPlacementSession == null || CustomBuildingPlacementSession.IsActive)
            {
                return;
            }

            if (entity is not Building building
                || building.IsDead
                || building.Data?.Config == null
                || !building.Data.Config.IsCustomBuilding)
            {
                return;
            }

            CustomBuildingPlacementSession.BeginMove(building);
        }

        private void SyncCustomPlacementArea()
        {
            _customPlacementArea?.SetVisible(_showCustomPlacementArea);
        }

        public bool SetLocalControlledEntity(Character character)
        {
            if (BattleSession == null)
            {
                return false;
            }

            if (!BattleSession.SetLocalControlledEntity(character))
            {
                return false;
            }

            if (character != null)
            {
                CameraManager?.BindFollowTarget(character);
            }

            return true;
        }

        public void QuitMap()
        {
            _isEntityLoaded = false;
            CustomBuildingPlacementSession?.Stop();
            _sceneEntityPointer.Cancel();

            ClearHomeAreaHandlers();
            EntityManager?.Clear();
            CameraManager?.Clear();
            Lighting2DManager?.Clear();
            EntitySpawnner = null;
            EntityManager = null;
            BattleSession = null;
            CameraManager = null;
            Lighting2DManager = null;
            DiamondGridSystem = null;
            _showCustomPlacementArea = false;
            _customPlacementArea = null;
            ClearMapGridRoot();
            MapData = null;

            QuitMapLoadMainMenuAsync().Forget();
        }

        private async UniTaskVoid LoadSceneAndSpawnInternalAsync(
            int sceneId,
            long localNetworkPlayerId,
            LoadSceneMode loadSceneMode)
        {
            if (localNetworkPlayerId > int.MaxValue || localNetworkPlayerId < int.MinValue)
            {
                Debug.LogError(
                    $"[MapSceneManager] LoadSceneAndSpawnAsync fail, localNetworkPlayerId out of range: {localNetworkPlayerId}");
                return;
            }

            _pendingLocalNetworkPlayerId = (int)localNetworkPlayerId;

            map mapConfig = ConfigManager.Instance.Tables.Tbmap.Get(sceneId);
            if (mapConfig == null)
            {
                Debug.LogError($"[MapSceneManager] LoadSceneAndSpawnAsync fail, tbmap missing sceneId={sceneId}");
                return;
            }

            string sceneName = mapConfig.SceneName;
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError($"[MapSceneManager] LoadSceneAndSpawnAsync fail, sceneName empty. sceneId={sceneId}");
                return;
            }

            MapData = new MapData();
            MapData.Initialize(mapConfig);
            _isEntityLoaded = false;

            ReleaseMapSceneHandle();
            AsyncOperationHandle<SceneInstance> handle = Addressables.LoadSceneAsync(sceneName, loadSceneMode);
            _mapSceneHandle = handle;
            _mapSceneHandleValid = true;

            await UniTask.WaitUntil(() => !handle.IsValid() || handle.IsDone);

            if (!handle.IsValid() || handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError(
                    $"[MapSceneManager] LoadSceneAndSpawnAsync fail, scene={sceneName}, " +
                    $"status={handle.Status}, error={handle.OperationException}");
                ReleaseMapSceneHandle();
                return;
            }

            await InitMapManagerAsync();
            await SpawnAllEntitiesAfterSceneLoaded();
        }

        private void SetupMapGridRoot()
        {
            MapGridRoot gridRoot = MapGridRoot.EnsureInScene();
            if (gridRoot == null || DiamondGridSystem == null)
            {
                return;
            }

            gridRoot.BindRuntimeGrid(DiamondGridSystem, MapData);
            gridRoot.ApplyWalkability(DiamondGridSystem);
            _customPlacementArea = CustomPlacementAreaView.Ensure(gridRoot.transform);
            _customPlacementArea.Rebuild(DiamondGridSystem);
            Debug.Log(
                $"[MapSceneManager] Loaded map walkability, blockedCells={gridRoot.GridMapEditor?.WalkabilityData?.BlockedCells.Count ?? 0}");
        }

        private static void ClearMapGridRoot()
        {
            MapGridRoot.DestroyInScene();
        }

        private async UniTask InitMapManagerAsync()
        {
            GameObject spawnRoot = GameObject.Find("SpawnRoot");
            if (spawnRoot == null)
            {
                Debug.LogError("[MapSceneManager] Init fail, GameObject 'SpawnRoot' not found.");
                return;
            }

            BattleSession = new BattleSession();
            BattleSession.Reset(_pendingLocalNetworkPlayerId);

            EntitySpawnner = new EntitySpawnner();
            EntitySpawnner.Initialize(spawnRoot.transform, BattleSession);

            EntityManager = new EntityManager();
            EntityManager.Initialize();

            DiamondGridSystem = new DiamondGridSystem();
            DiamondGridSystem.Init(MapData);
            SetupMapGridRoot();

            await UniTask.Yield();

            CameraManager = new CameraManager();
            CameraManager.Initialize();

            Lighting2DManager = new Lighting2DManager();
            Lighting2DManager.Initialize();
        }

        private async UniTask SpawnAllEntitiesAfterSceneLoaded()
        {
            await SpawnAllEntities();
            _isEntityLoaded = true;
        }

        private async UniTask SpawnAllEntities()
        {
            if (EntitySpawnner == null || EntityManager == null || BattleSession == null)
            {
                Debug.LogError("[MapSceneManager] SpawnAllEntities fail, subsystem not ready.");
                return;
            }

            List<Entity> spawnedEntities = await EntitySpawnner.SpawnAll();
            EntityManager.AddEntities(spawnedEntities);
            RegisterSpawnedCharacters(spawnedEntities);

            await SpawnHomeAreaHandlers();
            SceneObj.ApplyAllBlockedCells(DiamondGridSystem);

            await UniTask.Yield();

            BattleSession.ResolveLocalControlledEntity();
            if (BattleSession.LocalControlledEntity != null)
            {
                CameraManager.BindFollowTarget(BattleSession.LocalControlledEntity);
            }

            EntitySpawnner.OnFinishSpawn();
        }

        private async UniTask SpawnHomeAreaHandlers()
        {
            _homeAreaHandlers.Clear();

            GameObject homeAreaRoot = GameObject.Find(HomeAreaHandler.SceneRootName);
            if (homeAreaRoot == null)
            {
                Debug.LogWarning(
                    $"[MapSceneManager] GameObject '{HomeAreaHandler.SceneRootName}' not found, skip home area spawn.");
                return;
            }

            HomeAreaHandler[] handlers = homeAreaRoot.GetComponentsInChildren<HomeAreaHandler>(true);
            for (int i = 0; i < handlers.Length; i++)
            {
                HomeAreaHandler handler = handlers[i];
                await handler.SpawnAsync();
                handler.ApplyBlockedCells(DiamondGridSystem);
                EntityManager.AddEntities(handler.Entities, handler.transform);
                RegisterSpawnedCharacters(handler.Entities);
                _homeAreaHandlers.Add(handler);
            }
        }

        private void ClearHomeAreaHandlers()
        {
            for (int i = 0; i < _homeAreaHandlers.Count; i++)
            {
                if (_homeAreaHandlers[i] != null)
                {
                    _homeAreaHandlers[i].Clear();
                }
            }

            _homeAreaHandlers.Clear();
            DiamondGridSystem?.ClearHomeAreaBlockedCells();
        }

        private void RegisterSpawnedCharacters(IReadOnlyList<Entity> spawnedEntities)
        {
            for (int i = 0; i < spawnedEntities.Count; i++)
            {
                if (spawnedEntities[i] is Character character)
                {
                    BattleSession.RegisterCharacter(character);
                }
            }
        }

        private void ReleaseMapSceneHandle()
        {
            if (!_mapSceneHandleValid)
            {
                return;
            }

            _mapSceneHandleValid = false;
            if (_mapSceneHandle.IsValid())
            {
                Addressables.Release(_mapSceneHandle);
            }
        }

        private async UniTaskVoid QuitMapLoadMainMenuAsync()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            if (op != null)
            {
                await op.ToUniTask();
            }

            ReleaseMapSceneHandle();
        }
    }
}
