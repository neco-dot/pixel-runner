// Peer-to-peer WebRTC transport for the browser build (via PeerJS DataChannel).
// MQTT over WebSocket remains active as a fallback and is still used by desktop builds.
mergeInto(LibraryManager.library, {
  PRP2P_Init: function (roomPtr, rolePtr) {
    var room = UTF8ToString(roomPtr).toLowerCase();
    var role = UTF8ToString(rolePtr);
    var st = window.__prP2P || (window.__prP2P = { queue: [], peer: null, conn: null, retry: null, open: false, sent: 0, recv: 0 });
    try { if (st.retry) clearInterval(st.retry); } catch (e) { }
    try { if (st.conn) st.conn.close(); } catch (e) { }
    try { if (st.peer) st.peer.destroy(); } catch (e) { }
    st.queue = []; st.peer = null; st.conn = null; st.retry = null; st.open = false; st.room = room; st.role = role;
    if (typeof Peer === 'undefined' || !room) return;
    var hostId = 'pixelrunner-' + room + '-host';

    function attach(conn) {
      if (!conn) return;
      if (st.conn && st.conn !== conn) {
        try { st.conn.close(); } catch (e) { }
      }
      st.conn = conn;
      conn.on('data', function (data) {
        st.recv++;
        try { st.queue.push(typeof data === 'string' ? data : JSON.stringify(data)); } catch (e) { }
      });
      conn.on('open', function () { st.open = true; });
      conn.on('close', function () { if (st.conn === conn) st.open = false; });
      conn.on('error', function () { if (st.conn === conn) st.open = false; });
    }

    try {
      st.peer = new Peer(role === 'host' ? hostId : undefined, { debug: 0 });
    } catch (e) { return; }
    st.peer.on('error', function (err) {
      // Guest retries connecting to the host until it appears / ICE gives up.
      if (role === 'guest') st.open = false;
    });
    if (role === 'host') {
      st.peer.on('connection', function (conn) {
        if (!st.conn || !st.open) attach(conn);
      });
    } else {
      st.peer.on('open', function () {
        function tryConnect() {
          if (st.open) return;
          try {
            if (st.conn) { try { st.conn.close(); } catch (e) { } }
            attach(st.peer.connect(hostId, { reliable: true }));
          } catch (e) { }
        }
        tryConnect();
        st.retry = setInterval(tryConnect, 1500);
      });
    }
  },

  PRP2P_Send: function (payloadPtr) {
    var st = window.__prP2P;
    if (!st || !st.conn || !st.open) return;
    try {
      st.conn.send(UTF8ToString(payloadPtr));
      st.sent++;
    } catch (e) { }
  },

  PRP2P_Poll: function () {
    var st = window.__prP2P;
    if (!st || !st.queue.length) return 0;
    var msg = st.queue.shift();
    var size = lengthBytesUTF8(msg) + 1;
    var ptr = _malloc(size);
    stringToUTF8(msg, ptr, size);
    return ptr;
  },

  PRP2P_IsOpen: function () {
    var st = window.__prP2P;
    return (st && st.open) ? 1 : 0;
  },

  PRP2P_Close: function () {
    var st = window.__prP2P;
    if (!st) return;
    try { if (st.retry) clearInterval(st.retry); } catch (e) { }
    try { if (st.conn) st.conn.close(); } catch (e) { }
    try { if (st.peer) st.peer.destroy(); } catch (e) { }
    st.queue = []; st.peer = null; st.conn = null; st.retry = null; st.open = false; st.room = ''; st.role = '';
  }
});
