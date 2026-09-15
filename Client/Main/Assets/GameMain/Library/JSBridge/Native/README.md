# JSBridge 原生宿主接入指南

Unity WebGL 通过 `Assets/Plugins/WebGL/JSBridge.jslib` 与原生 App 通信。

**当前状态**：Android 已按本协议完成接入；**iOS 需按本文档实现 WKWebView 桥接**。  
Web 侧（`JSBridge.jslib`）已同时兼容 Android / iOS，Unity 客户端无需改动，宿主侧按约定注入即可。

| 平台 | 注入对象 / Handler | 参考实现 |
|------|-------------------|----------|
| Android | `window.AndroidBridge.call(method, data)` | [`AndroidJSBridge.kt.example`](./AndroidJSBridge.kt.example) |
| iOS | `window.webkit.messageHandlers.nativeBridge` | [`IOSJSBridge.swift.example`](./IOSJSBridge.swift.example) |

---

## 1. 通信模型

```
┌─────────────┐  method + data   ┌──────────────┐  postMessage / JSInterface  ┌────────────┐
│  Unity C#   │ ───────────────► │  JSBridge    │ ──────────────────────────► │  Native    │
│  JSBManager │ ◄─────────────── │  .jslib      │ ◄────────────────────────── │  App       │
└─────────────┘  onNativeMessage └──────────────┘  evaluateJavascript          └────────────┘
```

### Unity → Native

| 平台 | 调用方式 |
|------|----------|
| Android | `AndroidBridge.call(method, data)`，`method` / `data` 均为 **string** |
| iOS | `nativeBridge.postMessage(JSON.stringify({ method, data }))`，整包为 JSON 字符串 |

### Native → Unity

两端统一，在 **主线程** 执行：

```javascript
window.__jsBridge && window.__jsBridge.onNativeMessage(method, data);
```

- `method`、`data` 均为 **string**（`data` 一般为 JSON 文本）
- 字符串需正确转义（Swift 建议用 `JSONSerialization` 把 String 编码成带引号的 JSON 字面量）

### 就绪检测

Unity 侧 `JSBridge_IsNativeAvailable()` 判断逻辑：

- Android：存在 `window.AndroidBridge`
- iOS：存在 `window.webkit.messageHandlers.nativeBridge`

检测为 true 后，Unity 初始化完成会立刻发出 `unityReady`。

---

## 2. iOS 接入（WKWebView）

> 可直接复制 [`IOSJSBridge.swift.example`](./IOSJSBridge.swift.example) 到 iOS 工程，再按下方步骤挂接。

### 2.1 关键约定（不可改）

| 项 | 值 | 说明 |
|----|-----|------|
| MessageHandler 名称 | **`nativeBridge`** | 与 `JSBridge.jslib` 硬编码一致，大小写敏感 |
| Unity → iOS 消息格式 | `{"method":"<string>","data":"<string>"}` | 通过 `postMessage` 发送 |
| iOS → Unity 注入脚本 | `window.__jsBridge.onNativeMessage(method, data)` | 两参数均为 string |

### 2.2 接入步骤

#### 步骤 A：配置 WKWebViewConfiguration

```swift
let config = WKWebViewConfiguration()
config.preferences.javaScriptEnabled = true
config.allowsInlineMediaPlayback = true
config.mediaTypesRequiringUserActionForPlayback = []
// 若加载本地 WebGL 包，按需开启 file URL 访问：
// config.preferences.setValue(true, forKey: "allowFileAccessFromFileURLs")
```

#### 步骤 B：注册 Script Message Handler

**必须在创建 WKWebView 之前**注册，名称固定为 `nativeBridge`：

```swift
let weakHandler = WeakScriptMessageHandler()
config.userContentController.add(weakHandler, name: IOSJSBridge.handlerName) // "nativeBridge"
```

> 使用 `WeakScriptMessageHandler` 避免 `WKUserContentController` 强引用 handler 导致内存泄漏（见 Swift 示例文件）。

#### 步骤 C：创建 WebView 与 Bridge

```swift
var bridge: IOSJSBridge!

let webView = WKWebView(frame: view.bounds, configuration: config)
view.addSubview(webView)

bridge = IOSJSBridge(
    webView: webView,
    onUnityReady: { [weak bridge] in
        // Unity 就绪后下发 userInfo（见 3.2）
        bridge?.sendUserInfo(
            gameId: "...",
            conversationId: "...",
            chatRoomId: "...",
            userId: "...",
            userName: "...",
            token: "..."
        )
    },
    onClose: {
        // Unity 请求关闭游戏页
        // dismiss / pop / 销毁 WebView
    },
    onHide: {
        // Unity 请求隐藏（如切回聊天），不销毁 WebView
    },
    onGeneralMessage: { event, data in
        // Unity 上行业务消息，转发到你们的长连接 / HTTP 层
        // event 见第 4 节 JSBEvent 表
    }
)
weakHandler.target = bridge
```

#### 步骤 D：加载 WebGL 页面

```swift
// 远程 URL
webView.load(URLRequest(url: gameURL))

// 或本地包（Build 产物放入 App Bundle）
// let indexURL = Bundle.main.url(forResource: "index", withExtension: "html", subdirectory: "webgl")!
// webView.loadFileURL(indexURL, allowingReadAccessTo: indexURL.deletingLastPathComponent())
```

#### 步骤 E：生命周期清理

```swift
deinit {
    config.userContentController.removeScriptMessageHandler(forName: IOSJSBridge.handlerName)
}
```

VC `viewDidDisappear` 或页面关闭时也应调用 `removeScriptMessageHandler`，避免泄漏。

### 2.3 Unity → iOS：解析 postMessage

`WKScriptMessageHandler.userContentController(_:didReceive:)` 收到的 body 可能是：

- **String**：`{"method":"unityReady","data":"{}"}`
- **Dictionary**（部分 iOS 版本会自动解析 JSON）

统一转成字符串后解析：

```json
{ "method": "<string>", "data": "<string>" }
```

必须处理的 `method` 见第 3.1 节。

### 2.4 iOS → Unity：注入消息

```swift
func sendToUnity(method: String, data: String) {
    let escapedMethod = jsStringLiteral(method)  // JSONSerialization 编码 String
    let escapedData = jsStringLiteral(data)
    let script = "window.__jsBridge && window.__jsBridge.onNativeMessage(\(escapedMethod), \(escapedData));"
    DispatchQueue.main.async {
        webView.evaluateJavaScript(script, completionHandler: nil)
    }
}
```

### 2.5 推荐启动时序

```
1. App 创建 WKWebView，注册 nativeBridge
2. 加载 WebGL index.html
3. Unity 启动 → JSBManager.Init → 检测 Native 可用 → 发送 unityReady
4. Native 收到 unityReady → sendToUnity("userInfo", ...) 下发会话
5. Unity 侧 RegisterHandler(JSBridgeMethod.UserInfo, ...) 解析并初始化（如 HttpService.SetApiToken）
6. 之后服务端推送 → sendToUnity("onGameMessage", JSBMessageJSON)
7. Unity 上行 → postMessage method == "sendGameMessage" → 解析 event 转发服务端
8. 用户关闭 → Unity 发 "close" → Native 销毁页面
```

**注意**：Native 侧建议在收到 `unityReady` **之后**再发 `userInfo`，确保 `window.__jsBridge` 已就绪。

### 2.6 iOS 与 Android 差异速查

| 项 | Android | iOS |
|----|---------|-----|
| 注入名 | `AndroidBridge` | `nativeBridge`（messageHandlers） |
| Unity→Native | `call(method, data)` 两个独立参数 | **单次** `postMessage`，JSON 含 `method` + `data` |
| Native→Unity | `evaluateJavascript` | `evaluateJavaScript`（脚本相同） |
| 回调线程 | `@JavascriptInterface` 在后台线程，需切主线程 | `didReceive` 在主线程；注入也必须在主线程 |
| 内存泄漏 | 一般随 WebView 销毁 | **必须** `removeScriptMessageHandler` |
| 就绪检测 | `window.AndroidBridge` 存在 | `window.webkit.messageHandlers.nativeBridge` 存在 |

### 2.7 iOS 联调 Checklist

- [ ] Handler 名称为 `nativeBridge`（拼写、大小写完全一致）
- [ ] Unity 日志 `[JSBridge] Initialized. NativeAvailable=True`
- [ ] 能收到 `unityReady`（method = `"unityReady"`, data = `"{}"`）
- [ ] `userInfo` 下发后 Unity 侧 handler 正常解析（如 token 已写入 HttpService）
- [ ] `sendGameMessage` / `onGameMessage` 双向跑通
- [ ] `close` / `hide` 行为符合产品预期
- [ ] VC 销毁后无 WKUserContentController 泄漏警告
- [ ] 软键盘弹起时页面不被顶起（WebGL 模板已内置 `setupMobileKeyboardViewportLock`，一般无需 iOS 额外处理）

### 2.8 常见问题

| 现象 | 可能原因 |
|------|----------|
| `NativeAvailable=False` | 未注册 `nativeBridge`，或 WebView 加载早于 handler 注册 |
| 收不到 Unity 消息 | handler 名称拼错；JavaScript 未启用 |
| `evaluateJavaScript` 无效果 | 页面未加载完 / 不在主线程 / `__jsBridge` 未初始化 |
| `userInfo` 解析失败 | JSON 结构与 Unity 侧 DTO / handler 约定不一致（见 3.2） |
| postMessage body 解析失败 | iOS 自动把 JSON 解析成 Dictionary，需兼容两种 body 类型（示例已处理） |

---

## 3. Method 通道（Unity ↔ Native）

常量定义：[`JSBridgeMethod.cs`](../JSBridgeMethod.cs)

### 3.1 Unity → Native（iOS 必须处理）

| method | data | 说明 | iOS 建议行为 |
|--------|------|------|--------------|
| `unityReady` | `"{}"` | WebGL + 桥就绪 | 标记就绪，下发 `userInfo`；开始向游戏推送业务消息 |
| `hide` | `""` 或业务 JSON | 隐藏游戏 | 隐藏/最小化 WebView 容器，不销毁 |
| `close` | `""` 或业务 JSON | 关闭游戏 | 关闭游戏页、释放 WebView、清理 handler |
| `sendGameMessage` | `JSBMessage` JSON | 通用信封上行 | 解析 `event` + `data`，转发服务端 / 业务层 |

`sendGameMessage` 载荷示例：

```json
{
  "event": "player_coord",
  "data": "{ ... 业务 JSON 字符串 ... }"
}
```

> `data` 字段本身是字符串；若业务是对象，Unity 会先 `SerializeObject` 再放入 `data`。

#### Unity 会上行的 event（经 `sendGameMessage`）

| event | 方向 | 说明 |
|-------|------|------|
| `player_coord` | 双向 | 坐标同步（高频，建议限流/合并日志） |
| `game_data_sync` | 主要下行；上行少 | 玩家动作 |
| `game_chat_message` | 双向 | 聊天文字 |
| `game_chat_emoji` | 双向 | 聊天表情 |
| `scene_obj_destroy` | 双向 | 夜魔破坏场景物件 |
| `scene_obj_gate_strike` | 双向 | 夜魔攻击地图大门 |

服务端广播类消息通常由 **Native 收到推送后** 用 `onGameMessage` 下发给 Unity，而非 Unity 直连 WebSocket。

### 3.2 Native → Unity（iOS 必须能调用）

| method | data | 说明 |
|--------|------|------|
| `userInfo` | 见下方结构 | 登录会话（独立通道，**不**走通用信封） |
| `onGameMessage` | `JSBMessage` JSON | 通用信封下行 |
| `onGamePause` | `""` 或 `"{}"` | App/WebView 进入后台（锁屏、切后台）；Unity 静音，与系统 Pause 去重 |
| `onGameResume` | `""` 或 `"{}"` | App/WebView 回到前台；Unity 恢复音量 + 对局中软同步 RoomInfo |
| `mobileKeyboardHeightChanged` | `{"height":number,"layoutHeight":number,"focused":boolean}` | **iOS**：由 H5 模板 `visualViewport` 上报 |
| `onKeyboardHeightChanged` | `{"height":number,"isOpen":boolean,"orientation":number}` | **Android 必须**：原生键盘高度/insets，例 `{"height":780,"isOpen":true,"orientation":1}` |

> 建议在宿主 `onPause` / `onResume`（Android）或 `scenePhase` / `applicationWillResignActive`（iOS）里调用 `onGamePause` / `onGameResume`，作为 WebView 可见性事件的兜底。Unity 侧与 `OnApplicationPause` / `OnApplicationFocus` 共用同一套进入后台逻辑，重复调用只会生效一次。

#### `userInfo` 载荷

```json
{
  "event": "userInfo",
  "data": {
    "gameId": "xxx",
    "conversationId": "xxx",
    "chatRoomId": "xxx",
    "user": {
      "id": "10001",
      "name": "昵称",
      "token": "api-token"
    }
  }
}
```

调用方式：

```text
sendToUnity(method: "userInfo", data: "<上述整段 JSON 字符串>")
```

Unity 侧通过 `JSBManager.RegisterHandler(JSBridgeMethod.UserInfo, ...)` 注册解析。

#### `onGameMessage` 载荷

```json
{
  "event": "<JSBEvent>",
  "data": "<业务 JSON 字符串>"
}
```

---

## 4. 通用信封 Event（`onGameMessage` / `sendGameMessage`）

常量定义：[`JSBEvent.cs`](../JSBEvent.cs)

| event | 典型方向 | 用途 |
|-------|----------|------|
| `game_room_apply` | Native → Unity | 加入房间 |
| `game_room_unapply` | Native → Unity | 取消报名 |
| `game_room_lock` | Native → Unity | 房间锁定 |
| `game_start` | Native → Unity | 开局（players、map_id 等） |
| `game_stage_change` | Native → Unity | 阶段切换，例：`{"index":2,"duration":60}` |
| `game_data_sync` | Native → Unity（主） | 动作广播 sit_down / strike 等 |
| `player_coord` | 双向 | 坐标 |
| `game_chat_message` | 双向 | 聊天 |
| `game_chat_emoji` | 双向 | 表情 |
| `scene_obj_destroy` | 双向 | 场景物件破坏 |
| `scene_obj_gate_strike` | 双向 | 地图大门被夜魔攻击 |

下发示例（Native → Unity）：

```swift
bridge.sendGameMessage(
    event: "game_stage_change",
    data: "{\"index\":2,\"duration\":60}"
)
// 等价于 sendToUnity(method: "onGameMessage", data: JSBMessageJSON)
```

---

## 5. Android 接入（参考）

Android 已完成接入，新平台可参考 [`AndroidJSBridge.kt.example`](./AndroidJSBridge.kt.example)。

核心配置：

```kotlin
webView.settings.javaScriptEnabled = true
webView.settings.domStorageEnabled = true
webView.addJavascriptInterface(AndroidJSBridge(webView), "AndroidBridge")
```

Method / Event 协议与 iOS **完全一致**，仅 Unity→Native 调用方式不同（两参数 `call` vs JSON `postMessage`）。

---

## 6. 相关客户端文件

| 文件 | 职责 |
|------|------|
| `Plugins/WebGL/JSBridge.jslib` | Web 桥：Android / iOS 双通道 |
| `Library/JSBridge/JSBManager.cs` | Unity 侧收发与分发 |
| `Library/JSBridge/JSBridgeMethod.cs` | method 常量 |
| `Library/JSBridge/JSBEvent.cs` | 通用信封 event 常量 |
| `Library/JSBridge/JSBMessage.cs` | `{ event, data }` 信封 |
| `WebGLTemplates/Galaxy/TemplateData/jsbridge.js` | 加载页绑定、移动端软键盘处理 |

业务 event 载荷细节亦可对照仓库根目录 [`README.md`](../../../../../../README.md) 中「JSBridge」与玩法网络章节。
