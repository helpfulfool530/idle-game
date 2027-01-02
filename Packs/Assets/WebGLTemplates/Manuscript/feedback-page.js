// Opens the form at once on feedback.html. Whatever stands in the address is shown and sent as plain words, and the intake checks it again.
const after = document.getElementById('after'), said = new URLSearchParams(location.search);
if (!Feedback.ready) after.textContent = 'The feedback box is not open yet. Please try again later.';
else Feedback.open({ place: said.get('place') || '', revision: said.get('revision') || '', screen: said.get('screen') || '' }, () => { after.textContent = 'You can close this page and go back to the game.'; });
