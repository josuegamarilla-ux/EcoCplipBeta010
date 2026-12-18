'use strict';
/* Arranque del editor. Lee ?id= para cargar el proyecto. */
(async () => {
  fillIcons();
  $('#keysList').innerHTML = SHORTCUTS.map(([a, b]) => `<span>${a}</span><span><kbd>${b}</kbd></span>`).join('');
  $('#ratioSel').innerHTML = Object.keys(RATIOS).map(r => `<option value="${r}">${r}</option>`).join('');
  try { await IDB.open(); } catch (e) { IDB.ok = false; }
  S.tracks = [mainTrackObj()];
  initTimeline();
  initPanels();
  bindApp();
  renderResTabs(); renderLib();
  updPlayBtn();

  const params = new URLSearchParams(location.search);
  const id = params.get('id');
  
  if (id) {
    await loadProject(id);
  } else {
    S.view = 'editor';
    document.getElementById('editor').hidden = false;
    if (typeof showEditor === 'function') showEditor();
  }

  // EL ARREGLO CRÍTICO: arrancar el bucle de dibujo y video
  requestAnimationFrame(loop);
})();