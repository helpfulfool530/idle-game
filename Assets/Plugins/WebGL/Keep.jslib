// The browser's localStorage, which writes at once. Unity's own PlayerPrefs are written in the background, and a page
// that is reloaded or closed is gone before that is done.
mergeInto(LibraryManager.library, {
  KeepSave: function (key, json) {
    key = UTF8ToString(key);
    try { localStorage.setItem(key, UTF8ToString(json)); }
    // An old copy must not win over the newer one in PlayerPrefs.
    catch (e) { try { localStorage.removeItem(key); } catch (e2) { } }
  },
  KeptSave: function (key) {
    var json = '';
    try { json = localStorage.getItem(UTF8ToString(key)) || ''; } catch (e) { }
    var size = lengthBytesUTF8(json) + 1, at = _malloc(size);
    stringToUTF8(json, at, size);
    return at;
  },
});
