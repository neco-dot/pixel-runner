// Completion proof bridge for map-set publishing (WebGL only).
// The map editor opens the game with &verify=<token>&vhash=<hash>.
// When every map in the set has been cleared, the game records that token here.
mergeInto(LibraryManager.library, {
  PRMapProof_MarkCleared: function (tokenPtr, hashPtr) {
    var token = UTF8ToString(tokenPtr);
    var hash = UTF8ToString(hashPtr);
    if (!token) return;
    try {
      var record = JSON.stringify({ hash: hash, time: Date.now() });
      localStorage.setItem('pr_map_clear_' + token, record);
      if (window.opener) {
        window.opener.postMessage({ type: 'pixel-runner-map-cleared', token: token, hash: hash }, window.location.origin);
      }
    } catch (e) { }
  }
});
