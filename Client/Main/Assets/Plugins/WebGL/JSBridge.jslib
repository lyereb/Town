mergeInto(LibraryManager.library, {
    JSBridge_SetNativeMessageHandler__deps: ['$JSBridgeState'],
    JSBridge_Init__deps: ['$JSBridgeState'],
    JSBridge_CallNative__deps: ['$JSBridgeState'],

    $JSBridgeState: {
        nativeMessageHandler: null,

        invokeNativeMessage: function (method, data) {
            if (!JSBridgeState.nativeMessageHandler) {
                console.warn('[JSBridge] Native message handler not registered:', method);
                return;
            }

            var methodPtr = allocateUTF8(method);
            var dataPtr = allocateUTF8(data || '');
            {{{ makeDynCall('vii', 'JSBridgeState.nativeMessageHandler') }}}(methodPtr, dataPtr);
            _free(methodPtr);
            _free(dataPtr);
        },

        callNative: function (method, data) {
            var payload = data || '';
            if (window.AndroidBridge && window.AndroidBridge.call) {
                window.AndroidBridge.call(method, payload);
                return;
            }
            if (window.webkit && window.webkit.messageHandlers && window.webkit.messageHandlers.nativeBridge) {
                window.webkit.messageHandlers.nativeBridge.postMessage(
                    JSON.stringify({ method: method, data: payload })
                );
                return;
            }
            console.log('[JSBridge] callNative (no host):', method, payload);
        },
    },

    JSBridge_SetNativeMessageHandler: function (callback) {
        JSBridgeState.nativeMessageHandler = callback;
    },

    JSBridge_Init: function () {
        window.__jsBridge = {
            callNative: function (method, data) {
                JSBridgeState.callNative(method, data);
            },
            onNativeMessage: function (method, data) {
                JSBridgeState.invokeNativeMessage(method, data);
            },
            setUnityInstance: function (instance) {
                window.__unityInstance = instance;
            },
        };
    },

    JSBridge_CallNative: function (methodPtr, dataPtr) {
        var method = UTF8ToString(methodPtr);
        var data = UTF8ToString(dataPtr);
        JSBridgeState.callNative(method, data);
    },

    JSBridge_IsNativeAvailable: function () {
        if (typeof window === 'undefined') {
            return 0;
        }
        if (window.AndroidBridge) {
            return 1;
        }
        if (window.webkit && window.webkit.messageHandlers && window.webkit.messageHandlers.nativeBridge) {
            return 1;
        }
        return 0;
    },

    JSBridge_IsAndroidNative: function () {
        if (typeof window === 'undefined') {
            return 0;
        }
        if (window.AndroidBridge && window.AndroidBridge.call) {
            return 1;
        }
        return 0;
    },
});
