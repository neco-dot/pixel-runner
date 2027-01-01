// Bridge between NetTransport.cs and the browser WebSocket API (WebGL builds only).
// Binary frames are passed through untouched; MQTT is encoded/decoded in C#.
mergeInto(LibraryManager.library, {
  PRWS_Connect: function (urlPtr, protocolPtr) {
    var url = UTF8ToString(urlPtr);
    var protocol = UTF8ToString(protocolPtr);
    var st = window.__prNet || (window.__prNet = { queue: [], ws: null });
    if (st.ws) {
      try { st.ws.onopen = st.ws.onmessage = st.ws.onerror = st.ws.onclose = null; st.ws.close(); } catch (e) { }
    }
    st.queue = [];
    st.ws = null;
    try {
      var ws = new WebSocket(url, protocol);
      ws.binaryType = 'arraybuffer';
      st.ws = ws;
      ws.onopen = function () { st.queue.push({ t: 'open' }); };
      ws.onmessage = function (ev) {
        var bytes = new Uint8Array(ev.data);
        var binary = '';
        for (var i = 0; i < bytes.length; i++) binary += String.fromCharCode(bytes[i]);
        st.queue.push({ t: 'message', d: btoa(binary) });
      };
      ws.onerror = function () { st.queue.push({ t: 'error' }); };
      ws.onclose = function () { st.queue.push({ t: 'close' }); };
    } catch (e) {
      st.queue.push({ t: 'error' });
      st.queue.push({ t: 'close' });
    }
  },

  PRWS_Send: function (ptr, len) {
    var st = window.__prNet;
    if (!st || !st.ws || st.ws.readyState !== 1) return;
    try {
      var bytes = new Uint8Array(HEAPU8.buffer, ptr, len);
      st.ws.send(bytes.slice());
    } catch (e) {
      st.queue.push({ t: 'error' });
    }
  },

  PRWS_Close: function () {
    var st = window.__prNet;
    if (st && st.ws) {
      try { st.ws.close(); } catch (e) { }
      st.ws = null;
    }
  },

  PRWS_Poll: function () {
    var st = window.__prNet;
    if (!st || st.queue.length === 0) return 0;
    var json = JSON.stringify(st.queue.shift());
    var size = lengthBytesUTF8(json) + 1;
    var ptr = _malloc(size);
    stringToUTF8(json, ptr, size);
    return ptr;
  },

  // 仅用于本地调试/自动化测试：让页面读取当前联机房间号。
  PRWS_SetRoom: function (roomPtr) {
    window.__prRoom = UTF8ToString(roomPtr);
  },

  PRWS_IsMobile: function () {
    return (window.matchMedia && window.matchMedia('(pointer: coarse)').matches) ? 1 : 0;
  }
});
