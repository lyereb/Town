/**
 * Galaxy WebGL Template - 加载页 UI 与 Unity 实例绑定
 * 通信逻辑由 jslib (JSBridge.jslib) + C# (JSBManager) 负责
 */
var GalaxyJSBridge = (function () {
  function bindUnityInstance(instance) {
    window.__unityInstance = instance;
    if (window.__jsBridge && window.__jsBridge.setUnityInstance) {
      window.__jsBridge.setUnityInstance(instance);
    }
  }

  function updateLoadingProgress(progress) {
    var bar = document.getElementById('galaxy-progress-fill');
    var text = document.getElementById('galaxy-progress-text');
    var percent = Math.round(progress * 100);
    if (bar) {
      bar.style.width = percent + '%';
    }
    if (text) {
      text.textContent = percent + '%';
    }
  }

  function hideLoadingOverlay() {
    var overlay = document.getElementById('galaxy-loading-overlay');
    if (overlay) {
      overlay.classList.add('galaxy-hidden');
    }
  }

  /**
   * 移动端软键盘弹出时，阻止浏览器顶起/滚动页面，尽量保持游戏画面位置不变。
   */
  function setupMobileKeyboardViewportLock(container) {
    if (!container) {
      return;
    }

    document.body.classList.add('galaxy-mobile');

    var canvas = container.querySelector('canvas');
    var lockedLayoutWidth = window.innerWidth;
    var lockedLayoutHeight = window.innerHeight;

    function captureLayoutSize() {
      lockedLayoutWidth = window.innerWidth;
      lockedLayoutHeight = window.innerHeight;
    }

    function resetPageScroll() {
      window.scrollTo(0, 0);
      if (document.documentElement) {
        document.documentElement.scrollTop = 0;
      }
      if (document.body) {
        document.body.scrollTop = 0;
      }
    }

    function lockContainerPosition() {
      resetPageScroll();

      var widthPx = lockedLayoutWidth + 'px';
      var heightPx = lockedLayoutHeight + 'px';

      if (document.documentElement) {
        document.documentElement.style.width = widthPx;
        document.documentElement.style.height = heightPx;
        document.documentElement.style.overflow = 'hidden';
      }

      document.body.style.position = 'fixed';
      document.body.style.top = '0';
      document.body.style.left = '0';
      document.body.style.width = widthPx;
      document.body.style.height = heightPx;
      document.body.style.overflow = 'hidden';

      container.style.position = 'fixed';
      container.style.top = '0px';
      container.style.left = '0px';
      container.style.width = widthPx;
      container.style.height = heightPx;
      container.style.transform = 'none';

      if (canvas) {
        canvas.style.width = widthPx;
        canvas.style.height = heightPx;
      }
    }

    // 用键盘弹出前锁定的布局高度作基准，而不是当前 innerHeight。
    // overlays-content + 锁布局时 innerHeight 常与 visualViewport 同步变化/不变，差值会变成 0。
    function measureKeyboardHeightPx() {
      if (!window.visualViewport) {
        return 0;
      }

      var viewport = window.visualViewport;
      var layoutHeight = lockedLayoutHeight > 0 ? lockedLayoutHeight : window.innerHeight;
      return Math.max(0, Math.round(layoutHeight - viewport.height - (viewport.offsetTop || 0)));
    }

    var lastReportedHeight = -1;
    var lastReportedFocused = false;
    var isPluginInputFocused = false;
    var sawPositiveKeyboardHeight = false;
    var keyboardResetTimer = null;
    var keyboardGoneTimer = null;
    var KEYBOARD_GONE_THRESHOLD_PX = 24;

    function cancelKeyboardResetNotification() {
      if (!keyboardResetTimer) {
        return;
      }

      window.clearTimeout(keyboardResetTimer);
      keyboardResetTimer = null;
    }

    function cancelKeyboardGoneTimer() {
      if (!keyboardGoneTimer) {
        return;
      }

      window.clearTimeout(keyboardGoneTimer);
      keyboardGoneTimer = null;
    }

    function isTextInput(target) {
      if (!target || !target.tagName) {
        return false;
      }

      var tag = target.tagName.toUpperCase();
      return tag === 'INPUT' || tag === 'TEXTAREA';
    }

    function isPluginTextInput(target) {
      if (!isTextInput(target)) {
        return false;
      }

      var inputType = target.type ? target.type.toLowerCase() : 'text';
      return inputType !== 'checkbox' && inputType !== 'radio' && inputType !== 'hidden';
    }

    function blurPluginInputs() {
      var active = document.activeElement;
      if (isPluginTextInput(active)) {
        active.blur();
      }

      var inputs = document.querySelectorAll('input, textarea');
      for (var i = 0; i < inputs.length; i++) {
        if (isPluginTextInput(inputs[i]) && document.activeElement === inputs[i]) {
          inputs[i].blur();
        }
      }
    }

    function notifyKeyboardHeight(force) {
      // Android WebView：键盘高度由原生 onKeyboardHeightChanged 推送，H5 不再上报。
      if (window.AndroidBridge && window.AndroidBridge.call) {
        return;
      }

      var measured = measureKeyboardHeightPx();
      if (measured > KEYBOARD_GONE_THRESHOLD_PX) {
        sawPositiveKeyboardHeight = true;
      }

      // iOS 常见：键盘已收起但 HTML input 仍保持 focus；以实测高度为准，避免面板卡住。
      var focused = isPluginInputFocused && measured > KEYBOARD_GONE_THRESHOLD_PX;
      var height = focused ? measured : 0;
      if (!force && height === lastReportedHeight && focused === lastReportedFocused) {
        return;
      }

      lastReportedHeight = height;
      lastReportedFocused = focused;
      if (!window.__jsBridge || !window.__jsBridge.onNativeMessage) {
        return;
      }

      // height / layoutHeight 同为 CSS 像素，供 Unity 映射到 Screen 像素。
      var layoutHeight = lockedLayoutHeight > 0 ? lockedLayoutHeight : window.innerHeight;
      window.__jsBridge.onNativeMessage(
        'mobileKeyboardHeightChanged',
        JSON.stringify({ height: height, layoutHeight: layoutHeight, focused: focused }));
    }

    function forceCloseKeyboardSession() {
      blurPluginInputs();
      isPluginInputFocused = false;
      sawPositiveKeyboardHeight = false;
      lastReportedHeight = -1;
      notifyKeyboardHeight(true);
    }

    function scheduleKeyboardResetNotification() {
      cancelKeyboardResetNotification();

      keyboardResetTimer = window.setTimeout(function () {
        keyboardResetTimer = null;
        isPluginInputFocused = document.activeElement && isPluginTextInput(document.activeElement);
        var measured = measureKeyboardHeightPx();
        // 曾弹出过键盘、现已收起但仍聚焦：强制 blur，否则 WebGLInputMobile 无法清理。
        if (isPluginInputFocused
            && sawPositiveKeyboardHeight
            && measured <= KEYBOARD_GONE_THRESHOLD_PX) {
          forceCloseKeyboardSession();
          return;
        }

        if (isPluginInputFocused && measured > KEYBOARD_GONE_THRESHOLD_PX) {
          return;
        }

        lastReportedHeight = -1;
        notifyKeyboardHeight(true);
      }, 120);
    }

    function scheduleKeyboardGoneIfNeeded() {
      var measured = measureKeyboardHeightPx();
      if (measured > KEYBOARD_GONE_THRESHOLD_PX) {
        sawPositiveKeyboardHeight = true;
        cancelKeyboardGoneTimer();
        return;
      }

      if (!isPluginInputFocused || !sawPositiveKeyboardHeight) {
        cancelKeyboardGoneTimer();
        return;
      }

      if (keyboardGoneTimer) {
        return;
      }

      // 仅在「曾经测到过键盘高度」后，才把 height≈0 当作收起，避免弹起动画前误 blur。
      keyboardGoneTimer = window.setTimeout(function () {
        keyboardGoneTimer = null;
        if (!isPluginInputFocused || !sawPositiveKeyboardHeight) {
          return;
        }

        if (measureKeyboardHeightPx() > KEYBOARD_GONE_THRESHOLD_PX) {
          return;
        }

        forceCloseKeyboardSession();
      }, 220);
    }

    function onViewportChange() {
      lockContainerPosition();
      scheduleKeyboardGoneIfNeeded();
      notifyKeyboardHeight(false);
    }

    // CSS 已把 WebGLInput 移出屏幕；此处只在新增节点时补一次，避免监听 style 造成重入死循环。
    function relocateWebGlInputOffScreen(target) {
      if (!isPluginTextInput(target)) {
        return;
      }

      target.style.setProperty('position', 'fixed', 'important');
      target.style.setProperty('left', '0', 'important');
      target.style.setProperty('top', 'calc(100vh + 100px)', 'important');
      target.style.setProperty('width', '1px', 'important');
      target.style.setProperty('height', '1px', 'important');
      target.style.setProperty('opacity', '0', 'important');
      target.style.setProperty('pointer-events', 'none', 'important');
      target.style.setProperty('z-index', '-1', 'important');
    }

    function scheduleRelocateWebGlInputs() {
      window.requestAnimationFrame(function () {
        var inputs = document.querySelectorAll('input, textarea');
        for (var i = 0; i < inputs.length; i++) {
          relocateWebGlInputOffScreen(inputs[i]);
        }
      });
    }

    var observer = new MutationObserver(function (mutations) {
      for (var i = 0; i < mutations.length; i++) {
        if (mutations[i].addedNodes && mutations[i].addedNodes.length > 0) {
          scheduleRelocateWebGlInputs();
          return;
        }
      }
    });
    observer.observe(document.body, {
      childList: true,
      subtree: true
    });

    document.addEventListener('focusin', function (event) {
      if (isPluginTextInput(event.target)) {
        cancelKeyboardResetNotification();
        cancelKeyboardGoneTimer();
        isPluginInputFocused = true;
        sawPositiveKeyboardHeight = measureKeyboardHeightPx() > KEYBOARD_GONE_THRESHOLD_PX;
        relocateWebGlInputOffScreen(event.target);
        window.setTimeout(function () {
          relocateWebGlInputOffScreen(event.target);
        }, 0);
        lockContainerPosition();
        notifyKeyboardHeight(true);
        window.setTimeout(function () {
          notifyKeyboardHeight(true);
        }, 150);
      }
    });

    document.addEventListener('focusout', function () {
      window.setTimeout(function () {
        lockContainerPosition();
        isPluginInputFocused = document.activeElement && isPluginTextInput(document.activeElement);
      }, 0);
      scheduleKeyboardResetNotification();
    });

    window.addEventListener('scroll', function () {
      resetPageScroll();
    }, { passive: true });

    if (window.visualViewport) {
      window.visualViewport.addEventListener('resize', onViewportChange);
      window.visualViewport.addEventListener('scroll', onViewportChange);
    }

    window.addEventListener('orientationchange', function () {
      window.setTimeout(function () {
        captureLayoutSize();
        lockContainerPosition();
        notifyKeyboardHeight(true);
      }, 250);
    });

    lockContainerPosition();
  }

  return {
    bindUnityInstance: bindUnityInstance,
    updateLoadingProgress: updateLoadingProgress,
    hideLoadingOverlay: hideLoadingOverlay,
    setupMobileKeyboardViewportLock: setupMobileKeyboardViewportLock,
  };
})();
