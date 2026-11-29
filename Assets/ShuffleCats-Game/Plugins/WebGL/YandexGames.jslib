mergeInto(LibraryManager.library, {

  YG_Init: function (targetPtr, callbacksPtr) {
    var target = UTF8ToString(targetPtr);
    var callbacks = JSON.parse(UTF8ToString(callbacksPtr));
    if (window.ygDispose) window.ygDispose();
    var disposed = false;
    var subscribedSdk = null;
    // YG_Init runs from Awake, before createUnityInstance() has resolved and
    // published window.unityInstance, so an early message has to wait for one
    // of the two entry points to exist rather than being dropped.
    var send = function (event, param) {
      var method = callbacks[event];
      var payload = param === undefined ? "" : param;

      var attempt = function (retriesLeft) {
        if (disposed) return;
        try {
          if (typeof SendMessage === "function") {
            SendMessage(target, method, payload);
            return;
          }
        } catch (e) { }

        if (window.unityInstance) {
          window.unityInstance.SendMessage(target, method, payload);
          return;
        }

        if (retriesLeft > 0) {
          setTimeout(function () { attempt(retriesLeft - 1); }, 100);
        }
      };

      attempt(50);
    };

    window.ygSend = send;
    window.ysdk = null;
    window.ygPlayer = null;
    window.ygLeaderboardState = null;

    var lastFocus = null;
    var reportFocus = function (focused) {
      focused = focused && !document.hidden;
      if (focused === lastFocus) return;
      lastFocus = focused;
      send("Focus", focused ? "1" : "0");
    };
    // Alt-Tab can leave the page visible. Check the document, not the canvas:
    // focus can move between elements without the player leaving the game.
    var syncFocus = function () { reportFocus(document.hasFocus()); };
    var blur = function () { reportFocus(false); };
    var pause = function () { send("Pause"); };
    var resume = function () {
      // An ad/SDK resume must not briefly restart a still-unfocused game.
      syncFocus();
      send("Resume");
    };

    // Register before SDK/player initialization, including the initial focus
    // state. These also work when /sdk.js is unavailable during local testing.
    document.addEventListener("visibilitychange", syncFocus);
    window.addEventListener("focus", syncFocus);
    window.addEventListener("blur", blur);
    syncFocus();
    // Recover missed focus events in embedded browsers/iframes. Only state
    // changes cross the Unity bridge; this timer is independent of timeScale.
    var focusTimer = setInterval(syncFocus, 250);

    window.ygDispose = function () {
      disposed = true;
      window.ygLeaderboardState = null;
      clearInterval(focusTimer);
      document.removeEventListener("visibilitychange", syncFocus);
      window.removeEventListener("focus", syncFocus);
      window.removeEventListener("blur", blur);
      if (subscribedSdk) {
        subscribedSdk.off("game_api_pause", pause);
        subscribedSdk.off("game_api_resume", resume);
      }
    };

    if (typeof YaGames === "undefined") {
      send("InitFailed", "YaGames is not defined");
      return;
    }

    YaGames.init().then(function (sdk) {
      if (disposed) return;
      window.ysdk = sdk;

      // Subscribe immediately: startup ads have no showFullscreenAdv callbacks.
      // Do not wait for getPlayer/cloud saves before listening for these events.
      subscribedSdk = sdk;
      sdk.on("game_api_pause", pause);
      sdk.on("game_api_resume", resume);

      return sdk.getPlayer({ scopes: false }).then(function (player) {
        if (!disposed) window.ygPlayer = player;
      }).catch(function () {
        if (!disposed) window.ygPlayer = null;
      });
    }).then(function () {
      send("Initialized", "");
    }).catch(function (error) {
      send("InitFailed", String(error));
    });
  },

  YG_Dispose: function () {
    if (window.ygDispose) window.ygDispose();
  },

  YG_GameReady: function () {
    if (window.ysdk && window.ysdk.features && window.ysdk.features.LoadingAPI) {
      window.ysdk.features.LoadingAPI.ready();
    }
  },

  YG_GameplayStart: function () {
    if (window.ysdk && window.ysdk.features && window.ysdk.features.GameplayAPI) {
      window.ysdk.features.GameplayAPI.start();
    }
  },

  YG_GameplayStop: function () {
    if (window.ysdk && window.ysdk.features && window.ysdk.features.GameplayAPI) {
      window.ysdk.features.GameplayAPI.stop();
    }
  },

  YG_ShowFullscreenAdv: function () {
    var send = window.ygSend;
    var finished = false;
    var finish = function (wasShown) {
      if (finished) return;
      finished = true;
      send("AdClosed", wasShown ? "1" : "0");
    };

    if (!window.ysdk) {
      finish(false);
      return;
    }

    // Never resume on a timer: ads can last longer than 30 seconds. Resume only
    // on a terminal callback (and C# still waits for SDK/focus pauses to clear).
    try {
      window.ysdk.adv.showFullscreenAdv({
        callbacks: {
          onOpen: function () { if (!finished) send("AdOpened", ""); },
          onClose: finish,
          onError: function () { finish(false); },
          onOffline: function () { finish(false); }
        }
      });
    } catch (error) {
      finish(false);
    }
  },

  YG_SaveData: function (requestId, jsonPtr) {
    var json = UTF8ToString(jsonPtr);

    var send = window.ygSend;
    if (!window.ygPlayer) {
      send("DataSaved", requestId + "\n0");
      return;
    }

    Promise.resolve().then(function () {
      return window.ygPlayer.setData(JSON.parse(json), true);
    }).then(function () {
      send("DataSaved", requestId + "\n1");
    }).catch(function () {
      send("DataSaved", requestId + "\n0");
    });
  },

  YG_LoadData: function (requestId) {
    if (!window.ygPlayer) {
      window.ygSend("DataLoaded", requestId + "\n");
      return;
    }

    var player = window.ygPlayer;
    var send = window.ygSend;
    Promise.resolve().then(function () {
      return player.getData();
    }).then(function (data) {
      send("DataLoaded", requestId + "\n" + JSON.stringify(data || {}));
    }).catch(function () {
      send("DataLoaded", requestId + "\n");
    });
  },

  YG_GetLanguage: function () {
    var lang = "ru";

    if (window.ysdk && window.ysdk.environment && window.ysdk.environment.i18n) {
      lang = window.ysdk.environment.i18n.lang || "ru";
    }

    var size = lengthBytesUTF8(lang) + 1;
    var buffer = _malloc(size);
    stringToUTF8(lang, buffer, size);
    return buffer;
  },

  YG_GetDeviceType: function () {
    var type = "desktop";

    if (window.ysdk && window.ysdk.deviceInfo) {
      type = window.ysdk.deviceInfo.type || "desktop";
    }

    var size = lengthBytesUTF8(type) + 1;
    var buffer = _malloc(size);
    stringToUTF8(type, buffer, size);
    return buffer;
  }
});
