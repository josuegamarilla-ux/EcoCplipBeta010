'use strict';
/* =========================================================
   cloud.js — recursos en la nube de ecoclipspro.ecole.com.ar
   Estructura esperada en el servidor:
     https://ecoclipspro.ecole.com.ar/recursos/<tipo>/index.json
     https://ecoclipspro.ecole.com.ar/recursos/<tipo>/upload/<archivo>
   <tipo> = biblioteca | musica | efectos-sonidos | filtros | stickers
   index.json = [ { name, file, type, duration?, mood?, bpm?, thumb?, css? } ]
   type = "image" | "video" | "audio"
   ========================================================= */

const CLOUD_BASE = 'https://ecoclipspro.ecole.com.ar/recursos';
const CLOUD_TYPES = ['biblioteca', 'musica', 'efectos-sonidos', 'filtros', 'stickers'];

/* Caché de listas por tipo (se refresca con CLOUD.reload) */
const CLOUD = { list: {}, pending: {}, reload: false };

function cloudUrl(kind, it) {
  const file = String(it.file || '').replace(/^\/+/, '');
  return `${CLOUD_BASE}/${kind}/upload/${encodeURIComponent(file)}`;
}

/* Devuelve el array de recursos de un tipo, o [] si falla / no existe */
async function fetchCloudList(kind, force = false) {
  if (!CLOUD_TYPES.includes(kind)) return [];
  if (!force && CLOUD.list[kind]) return CLOUD.list[kind];
  if (CLOUD.pending[kind]) return CLOUD.pending[kind];
  CLOUD.pending[kind] = (async () => {
    try {
      const r = await fetch(`${CLOUD_BASE}/${kind}/index.json?_=${Date.now()}`, { cache: 'no-store' });
      if (!r.ok) throw new Error('HTTP ' + r.status);
      const arr = await r.json();
      const list = Array.isArray(arr) ? arr.filter(x => x && x.file) : [];
      CLOUD.list[kind] = list;
      return list;
    } catch (e) {
      console.warn('Nube [' + kind + ']:', e);
      CLOUD.list[kind] = [];
      return [];
    } finally {
      delete CLOUD.pending[kind];
    }
  })();
  return CLOUD.pending[kind];
}

/* Descarga un recurso de la nube y lo registra como medio local */
async function addCloudMedia(kind, it, opts = {}) {
  if (!it || !it.file) return toast('Recurso inválido');
  const url = it.url || cloudUrl(kind, it);
  const type = it.type || (kind === 'musica' || kind === 'efectos-sonidos' ? 'audio' : 'image');
  try {
    toast('Descargando ' + (it.name || 'recurso') + '…');
    const r = await fetch(url);
    if (!r.ok) return toast('No se pudo descargar ' + (it.name || it.file) + ' (' + r.status + ')');
    const blob = await r.blob();
    const m = registerMedia({ name: it.name || it.file, type, folder: 'cloud', cloudId: `${kind}/${it.file}` }, blob);
    await m.readyP;
    if (it.css) m.cloudCss = it.css;                     // por si es un filtro/overlay con CSS
    if (type === 'audio') addMediaClip(m, { start: opts.start ?? S.t });
    else addMediaClip(m, { start: opts.start, overlay: opts.overlay });
    toast('Añadido: ' + (it.name || it.file));
    return m;
  } catch (e) {
    console.warn('Nube add:', e);
    toast('Error al descargar ' + (it.name || it.file));
    return null;
  }
}

/* Render HTML de tarjetas de un tipo de recurso en la nube */
function cloudCardsHTML(kind, list) {
  if (!list || !list.length) {
    return `<p class="hint">No hay recursos en la nube para <b>${esc(kind)}</b> (o el servidor no responde).</p>`;
  }
  const audio = kind === 'musica' || kind === 'efectos-sonidos';
  if (audio) {
    return `<div class="list">${list.map((it, i) => `
      <div class="lrow">
        <button class="icon-btn" data-cloud-preview="${kind}|${i}" title="Escuchar">${ic('play')}</button>
        <div class="ltx"><b>${esc(it.name || it.file)}</b>
          <small>${it.mood ? esc(it.mood) + ' · ' : ''}${it.bpm ? it.bpm + ' BPM · ' : ''}${it.duration ? fmtDur(+it.duration) : ''}</small></div>
        <button class="icon-btn" data-cloud-add="${kind}|${i}" title="Añadir">${ic('plus')}</button>
      </div>`).join('')}</div>`;
  }
  return `<div class="grid">${list.map((it, i) => `
    <div class="card" data-cloud-card="${kind}|${i}">
      <div class="th" style="${it.thumb ? `background-image:url(${esc(it.thumb)})` : ''}">${it.type === 'video' ? ic('film') : (it.type === 'audio' ? ic('audio') : '')}</div>
      ${it.duration ? `<span class="badge">${fmtDur(+it.duration)}</span>` : ''}
      <button class="add" data-cloud-add="${kind}|${i}" title="Añadir">${ic('plus')}</button>
      <div class="nm">${esc(it.name || it.file)}</div>
    </div>`).join('')}</div>`;
}

/* Carga y pinta un contenedor con los recursos de un tipo */
async function renderCloudInto(container, kind, force = false) {
  if (!container) return;
  container.innerHTML = `<p class="hint">Cargando recursos de la nube…</p>`;
  const list = await fetchCloudList(kind, force);
  container.innerHTML = cloudCardsHTML(kind, list);
  // Preview de audio (reutiliza el patrón de previewLib)
  container.querySelectorAll('[data-cloud-preview]').forEach(btn => {
    btn.onclick = async () => {
      const [k, i] = btn.dataset.cloudPreview.split('|');
      const it = (CLOUD.list[k] || [])[+i]; if (!it) return;
      if (window._cloudPrev && window._cloudPrev._id === k + '|' + i) {
        window._cloudPrev.pause(); window._cloudPrev = null; btn.innerHTML = ic('play'); return;
      }
      if (window._cloudPrev) window._cloudPrev.pause();
      const r = await fetch(it.url || cloudUrl(k, it)); if (!r.ok) return toast('No se pudo reproducir');
      const blob = await r.blob();
      const a = new Audio(URL.createObjectURL(blob)); a._id = k + '|' + i;
      window._cloudPrev = a; btn.innerHTML = ic('pause');
      a.onended = () => { btn.innerHTML = ic('play'); window._cloudPrev = null; };
      a.play().catch(() => {});
    };
  });
  // Añadir
  container.querySelectorAll('[data-cloud-add]').forEach(btn => {
    btn.onclick = async () => {
      const [k, i] = btn.dataset.cloudAdd.split('|');
      const it = (CLOUD.list[k] || [])[+i]; if (!it) return;
      btn.innerHTML = '…';
      await addCloudMedia(k, it);
      btn.innerHTML = ic('plus');
    };
  });
}

/* Bloque HTML reutilizable para meter en LIB */
function cloudBlock(kind, title = 'En la nube') {
  return `<div class="sub">${title}</div><div id="cloud-${kind}" class="cloud-block"></div>`;
}

/* Carga perezosa: cuando aparece un #cloud-<kind> en el DOM, lo rellena */
function initCloudObserver() {
  const load = (el) => {
    const kind = el.id.replace(/^cloud-/, '');
    if (!kind) return;
    if (!el.dataset.loaded || CLOUD.reload) {
      el.dataset.loaded = '1';
      renderCloudInto(el, kind, CLOUD.reload);
    }
  };
  // Cualquier .cloud-block que ya exista
  $$('.cloud-block').forEach(load);
  // Observer para los que se creen después (renderLib los recrea)
  if (window.MutationObserver) {
    const mo = new MutationObserver(muts => {
      for (const mu of muts) for (const n of mu.addedNodes) {
        if (n.nodeType !== 1) continue;
        if (n.classList && n.classList.contains('cloud-block')) load(n);
        const inner = n.querySelectorAll && n.querySelectorAll('.cloud-block');
        if (inner) inner.forEach(load);
      }
    });
    mo.observe(document.body, { childList: true, subtree: true });
  }
}

/* Para botones "Recargar nube" si los querés */
async function reloadCloud(kind) {
  CLOUD.reload = true;
  CLOUD.list[kind] = null;
  const el = document.getElementById('cloud-' + kind);
  if (el) { el.dataset.loaded = ''; renderCloudInto(el, kind, true); }
  CLOUD.reload = false;
}

document.addEventListener('DOMContentLoaded', () => { setTimeout(initCloudObserver, 300); });