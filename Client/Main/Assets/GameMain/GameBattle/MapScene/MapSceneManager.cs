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

        public BattleNavGrid BattleNavGrid { get; private set; }

        public AutoMoveController AutoMoveController { get; private set; }

        public NpcAutoMoveService NpcAutoMoveService { get; private set; }

        public Character LocalControlledEntity => BattleSession?.LocalControlledEntity;

        private bool _isEntityLoaded;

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
            Debug.Log("[MapSceneManager] Init");
        }

        public void Clear()
        {
            _isEntityLoaded = false;
            CameraManager?.Clear();
            Lighting2DManager?.Clear();
            Debug.Log("[MapSceneManager] Clear");
        }

        public void Update(float deltaTime)
        {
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

            EntityManager?.Clear();
            CameraManager?.Clear();
            Lighting2DManager?.Clear();
            AutoMoveController?.Clear();
            NpcAutoMoveService?.Clear();

            EntitySpawnner = null;
            EntityManager = null;
            BattleSession = null;
            CameraManager = null;
            Lighting2DManager = null;
            AutoMoveController = null;
            NpcAutoMoveService = null;
            BattleNavGrid = null;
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

            BattleNavGrid = new BattleNavGrid();
            AutoMoveController = new AutoMoveController(BattleNavGrid);
            NpcAutoMoveService = new NpcAutoMoveService(BattleNavGrid);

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

            await UniTask.Yield();

            BattleSession.ResolveLocalControlledEntity();
            if (BattleSession.LocalControlledEntity != null)
            {
                CameraManager.BindFollowTarget(BattleSession.LocalControlledEntity);
            }

            EntitySpawnner.OnFinishSpawn();
            BuildNavigation();
        }

        private void BuildNavigation()
        {
            if (BattleNavGrid == null || EntityManager == null || MapData == null)
            {
                return;
            }

            if (!TryResolveNavigationAgentHalfSize(out float halfWidth, out float halfHeight))
            {
                Debug.LogWarning("[MapSceneManager] BuildNavigation skipped, cannot resolve agent half size.");
                return;
            }

            BattleNavGrid.Build(EntityManager.StaticBlockers, MapData, halfWidth, halfHeight);
        }

        private bool TryResolveNavigationAgentHalfSize(out float halfWidth, out float halfHeight)
        {
            halfWidth = 0f;
            halfHeight = 0f;

            Character referenceCharacter = BattleSession?.LocalControlledEntity;
            if (referenceCharacter?.Data == null)
            {
                IReadOnlyList<Entity> entities = EntityManager.Entities;
                for (int i = 0; i < entities.Count; i++)
                {
                    if (entities[i] is Character character && character.Data != null)
                    {
                        referenceCharacter = character;
                        break;
                    }
                }
            }

            if (referenceCharacter?.Data != null &&
                referenceCharacter.Data.WidthSize > 0f &&
                referenceCharacter.Data.DepthSize > 0f)
            {
                halfWidth = referenceCharacter.Data.WidthSize * 0.5f;
                halfHeight = referenceCharacter.Data.DepthSize * 0.5f;
                return true;
            }

            var playerTable = ConfigManager.Instance?.Tables?.Tbplayer;
            if (playerTable?.DataList == null || playerTable.DataList.Count == 0)
            {
                return false;
            }

            cfg.entity.dragon.player config = playerTable.DataList[0];
            if (config == null || config.Width <= 0f || config.Depth <= 0f)
            {
                return false;
            }

            halfWidth = config.Width * 0.5f;
            halfHeight = config.Depth * 0.5f;
            return true;
        }

        private void RegisterSpawnedCharacters(List<Entity> spawnedEntities)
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
