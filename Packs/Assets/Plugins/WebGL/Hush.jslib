// A page that is out of sight is not drawn, so the game cannot stop its music by itself. This does it, and goes on when the page is back.
mergeInto(LibraryManager.library, {
  HushWhenHidden: function () {
    document.addEventListener('visibilitychange', function () {
      var ear = typeof WEBAudio !== 'undefined' && WEBAudio.audioContext;
      if (ear) { if (document.hidden) ear.suspend(); else ear.resume(); }
    });
  },
});
