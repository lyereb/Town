# Galaxy Client — Agent 指南

Unity 2022.3 LTS 客户端（WebGL 为主）。本文档为 AI Agent 的固定上下文，修改代码前请先阅读。

更细的视角可见性、镜头与交互门控表见 [`../../README.md`](../../README.md)。

---

## 项目概览

- **路径**：`Client/Main`（Unity 工程根目录）
- **Unity 版本**：2022.3.62f3c1
- **渲染**：URP 14.0.12
- **玩法**：社交推理 / 躲猫猫对局（3 天 × 白天/夜晚/结算），**服务端权威驱动**
- **客户端职责**：表现、输入校验、动作上报；不自行判定胜负或推进阶段
- **程序集**：无 asmdef，全部编译进 `Assembly-CSharp`

---

## 启动与入口

```
Boot.unity
  → GameCenterScript（[GameMain] DontDestroyOnLoad）
  → GameCenter.CreateSystem() / Initialize()
  → 加载 MainMenu
  → Init（UIInit）
  → LobbyManager 拉取房间信息 → InitialRoomInfoReady
  → Main（UILobby）
  → 服务端 game_start → BattleMatchManager
  → Loading（UILoading，等待实体加载）
  → Fight（UIFight）
```

| 文件 | 职责 |
|------|------|
| `Assets/GameMain/Center/GameCenterScript.cs` | MonoBehaviour 入口：Create/Initialize、Update/LateUpdate、前后台、Native pause |
| `Assets/GameMain/Center/GameCenter.cs` | Service Locator：创建 Core/Logic、生命周期、心跳转发 |
| `Assets/Scene/Boot.unity` | 编辑器 Play 强制启动场景 |

断线重连若已在对局中，会跳过 Main，直接 Loading → Fight。`Update` / `PreLoad` / `Login` 状态已注册但当前流程未使用。

---

## 代码目录（`Assets/GameMain/`）

| 目录 | 职责 |
|------|------|
| `Center/` | 游戏入口与全局调度 |
| `Global/` | 全局常量（`GlobalDefine`、战斗任务文案） |
| `Library/` | 底层框架：FSM、Event、Resource、Http、JSBridge、Config、Localization、Pool、Time |
| `Logic/` | 业务逻辑：GameState、GameProcess、Lobby、Battle、Input、Audio、Chat、Tutorial |
| `GameBattle/` | 战场运行时：Entity、MapScene、Network、View、Spawn、BattleData |
| `GameUI/` | UI：Main / Popup / Toast / Chat / Danmaku / UIBase |
| `GameConfig/` | **Luban 自动生成**，勿手改 |
| `GameData/` | 用户数据与存档（当前未挂到 GameCenter） |

---

## 框架架构

### 分层总览

```
宿主 App / WebGL JSBridge
        │ 推送
        ▼
   JSBManager  ◄──── HTTP（HttpService）上报动作
        │
   GameCenter（Service Locator）
   ├── Core：Resource / Config / Event / UI / Http / JSB / Input / Session
   └── Logic：Lobby / BattleMatch / GameProcess / MapScene / Chat / Tutorial / Audio
        │
        ├── GameStateManager     宏观：Init → Main → Loading → Fight
        ├── GameProcessManager   单局：Preparing → Day/Night/Settlement × 3
        └── MapSceneManager      战场 Facade（实体 / 场景物件 / 相机 / 同步 / 道具）
                 │
                 ├── Entity（FSM：Idle / Move / Hidden / Attack / Death / …）
                 ├── SceneObj（Room / Bed / Gate / Supply / EnemySupply / Coin / Destroyable）
                 └── EventManager → GameUI（UIFight / Popup / Toast / Danmaku）
```

### GameCenter — Service Locator

所有系统通过 `GameCenter.XxxManager` 静态访问，不使用 DI 容器。

**Core（`NewCoreSystem`）**

| 成员 | 职责 |
|------|------|
| `StateManager` | 宏观游戏 FSM |
| `EventManager` | 整型事件 ID 的进程内 pub/sub |
| `InputManager` | 输入上下文：Disabled / Menu / Battle |
| `ResourceManager` / `ResourcePreloadService` | Addressables 加载与大厅后台预加载 |
| `ConfigManager` | Luban 表（`Tables`） |
| `GameUIManager` / `PopupManager` / `ToastManager` / `DanmakuManager` / `UIQueueManager` | 主界面、弹窗、Toast、弹幕、顺序队列 |
| `UserSessionManager` | 登录会话（与对局数据分离） |
| `JSBManager` | WebGL / Native 桥 |
| `DebugLogManager` | 调试日志 |
| `GameHttpService` | HTTP 上报 |

**Logic（`NewLogicSystem`）**

| 成员 | 职责 |
|------|------|
| `LocalManager` / `LocalSettingManager` | 本地化、本地偏好（语言/音量） |
| `AudioManager` | BGM / 环境音 / SFX |
| `MapSceneManager` | 战场子系统聚合 |
| `GameProcessManager` | 单局阶段 |
| `GameLobbyManager` | 大厅、开局、夜魔指定、重连 |
| `GameBattleMatchManager` | 对局 roster、房间、道具箱、cast_count、本机视角 |
| `ChatRoomManager` | 大厅/战斗聊天与表情 |
| `TutorialManager` | 教程 |

`PoolManager`、`GameDataManager`、`GameSaveManager` 代码仍在，但未接入 GameCenter。

心跳：`GameCenter.Update` 驱动 `StateManager` 与 `MapSceneManager`；`LateUpdate` 只转发给战场。

### 三层状态机

1. **宏观游戏状态**（`GameStateManager`）

   `Init → Main → Loading → Fight`（`Update` / `PreLoad` / `Login` 空壳，保留未用）

   | 状态 | UI | 输入 | 说明 |
   |------|-----|------|------|
   | Init | `main_init` | Disabled | 等房间信息；调试可强制进 Main |
   | Main | `main_lobby` | Menu | 大厅；进入后后台预加载 |
   | Loading | `main_loading` | Disabled | 等 `MapSceneManager.IsEntityLoaded` |
   | Fight | `main_fight` | Battle | 战斗 HUD |

2. **单局进程阶段**（`GameProcessManager`）

   实体生成完毕后本地进入 `Preparing`，之后由服务端 `game_stage_change`（`index` 1~9）驱动：

   ```
   Preparing → Day1 → Night1 → Settlement1
            → Day2 → Night2 → Settlement2
            → Day3 → Night3 → Settlement3
   ```

   阶段切换时 `GameProcessBattleHandler` 停移动、刷可见性、开关门；昼夜 Banner、结算弹窗、教程由各自 Controller 监听阶段进入。

3. **实体状态**（`Entity : FSMHostBase<EntityStateCode>`）

   `Birth / Idle / Move / Run / Jump / Hidden / SmokeCast / BlinkCast / Attack / Death`

   角色继承：`Entity` → `Character` → `Player` / `Enemy` / `Ghost`。输入由 `IInputProvider`（Local / Network / AI / Empty）驱动 `EntityMovementController`。

### 战场聚合 — MapSceneManager

路径：`GameBattle/MapScene/MapSceneManager.cs`（namespace 仍为 `Dragon.Logic`）。

| 子系统 | 职责 |
|--------|------|
| `BattleSession` | 本局实体与本机操控角色 |
| `EntitySpawnner` / `EntityManager` | 生成与管理实体 |
| `SceneObjManager` | 房间、床、门、平民空投、夜魔补给、金币、可破坏物 |
| `CameraManager` | FullMap / Zoom2x |
| `Lighting2DManager` | 昼夜光照 |
| `BattleNetworkSyncManager` | 坐标同步（本机 0.5s 上传，远端插值） |
| `BattlePlayerActionManager` | 动作 HTTP 上报 + JSBridge 应用 |
| `BattleNavGrid` / `AutoMoveController` / `NpcAutoMoveService` | 寻路与 NPC 移动 |
| `BattleNpcAutoHideController` / `BattleNpcBedReservationManager` | NPC 白天自动藏床 |
| `BattlePlayerViewVisibility` | Player 可见性、藏床表现 |
| `BattlePlayerDeathCleanup` | 死亡后尸体保留、观战、傀儡弹窗 |
| `BattleGhostSupportController` | 傀儡阵营选择 |
| `BattleDayBannerController` | 昼夜 Banner；**夜晚 Banner 播完才开门** |
| `BattleSettlementPopupController` | 日/最终结算 |
| `BattleTutorialPopupController` | Preparing 角色教程 |
| `BattlePlayerEmoteController` | 表情 |
| `BattleBoostManager` | 对局道具（每人最多 1 个） |
| `BattleCoinPickupController` | 金币近距拾取 |
| `BattleProximityInteractController` | 近距交互按钮（床/空投/夜魔补给/破坏物/门） |
| `BattlePlayerCoinDisplayController` | 头顶金币显示 |

### 通信

**JSBridge（宿主 → 客户端推送）**

| event | 用途 |
|-------|------|
| `game_room_apply` / `game_room_unapply` / `game_room_lock` | 加入/取消/锁房 |
| `game_start` | 开局（players、room_info、mapId、`chests`、`demon_chests` 等） |
| `game_stage_change` | 阶段切换（`index` 1~9 + `duration` 秒） |
| `game_data_sync` | 玩家动作广播 |
| `player_coord` | 坐标同步 |
| `game_chat_message` / `game_chat_emoji` | 聊天 / 表情 |
| `scene_obj_destroy` | 夜魔破坏场景物件（不耗击打次数） |
| `scene_obj_gate_strike` | 夜魔攻击大门（不耗击打次数） |
| `open_chest` / `open_coin_chest` | 平民空投 / 夜魔补给 / 金币点 |
| `use_item` | 使用道具 |

**HTTP（客户端 → 服务端）**

- `POST /games/player/active`：`enter_room`、`exit_room`、`sit_down`、`stand_up`、`reconnoitre`、`strike`、`support`、`location`、`open_chest`、`open_coin_chest`、`use_item`
- 大厅房间/开局请求走 `LobbyManager`

**动作同步模式**：本机操作 → HTTP 上报 → 服务端广播 → JSBridge → `BattlePlayerActionManager` 应用到远端实体。

**IL2CPP / WebGL 反序列化（必读）**

WebGL 开启 Managed Stripping（Medium）时，`JsonConvert.DeserializeObject` 用到的类型会被裁掉，导致 JSBridge / HTTP 收包反序列化失败且**运行时无明确报错**。

新增以下任一类时，**必须同步**在 [`Assets/GameMain/link.xml`](Assets/GameMain/link.xml) 增加 `<type fullname="..." preserve="all" />`：

- JSBridge 推送 / 广播的 payload 类（如 `*JsbPayload`、`*ServerMessage`）
- JSBridge 信封内嵌套的 JSON DTO（如 `GameStartMessage`、`BattlePlayerInfo` 及其子字段类型）
- HTTP 响应 `data` 字段的 JSON DTO（如 `*ResponseData`）

注意：**根类型及其所有嵌套类型都要保留**；新增 payload 若引用新的子 DTO，子类型也要一并写入。参考 link.xml 内现有 `JSBridge payload` / `HTTP JSON DTO` 注释分区，按命名空间 `fullname` 追加，勿漏改。


- 主界面：`UIBase<TData>` + `GameUIManager.OpenMainUI<T, TData>(address, data)`
- 弹窗：`PopupManager`；需排队时走 `UIQueueManager`
- Toast / 弹幕：`ToastManager` / `DanmakuManager`
- **Logic 与 UI 禁止 `event Action` 直连**，统一 `EventManager`（事件 ID 在 `EventConstDefine.cs`）。例外：`LobbyManager.InitialRoomInfoReady` 供 GameCenter 进大厅。
- UI 在 `Init` / `OnDestroy` 中 `Register` / `UnRegister`

主界面：`main_init` / `main_lobby` / `main_loading` / `main_fight`。  
常用弹窗：昼夜 Banner、日结算 / 最终结算、傀儡选择、教程、确认框、道具获得、调试面板。

### 输入

`InputManager` 按宏观状态切换上下文：

- `Menu`：大厅（`MenuInput`）
- `Battle`：战斗（`BattleInput` → `BattleSceneInteractor` 分发点击；近距交互由 `BattleProximityInteractController` + HUD 按钮）
- `Disabled`：Init / Loading

场景点击优先消费角色击打，再消费 Room/Bed 等，避免夜晚无效点击被缓存到白天触发寻路。

### 异步

使用 **UniTask**（`Cysharp.Threading.Tasks`）。配置/资源加载用 `async UniTask`，必要时 `.ToCoroutine()` 桥接 IEnumerator。时间缩放用 `TimeUtils.SetGameSpeedRate()`。

---

## 玩法概要

Galaxy 是多人躲猫猫对抗：共 3 天（白天藏、夜晚猎、每夜结算），阶段推进、胜负、身份变更均由服务端驱动。有两种对局模式（`BattleGameMode`：`1`=经典，`2`=幸存者）：

| 模式 | 概要 |
|------|------|
| **经典** | 6/10/15/20 人；平民 vs **真人夜魔**；可产生傀儡；含道具与 PvP 击打 |
| **幸存者** | **全员平民 PvE**；**NPC 夜魔**；**平民空投**（含 1003/1004 专属）；胜需**活过 3 夜并带出金币** |

模式数据：`LobbyManager.CurrentGameMode`（大厅，JSB 同步）；`BattleMatchManager.GameMode`（对局，来自 `game_start.mode` / 重连 `RoomInfoData.mode`）。详细规则见 [`../../Docs/游戏玩法规则.md`](../../Docs/游戏玩法规则.md)、[`../../README.md`](../../README.md#幸存者模式mode2)。

---

### 经典模式（当前默认实现）

Galaxy 经典模式为 6 / 10 / 15 / 20 人一局，平民白天藏、夜魔夜晚猎，第三夜决出胜负。

### 角色

| 身份 | `role` | 本机视角 | 职责 |
|------|--------|----------|------|
| 幸存者（平民） | 0 | Player | 白天移动、进房、上床藏匿；可开平民空投、捡金币、用平民道具 |
| 夜魔 | 1 | Enemy | 夜晚进房、击打暴露平民或床位（耗 `cast_count`）；昼夜可砸可破坏物/攻击大门；昼夜可开夜魔补给箱 |
| 幽灵（支持平民） | 2 | Ghost | 夜晚进房侦察床位，不能攻击 |
| 幽灵（支持夜魔） | 4 | Ghost | 同上，阵营不同 |
| 观战 | — | Spectator | 无操控实体；可见性同夜魔/幽灵 |

本机有效视角：优先当前操控角色 → 否则 roster 身份 → 仍在名单但无存活实体则为观战。

### 大厅

- **经典**：仅 6 / 10 / 15 / 20 人可开局；夜魔数分别为 1 / 2 / 2 / 3；房主进入夜魔指定模式，手动或随机标记，数量必须恰好等于要求值
- **幸存者**：人数**不限档位**（≥1）；**不可加 NPC**；**无夜魔指定**；切模式前须清空 NPC（`LobbyManager.HasNpcInRoom`）
- 模式切换（房主）：`HttpService.SwitchRoomModeAsync` → JSB `game_room_mode_switch`
- `game_start` 下发 role、`cast_count`、激活房间 `room_info`、地图、平民 `chests`、夜魔 `demon_chests` 等（**幸存者模式有 `chests`，无 `demon_chests`**）

### 整局节奏

| 阶段 | 光照 | 大门 | 移动 |
|------|------|------|------|
| Preparing | 白天 | 关 | 全员禁止 |
| Day1/2/3 | 白天 | Day1 保持关；Day2/3 **关闭** | 平民可操作；夜魔/幽灵可走但不能进房 |
| Night1/2/3 | 夜晚 | **Banner 播完后开** | 未藏匿平民禁动；夜魔/幽灵可操作 |
| Settlement1/2/3 | 保持 | — | 全员禁止 |

Day2/Day3 白天 roster 同步（`BattleDaytimeRosterSync`）：全员离房离床回出生点、按身份重建、不在名单者移除、被破坏床位还原。

**房间**：仅 `room_info` 指定的房间可进，床位数为 `num`。非激活房间无法进入，床位隐藏。

### 各角色操作（核心）

**白天 — 平民主场**

- 平民：移动、进房、上床/离床、开平民空投、捡金币、用平民道具
- 夜魔/幽灵：可在地图走动认路，不可进房、不可击打
- 夜魔仍可破坏场景物件、攻击大门（不耗击打次数；**不再掉落道具**）；夜魔可开当日启用的夜魔补给箱

**夜晚 — 夜魔/幽灵主场**

| 角色 | 移动 | 进房 | 击打玩家 | 击打床 | 侦察床 |
|------|------|------|----------|--------|--------|
| 平民 | ❌（已藏则继续藏，不可起身） | ❌ | ❌ | ❌ | ❌ |
| 夜魔 | ✅ | ✅ | ✅（未藏匿且可见，且 `cast_count` > 0） | ✅（须在房内） | ❌ |
| 幽灵 | ✅ | ✅ | ❌ | ❌ | ✅（须在房内） |

- 击中有人的床：击杀 + 床位 `Destroyed`；空床只破坏床位
- `cast_count` 每次成功 `strike` 扣 1；服务端未下发时客户端默认 2
- 击打玩家：公共区域可直接点；房间内须该房已有任意夜魔/幽灵占用（共享视野）

### 金币与道具（Boost）

对局内两条独立经济线：**金币**用于累计展示与夜魔击杀奖励；**道具（boost）**每人最多持 **1** 个，开箱获取、使用后消耗。权威数据均在服务端，客户端负责校验、上报与表现。

#### 架构与数据流

```
服务端下发 coin_chests / chests / demon_chests / players.coin / players.bag
        │
        ▼
BattleMatchManager（缓存 roster 金币、箱态、落点）
        │
        ├── 金币：SceneObjCoin ← BattleCoinPickupController（近距扫描）
        │         → HTTP open_coin_chest → total_coin → 头顶展示
        │         夜魔 strike 回包 coin/total_coin → BattleStrikeCoinBurstEffect
        │
        └── 道具：SceneObjSupply / SceneObjEnemySupply（近距交互）
                  → 客户端随机 boost 表 id → HTTP open_chest → 发放 BattleBoostHold
                  → UIFight 使用按钮 → HTTP use_item → BattleBoostEffects → 移除持有
```

| 模块 | 路径 | 职责 |
|------|------|------|
| `BattleMatchManager` | `Logic/Battle/BattleMatchManager.cs` | `CoinCount`、`CoinChests`、`CivilianChests`、`EnemyChests` 缓存与同步 |
| `BattleBoostManager` | `Logic/Battle/BattleBoostManager.cs` | 持有、开箱/使用 in-flight、重连 `bag` 恢复 |
| `BattleBoostEffects` | `Logic/Battle/BattleBoostEffects.cs` | 道具效果实现（含幸存者 1003/1004） |
| `BattleRoomBoostDecorationController` | `Logic/Battle/BattleRoomBoostDecorationController.cs` | 1003/1004 房间 Reinforce 摆件 |
| `BattleBoostUseGate` | `Logic/Battle/BattleBoostUseGate.cs` | 阶段外的上下文门控（靠近床、选房间等） |
| `BattleCoinPickupController` | `Logic/Battle/BattleCoinPickupController.cs` | 本机平民脚点近距拾取扫描 |
| `BattlePlayerCoinDisplayController` | `GameBattle/View/BattlePlayerCoinDisplayController.cs` | 监听金币变化刷新头顶 |
| `BattlePlayerActionManager` | `GameBattle/Network/BattlePlayerActionManager.cs` | `open_chest` / `open_coin_chest` / `use_item` / strike 金币 HTTP + JSBridge |

**事件 ID**（`BattleEventDefine`）：`EID_BATTLE_COIN_COUNT_CHANGED`、`EID_BATTLE_LOCAL_BOOST_CHANGED`、`EID_BATTLE_BLINK_ROOM_SELECT_OPENED/CLOSED`。

---

#### 金币

**权威来源**

| 来源 | 字段 / 动作 | 说明 |
|------|-------------|------|
| 开局 / 硬软重连 / 结算 | `players.coin` | GetRoomInfo、`game_start`、Settlement 的 `game_stage_change` |
| 非结算转阶段 | — | `game_stage_change` 不含 coin，客户端 `ReplacePlayers` 时保留本地值 |
| 拾取金币点 | HTTP `open_coin_chest` 回包 `total_coin` | 本机平民脚点进入范围自动上报 |
| 夜魔击杀 | HTTP `strike` 回包 `coin` + `total_coin` | 给击打者（本机夜魔）累加；被击平民 `user` 在回包中 |

**场景金币点**（`SceneObjCoin`）

- `TargetIndex`：1-based，由 `SceneObjManager.BuildCoinIndex` 按地图位置排序分配。
- 启用列表：服务端 `coin_chests`（`BattleRoundPayload`）；列表内 index 白天启用，其余关闭。
- **白天进入**（`GameProcessBattleHandler`）：`ApplyCoinChestsFromMatch` 恢复可拾取态。
- **夜晚进入**：`HideAllCoins` 隐藏全部金币（服务端列表缓存保留，次日白天再刷）。
- 拾取半径：`LocalPickupRadius = 1.0`；`BattleCoinPickupController` 每 0.1s 或位移超阈值扫描本机脚点。
- 权限：`BattlePlayerActivityGate.CanPlayerInteractWithCoin` — 仅白天、未上床藏匿；**烟雾隐身不阻挡**拾取。
- 拾取流程：进入范围 → `UploadOpenCoinChest` → 成功则 `ApplyCollectedState`（跳起 + 飞向玩家动画 + SFX）→ 更新 `total_coin`。
- 并发：同一时刻仅允许一笔 `open_coin_chest` in-flight；失败则 `CancelPickupPending` 允许重试。

**击杀金币表现**

- `StrikeResponseData`：`coin` 为当次获得，`total_coin` 为击打者总量。
- 本机夜魔 strike 成功后：`BattleStrikeCoinBurstEffect` 从死亡点喷射金币散落再飞向本机夜魔（纯表现，数量与 `coin` 挂钩）。

**展示**

- 数据：`BattlePlayerInfo.CoinCount`，变更时 `BattleMatchManager.NotifyCoinCountChanged()`。
- 头顶：`EntityCharacterCoinDisplay`（Player / Enemy 的 Skin 节点）。
  - Player：本机视角、coin > 0、未死亡、**未藏床**时显示。
  - Enemy：本机操控、coin > 0、未死亡时显示。
- Ghost / Spectator 不展示金币数。

**可见性**（`BattlePlayerViewVisibility.ShouldShowCoin`）

- 房间外：全员可见（含拾取动画与音效）。
- 房间内：平民始终可见；夜魔 / 幽灵 / 观战需该房已有夜魔或幽灵占用（共享视野）才可见。

---

#### 道具（Boost）

**持有规则**

- 每名玩家最多 **1** 个；已持有时再开箱 Toast「已持有道具，无法重复领取」。
- 运行时：`BattleBoostHold`（`ownerPlayerId`、`supplyIndex`/`chestId`、`boostConfigId`、`instanceId`）。
- 重连：GetRoomInfo `players.bag`（`BattlePlayerBagItem`：`id` 实例、`item_id` 表 id）→ `ReplaceHoldsFromPlayers`，不弹获得窗。
- 配置：Luban `Tbboost` / `dragon_tbboost.json`；`type` 1=平民池、2=夜魔池；开箱时客户端从对应池 **随机** 抽取 `item_id` 上报。

**useLimit**（boost 表，准备 / 结算阶段一律不可用）

| 值 | 含义 |
|----|------|
| 1 | 仅白天（Day1/2/3） |
| 2 | 仅夜晚（Night1/2/3） |
| 3 | 昼夜均可（不含 Preparing / Settlement） |

**获取 — 平民空投**（`SceneObjSupply`）

- 交互：白天、未藏床、近距离点击或 HUD 近距按钮（**不触发寻路**）。
- 落点：`game_start.chests`（int index 列表，开局一律未开启）；开启态同步走 GetRoomInfo `civilian_chests`（含 `open`、`item_id` 等）。
- 开箱 HTTP：`open_chest`，`chest_id` = `supply.TargetIndex`。
- 成功后：空箱表现、`BattleBoostHold` 写入、本机弹 `PopupGetBoost` + `UIFightBoostUseItem`。

**获取 — 夜魔补给**（`SceneObjEnemySupply`）

- 交互：昼夜均可（准备 / 结算除外）、仅 Enemy、近距交互。
- 落点：`game_start.demon_chests` + 结算 `game_stage_change.demon_chests`（次日白天 `ApplyEnemyChestsFromMatch` 刷新）；GetRoomInfo `demon_chests` 含 `open` 态。
- 物理槽位 `SlotIndex`：1-based，地图位置排序；服务端 `chest_id` **末三位 = 槽位**：

| 天数 | chest_id 示例 | 物理槽位 |
|------|---------------|----------|
| Day1 | 10001, 10002, 10003 | slot 1, 2, 3 |
| Day2 | 11001, 11002, 11003 | 同上 |
| Day3 | 12001, 12002, 12003 | 同上 |

- 开箱 HTTP：`open_chest`，`chest_id` = `supply.ActiveServerChestId`（如 Day2 第一槽为 11001）。
- 可破坏物（`SceneObjDestroyable`）仅破坏表现，**不参与道具发放**。

**使用流程**

1. `UIFight` 道具按钮（平民 / 夜魔均可；Ghost / Spectator 不展示）。
2. `BattleBoostManager.TryUseLocalBoost`：校验阶段 + `BattleBoostUseGate` 上下文。
3. 正式局 HTTP `use_item`（需有效 `instanceId`）；Debug 局跳过网络上报。
4. 成功：移除持有、执行 `BattleBoostEffects`、本机 `BroadcastLocalUseItem`、弹幕 `UIDanmakuUseItem`。
5. UI 呼吸：`CanUseLocalBoostNow` 为 true 时 `UIFightBoostUseItem` 播放可用品动画。

**各道具效果**

| id | 名称 | 阵营 | useLimit | 使用条件 | 效果 |
|----|------|------|----------|----------|------|
| 1001 | 隐身烟雾 | 平民 | 白天 | 即时 | 进入 `SmokeCast`；房间外全员不可见；**进/出床不清除**；**入夜** `ClearAllSmokeHiddenStates` 清除 |
| 1002 | 闪现符文 | 平民 | 白天 | 需有激活房间 | 全图选房间（`EID_BATTLE_BLINK_ROOM_SELECT_*`）；藏匿中先本地离床再传送到目标房间入口（`BlinkCast`） |
| 1003 | 声波诱饵 | 平民（**幸存者专属**） | 白天 | 选房间 | `use_item` 带 `room_id`；服务端当夜 NPC **必进**该房；客户端 `BattleRoomBoostDecorationController` 挂 `Boost_1003` |
| 1004 | 视觉干扰 | 平民（**幸存者专属**） | 白天 | 选房间 | `use_item` 带 `room_id`；服务端当夜 NPC **不进**该房；客户端挂 `Boost_1004`；Day2/3 白天清除摆件 |
| 2001 | 力量药剂 | 夜魔 | 昼夜 | 即时 | **仅本机** `cast_count` +1（Toast「今晚的抓捕次数+1」） |
| 2002 | 死神之眼 | 夜魔 | 夜晚 | 靠近床位 | `use_item` 带 `room_id`/`seats_id`；侦查结果由 HTTP 回包 `ReconnoitreResponseData` → `BattleBedReconnoitreResult` |

开箱池过滤：`boost.survivorOnly=true` 仅幸存者模式可随机到（`BattleBoostManager.IsBoostObtainableInCurrentMode`）。

**通信汇总**

| 方向 | 动作 / 事件 | 用途 |
|------|-------------|------|
| HTTP → | `open_chest` | 平民空投 / 夜魔补给开箱 |
| HTTP → | `open_coin_chest` | 金币拾取 |
| HTTP → | `use_item` | 使用道具 |
| HTTP ← | `strike` 回包 | 夜魔获得金币 |
| JSBridge ← | `open_chest` / `open_coin_chest` / `use_item` | 远端同步箱态、金币、道具使用 |
| 下发 | `coin_chests` | 当日启用金币点 index 列表 |
| 下发 | `chests` / `civilian_chests` | 平民空投落点 / 开启态 |
| 下发 | `demon_chests` | 夜魔补给落点 / 开启态 |
| 下发 | `players.bag` | 重连恢复道具持有 |

### 傀儡、死亡、胜负

- 平民在 **Night1 / Night2** 被杀后弹出 `PopupGhost`，选支持平民（role 2）或夜魔（role 4），上报 `support`
- 截止：Night1 死须在进 Night2 前选完；Night2 死须在进 Night3 前；Night3 不再弹出
- 死亡：播完动画后**尸体保留**，本机转观战；实体销毁由次日白天 roster 同步执行
- `winner`：0 未决 / 1 平民胜 / 2 夜魔胜；Settlement3 出最终结算。具体胜负条件在服务端

### 可见性要点（改表现时必读）

- **可见性**（`BattlePlayerViewVisibility`）与 **操作权限**（`BattlePlayerActivityGate`）分开判定
- 房间外平民：全员可见；房间内平民：平民视角始终可见；夜魔/幽灵/观战仅当该房有任意夜魔或幽灵占用时才看见
- 藏床：仅平民见半透明自身 + 半透明床；夜魔看不见也点不到人，但可盲打床
- 镜头：默认 FullMap；进房或捏合可切 Zoom2x 跟随本机

### 幸存者模式（mode=2）

> 修改幸存者相关逻辑前必读 [`../../Docs/游戏玩法规则.md`](../../Docs/游戏玩法规则.md#幸存者模式)。**不要**在幸存者分支套用经典模式的真人 `strike`、傀儡、`PopupGhost`、夜魔补给。

**核心差异**

| 维度 | 规则 |
|------|------|
| 身份 | 真人仅 **Player（平民）**；夜魔为 **NPC**（AI / 服务端编排） |
| 白天 | 同经典：平民移动、进房、藏床 |
| 夜晚入夜 | **未藏床**平民：特效 → **直接死亡**（服务端判，客户端表现） |
| 夜晚狩猎 | NPC **随机**对床位抓捕（服务端编排并下发序列）；客户端 **演绎**（移动 → 击打），不自行判定 |
| 床位被抓 | 身上有**金币** → 仅扣**一定数量**金币、**不死亡**；**无金币** → **死亡** |
| 结算 | 仅 **被抓 / 存活** 平民信息（扣金币仍存活者计入存活） |
| 傀儡 | **无**；因无金币被 NPC 击杀不弹 `PopupGhost` |
| 道具 | **平民空投**（1001/1002 + 幸存者专属 1003/1004）；**无夜魔补给** |
| 金币 | 保留拾取与展示；既是**生存缓冲**（被抓可扣币保命），**胜利需活过 3 夜并带出金币**（阈值服务端） |

**实现时建议入口**

- 模式分支：`BattleMatchManager.GameMode == BattleGameMode.Survivor`
- 阶段切换：`GameProcessBattleHandler`（入夜暴露死亡）、`BattleSettlementPopupController`（结算 UI 差异）
- NPC 演绎：新建 Controller 或扩展 `MapSceneManager` / `Entity` AI，消费服务端当夜抓捕序列 payload（含扣金币 / 死亡结果；DTO 待服务端定稿后补 `link.xml`）
- 门控：幸存者下跳过 `BattlePlayerActivityGate` 中夜魔侧交互；平民夜晚仍禁动
- 大厅已实现：`LobbyManager.SwitchGameModeAsync`、`UILobby` 模式按钮与 `_classicModeObjects` / `_survivorModeObjects`、`UILobbySeat` NPC 限制

---

## 命名空间

| 命名空间 | 区域 |
|----------|------|
| `Dragon.Library` | 框架、GameCenter、Event、Http、JSBridge、FSM |
| `Dragon.Logic` | 状态机、GameProcess、Lobby、Battle、MapSceneManager |
| `Dragon.GameUI` | 所有 UI |
| `Dragon.GameInput` | 输入系统 |
| `Dragon.BattleData` | 对局 DTO、Session、`BattleMatchManager` |
| `Dragon.Resource` / `Dragon.Config` / `Dragon.Audio` / `Dragon.Localization` | 资源、配置、音频、本地化 |
| `cfg.*` | Luban 生成（`GameCenter.ConfigManager.Tables`） |

部分核心类无 namespace（`Entity`、`EntityManager`、`SceneObj*`、`GlobalDefine`）。新增代码优先遵循同目录现有风格。

---

## 编码约定

- Manager 单例：`protected static Xxx _instance` + `public static Xxx Instance`
- 逻辑 Manager 继承 `BaseSystem`（可选）或 plain class；状态继承 `BaseState`
- UI：`UIBase<TData>` + Addressables；弹窗走 `PopupManager`
- 资源走 Addressables，标签见 `AddressablesLableNames`
- 配置走 `GameCenter.ConfigManager.Tables`；改表走 Luban 导出，不手改 `GameConfig/`
- Logic → UI：`EventManager.Instance.TriggerEvent(...)`，事件 ID 在 `EventConstDefine.cs`，带参用 `*EventParam`
- 中英文混合注释，业务逻辑以中文为主
- 文件名 PascalCase；UI 前缀 `UI`/`Popup`；Manager 后缀 `Manager`
- 使用 `#region` 分区，与周边代码风格一致

---

## 关键代码入口

路径均相对 `Assets/GameMain/`：

| 模块 | 路径 | 职责 |
|------|------|------|
| `GameCenter` | `Center/GameCenter.cs` | Service Locator |
| `GameStateManager` | `Logic/GameState/` | 宏观 FSM |
| `GameProcessManager` | `Logic/GameProcess/GameProcessManager.cs` | 阶段管理 |
| `GameProcessBattleHandler` | `Logic/GameProcess/GameProcessBattleHandler.cs` | 阶段切换时停移动、刷可见性、开关门 |
| `GameProcessPhase` | `Logic/GameProcess/GameProcessPhase.cs` | 阶段枚举与 Day/Night 判定 |
| `LobbyManager` | `Logic/Lobby/LobbyManager.cs` | 大厅、开局、夜魔指定、重连 |
| `BattleMatchManager` | `Logic/Battle/BattleMatchManager.cs` | roster、结算数据、视角、cast_count |
| `BattlePlayerActivityGate` | `Logic/Battle/BattlePlayerActivityGate.cs` | 昼夜活动门控 |
| `BattlePlayerViewVisibility` | `GameBattle/View/BattlePlayerViewVisibility.cs` | 可见性与藏床表现 |
| `BattleDaytimeRosterSync` | `Logic/Battle/BattleDaytimeRosterSync.cs` | Day2/3 roster、support 生成 Ghost |
| `BattleBoostManager` | `Logic/Battle/BattleBoostManager.cs` | 道具持有、开箱/使用、重连 bag 恢复 |
| `BattleBoostEffects` | `Logic/Battle/BattleBoostEffects.cs` | boost 使用效果（含 1003/1004 房间摆件） |
| `BattleRoomBoostDecorationController` | `Logic/Battle/BattleRoomBoostDecorationController.cs` | 1003/1004 房间 Reinforce 摆件 |
| `BattleBoostUseGate` | `Logic/Battle/BattleBoostUseGate.cs` | 道具上下文使用门控 |
| `BattleCoinPickupController` | `Logic/Battle/BattleCoinPickupController.cs` | 金币近距自动拾取 |
| `BattlePlayerCoinDisplayController` | `GameBattle/View/BattlePlayerCoinDisplayController.cs` | 头顶金币刷新 |
| `BattleStrikeCoinBurstEffect` | `GameBattle/View/BattleStrikeCoinBurstEffect.cs` | 击杀金币散落表现 |
| `PopupGetBoost` / `UIFightBoostUseItem` | `GameUI/Popup/`、`GameUI/Main/` | 获得道具弹窗、战斗 HUD 使用按钮 |
| `MapSceneManager` | `GameBattle/MapScene/MapSceneManager.cs` | 战场 Facade |
| `BattleSceneInteractor` | `Logic/Input/BattleSceneInteractor.cs` | 场景点击分发 |
| `BattlePlayerActionManager` | `GameBattle/Network/BattlePlayerActionManager.cs` | 动作上报与同步 |
| `SceneObjRoom` / `SceneObjBed` | `GameBattle/MapScene/SceneObj/` | 进房、藏床、侦察、击打床 |
| `SceneObjSupply` / `SceneObjEnemySupply` / `SceneObjCoin` / `SceneObjDestroyable` / `SceneObjGate` | 同上 | 平民空投、夜魔补给、金币、破坏物、大门 |
| `CameraManager` | `GameBattle/MapScene/Camera/CameraManager.cs` | 镜头 |
| `BattlePlayerRole` | `GameBattle/BattleData/BattlePlayerRole.cs` | 身份常量 |
| `UIFight` / `UILobby` | `GameUI/Main/` | 战斗 HUD / 大厅 |
| `link.xml` | `Assets/GameMain/link.xml` | WebGL IL2CPP 反序列化类型保留清单（JSB / HTTP DTO） |

---

## 必须遵守（Do / Don't）

### Do

- 先理解玩法阶段与角色权限再改战斗逻辑
- 通过 `GameCenter.XxxManager` 访问系统，不滥用 `FindObjectOfType`
- 新增 UI 走 `UIBase<TData>` + Addressables
- 配置变更走 Luban 重新导出
- 保持改动最小化，匹配周边风格
- 可见性与交互权限分开处理
- Manager 通知 UI 用 `EventManager.TriggerEvent`
- 新增 JSBridge / HTTP JSON 反序列化 DTO 时，同步更新 `Assets/GameMain/link.xml`（含嵌套子类型）

### Don't

- **不要**在 Manager 上用 `event Action` 与 UI 通信（`LobbyManager.InitialRoomInfoReady` 除外）
- **不要**在客户端自行判定胜负或推进阶段
- **不要**修改 `GameConfig/` 下 Luban 生成文件
- **不要**添加与任务无关的 refactor、注释或测试
- **不要**提交 `Library/`、`Temp/`、`Logs/` 等 Unity 缓存目录
- **不要**只新增 JSB payload / JSON DTO 而忘记写入 `link.xml`（WebGL IL2CPP 裁切会导致反序列化静默失败）

---

## 常见任务指引

| 任务 | 做法 |
|------|------|
| 加 UI 界面 | 继承 `UIBase<TData>`，Prefab 放 Addressables，`GameUIManager` / `PopupManager` 打开 |
| Logic 通知 UI | `EventConstDefine.cs` 加事件 ID，Manager `TriggerEvent`，UI `Register` / `UnRegister` |
| 改战斗交互 | `BattlePlayerActivityGate`（权限）+ `BattleSceneInteractor`（点击）+ `BattleProximityInteractController`（近距按钮） |
| 改阶段逻辑 | `GameProcessManager` + `GameProcessBattleHandler`，核对服务端 `game_stage_change` |
| 加配置表字段 | 改 Luban 源表 → 导出 → Editor `LubanPostProcessor` |
| 加网络动作 | `PlayerActionType` / `JSBEvent` + `BattlePlayerActionManager`（HTTP 上报 + JSBridge 应用）+ **payload/DTO 写入 `Assets/GameMain/link.xml`** |
| 改实体行为 | `Entity`（partial）及其 FSM 状态 |
| 加道具效果 | `BattleBoostEffects` + `BattleBoostUseGate`（阶段/上下文）+ Luban `boost` 表 |
| 改金币拾取/展示 | `BattleCoinPickupController` + `SceneObjCoin` + `BattleMatchManager.TrySetPlayerCoinCount` |
| 改开箱/箱态同步 | `BattleBoostManager` + `SceneObjManager.ApplyCivilianChests/ApplyEnemyChests` + `BattleMatchManager` |

---

## 第三方依赖

| 库 | 用途 |
|----|------|
| UniTask | 异步 |
| Addressables 1.22 | 资源加载 |
| Luban 1.1 | 配置表生成 |
| Newtonsoft.Json | HTTP / JSBridge 序列化 |
| Input System 1.14 | 输入 |
| Cinemachine 2.10 | 战斗相机 |
| TextMesh Pro | UI 文字 |
| WebGL JSBridge | 宿主通信（`Assets/Plugins/WebGL/JSBridge.jslib`） |

---

## Git 与提交

- Git 仓库根目录：`D:/Repo/Galaxy`
- 仅在用户明确要求时创建 commit
- 不 force push 到 main/master
- 不提交密钥或 `.env` 文件
