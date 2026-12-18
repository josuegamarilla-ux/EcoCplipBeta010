'use strict';
(async () => {
  fillIcons();
  try { await IDB.open(); } catch (e) { IDB.ok = false; }
  S.tracks = [mainTrackObj()];
  initHome();
  await renderHome();
  document.addEventListener('pointerdown', e => {
    if (!e.target.closest('.menu-pop,#menuPop')) hideMenus();
  });
})();