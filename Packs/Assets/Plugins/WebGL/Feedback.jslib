// The feedback form is part of the page, not of the game (feedback.js beside index.html). These two let the game ask for it.
mergeInto(LibraryManager.library, {
  FeedbackReady: function () { return window.Feedback && window.Feedback.ready ? 1 : 0; },
  FeedbackOpen: function (place) {
    window.Feedback.open({ place: UTF8ToString(place) }, function () { SendMessage('Main Camera', 'FeedbackClosed'); });
  },
});
