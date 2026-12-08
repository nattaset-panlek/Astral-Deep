import { Vector3, type Mesh } from 'three';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
import { compat, findSocket, validateCatalog } from './core/catalog';
import { obbs } from './core/collide';
import { checkFbx } from './core/fbxcheck';
import { buildPool } from './core/pool';
import { generate, rerollSubtree } from './core/generator';
import { attach, clone, overlaps, parseLayout, removeSubtree, replacePart, resolve } from './core/layout';
import type { Catalog, GenSettings, Layout, Tier } from './core/types';
import { buildGroup, skinMaterials, View, type MeshEntry, type Pick } from './view';

const $ = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;
const esc = (s: string) => s.replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]!);
const short = (id: string) => id.replace(/^PART_/, '');

let cat: Catalog;
let partsFolder = '';
let layoutsDir = '';
let presetsDir = '';
let filePath: string | null = null;
let layout: Layout = { version: 1, name: 'Empty', seed: 1, settings: { tier: 'M', allowAdapters: false }, nodes: [] };
let selected: string | null = null;
let undo: Layout[] = [];
let redo: Layout[] = [];
let rerollCount = 0;
const meshes = new Map<string, MeshEntry>();
let catalogWarnings: string[] = [];
const view = new View($('view'));

// ---------- data ----------
async function loadMeshes(): Promise<void> {
  meshes.clear();
  const loader = new FBXLoader();
  for (const [id, part] of Object.entries(cat.parts)) {
    const buf = await window.forge.readMesh(partsFolder, part.mesh);
    if (!buf) { meshes.set(id, { obj: null, scale: 1, warnings: [], tris: 12 }); continue; }
    try {
      const obj = loader.parse(buf.buffer.slice(buf.byteOffset, buf.byteOffset + buf.byteLength) as ArrayBuffer, '');
      const chk = checkFbx(id, part, obj);
      let tris = 0;
      obj.traverse((o) => {
        const m = o as Mesh;
        if (m.isMesh) tris += (m.geometry.index?.count ?? m.geometry.getAttribute('position').count) / 3;
      });
      skinMaterials(obj);
      meshes.set(id, { obj, scale: chk.scale, warnings: chk.warnings, tris });
    } catch (e) {
      meshes.set(id, { obj: null, scale: 1, warnings: [`${id}: cannot read FBX (${(e as Error).message})`], tris: 12 });
    }
  }
}

async function loadCatalog(text: string): Promise<void> {
  cat = JSON.parse(text) as Catalog;
  catalogWarnings = validateCatalog(cat);
  $('theme').innerHTML = Object.keys(cat.themes ?? {}).map((t) => `<option>${esc(t)}</option>`).join('');
}

// ---------- state ----------
function commit(next: Layout, fit = false): void {
  undo.push(layout);
  if (undo.length > 100) undo.shift();
  redo = [];
  layout = next;
  if (selected && !layout.nodes.some((n) => n.id === selected)) selected = null;
  refresh(fit);
}

function settings(): GenSettings {
  return {
    tier: $<HTMLSelectElement>('tier').value as Tier,
    allowAdapters: $<HTMLInputElement>('adapters').checked,
    theme: $<HTMLSelectElement>('theme').value || 'mixed',
  };
}

function refresh(fit = false): void {
  const { placed, warnings } = resolve(cat, layout);
  view.show(buildGroup(cat, layout, placed, meshes, { sockets: $<HTMLInputElement>('showsock').checked, selected }), fit);
  $<HTMLSelectElement>('tier').value = layout.settings.tier;
  $<HTMLInputElement>('adapters').checked = layout.settings.allowAdapters;
  $<HTMLSelectElement>('theme').value = layout.settings.theme ?? 'mixed';

  const lo = new Vector3(1e9, 1e9, 1e9), hi = new Vector3(-1e9, -1e9, -1e9);
  let tris = 0;
  for (const [, p] of placed) {
    tris += meshes.get(p.node.part)?.tris ?? 12;
    for (const o of obbs(p.part, p.world, 0)) for (const s of [-1, 1]) for (const t of [-1, 1]) for (const u of [-1, 1]) {
      const c = o.c.clone().addScaledVector(o.a[0], s * o.h[0]).addScaledVector(o.a[1], t * o.h[1]).addScaledVector(o.a[2], u * o.h[2]);
      lo.min(c); hi.max(c);
    }
  }
  const size = placed.size ? hi.sub(lo) : new Vector3();
  const meshWarn = [...meshes.values()].flatMap((m) => m.warnings);
  const all = [...catalogWarnings, ...warnings, ...overlaps(placed), ...meshWarn];
  $('status').innerHTML = `<span>${esc(layout.name)}${filePath ? '' : ' (unsaved)'}</span><span>parts ${placed.size}</span>` +
    `<span>tris ${tris}</span><span>bounds ${size.x.toFixed(0)} × ${size.y.toFixed(0)} × ${size.z.toFixed(0)} m</span>` +
    `<span style="color:${all.length ? '#e8c765' : '#7bd89a'}">${all.length} warnings</span>` +
    `<span>seed ${layout.seed}</span><span>${esc(partsFolder)}</span>`;
  $<HTMLButtonElement>('undo').disabled = !undo.length;
  $<HTMLButtonElement>('redo').disabled = !redo.length;
  renderLeft();
  renderRight(all, placed.size);
}

// ---------- panels ----------
function renderLeft(): void {
  const rows = Object.entries(cat.parts).map(([id, p]) => {
    const m = meshes.get(id);
    const badge = !m?.obj ? '<span class="badge">no mesh</span>'
      : m.warnings.length ? '<span class="badge warn" title="' + esc(m.warnings.join('\n')) + '">check</span>'
        : `<span class="badge ok">${m.tris} tris</span>`;
    return `<div class="part" data-part="${id}" title="${esc((p.note ?? '') + '\nDouble-click: start a new layout with this part as root')}">` +
      `<span>${short(id)}<br><small>${p.size.join('×')} · ${p.category}</small></span>${badge}</div>`;
  });
  $('left').innerHTML = `<h4>Catalog (${rows.length})</h4>${rows.join('')}`;
}

function renderRight(all: string[], count: number): void {
  const n = selected ? layout.nodes.find((x) => x.id === selected) : null;
  let h = `<h4>Layout</h4><div class="kv">${esc(layout.name)} · ${count} parts · tier ${layout.settings.tier}</div>` +
    (layout.description ? `<div class="kv">${esc(layout.description)}</div>` : '');
  if (n) {
    const part = cat.parts[n.part];
    const opts = Object.keys(cat.parts)
      .filter((id) => {
        if (id === n.part) return false;
        const parent = n.parent ? layout.nodes.find((x) => x.id === n.parent) : null;
        const ps = parent && n.parentSocket ? findSocket(cat.parts[parent.part], n.parentSocket) : null;
        return !ps || cat.parts[id].sockets.some((s) => compat(cat, ps.type, s.type) !== 'no');
      })
      .map((id) => `<option value="${id}">${short(id)}</option>`).join('');
    h += `<h4>Selected ${n.id}</h4><div><b>${short(n.part)}</b></div>` +
      `<div class="kv">${part.size.join('×')} m · ${n.parent ? `on ${n.parent}.${n.parentSocket} via ${n.socket}` : 'root'}</div>` +
      (n.parent ? `<div class="row">roll ${n.roll ?? 0}° <button data-act="roll-">−90</button><button data-act="roll+">+90</button></div>` : '') +
      `<div class="row"><select id="repl"><option value="">Replace with…</option>${opts}</select></div>` +
      `<div class="row"><button data-act="reroll">Re-roll below</button>` +
      (n.parent ? '<button data-act="del">Delete subtree</button>' : '') + '</div>';
  } else {
    h += '<div class="kv">Click a part to select it. Click a green cone (open socket) to attach a part.</div>';
  }
  h += `<h4>Warnings (${all.length})</h4>` + (all.length ? all.map((w) => `<div class="${/overlap|cannot|unknown|missing/.test(w) ? 'errline' : 'warnline'}">${esc(w)}</div>`).join('') : '<div class="kv">none</div>');
  $('right').innerHTML = h;
}

function showMenu(x: number, y: number, nodeId: string, socketName: string): void {
  const node = layout.nodes.find((n) => n.id === nodeId)!;
  const ps = findSocket(cat.parts[node.part], socketName)!;
  const items: string[] = [];
  for (const [id, part] of Object.entries(cat.parts)) {
    for (const cs of part.sockets) {
      const c = compat(cat, ps.type, cs.type);
      if (c === 'no') continue;
      items.push(`<div class="${c}" data-attach="${id}|${cs.name}">${short(id)} · ${cs.name}${c === 'adapter' ? ' ⚠ size mismatch' : ''}</div>`);
    }
  }
  const m = $('menu');
  m.innerHTML = `<header>${nodeId}.${socketName} (${ps.type})</header>${items.join('')}`;
  m.dataset.node = nodeId;
  m.dataset.socket = socketName;
  m.style.display = 'block';
  m.style.left = `${Math.min(x, innerWidth - 270)}px`;
  m.style.top = `${Math.min(y, innerHeight - 320)}px`;
}
const hideMenu = () => { $('menu').style.display = 'none'; };

view.onPick = (p: Pick) => {
  hideMenu();
  if (p?.kind === 'socket') showMenu(p.x, p.y, p.nodeId, p.socket);
  else { selected = p?.kind === 'node' ? p.id : null; refresh(); }
};

// ---------- actions ----------
function newRoot(partId: string): void {
  filePath = null;
  commit({ version: 1, name: `New ${short(partId)}`, seed: layout.seed, settings: settings(), nodes: [{ id: 'n0', part: partId }] }, true);
}

function doGenerate(seed: number): void {
  filePath = null;
  commit(generate(cat, seed, settings()), true);
}

function doVariants(): void {
  const seed0 = +$<HTMLInputElement>('seed').value || 1;
  const box = $('variants');
  box.innerHTML = '';
  for (let i = 0; i < 8; i++) {
    const lay = generate(cat, seed0 + i, settings());
    const { placed } = resolve(cat, lay);
    const url = view.thumbnail(buildGroup(cat, lay, placed, meshes, { sockets: false }));
    const fig = document.createElement('figure');
    fig.innerHTML = `<img src="${url}"><figcaption>seed ${seed0 + i} · ${lay.nodes.length} parts</figcaption>`;
    fig.onclick = () => {
      $<HTMLInputElement>('seed').value = String(seed0 + i);
      filePath = null;
      commit(lay, true);
      box.querySelectorAll('figure').forEach((f) => f.classList.remove('cur'));
      fig.classList.add('cur');
    };
    box.append(fig);
  }
  box.classList.add('on');
}

/** Turn file text into a station; a seed-only spec is generated here. */
function readStation(text: string): Layout {
  const l = parseLayout(cat, text);
  return l.nodes.length ? l : { ...generate(cat, l.seed, l.settings), name: l.name };
}

function show(text: string, file: string | null): void {
  const l = readStation(text);
  filePath = file;
  selected = null;
  $<HTMLInputElement>('seed').value = String(l.seed || 1);
  commit(l, true);
}

async function loadLayoutFile(file: string): Promise<void> {
  show(await window.forge.readText(file), file);
}

let library: LibraryFile[] = [];
async function refreshLibrary(): Promise<void> {
  const lib = await window.forge.library();
  library = [...lib.presets, ...lib.custom];
  const options = (files: LibraryFile[], offset: number) => files.map((f, i) => {
    let name = f.file.split(/[\\/]/).pop()!;
    try { const l = JSON.parse(f.text); name = `${l.name} (${l.settings?.tier ?? '?'})`; } catch { /* listed by file name */ }
    return `<option value="${offset + i}">${esc(name)}</option>`;
  }).join('');
  $('library').innerHTML = '<option value="">Library…</option>' +
    `<optgroup label="Fixed presets">${options(lib.presets, 0)}</optgroup>` +
    `<optgroup label="My stations (custom / imported)">${options(lib.custom, lib.presets.length)}</optgroup>`;
}

async function importFiles(files: FileList): Promise<void> {
  const errors: string[] = [];
  let last: { text: string; file: string } | null = null;
  for (const f of files) {
    try {
      const text = await f.text();
      readStation(text); // reject before it reaches the library
      last = { text, file: await window.forge.addToLibrary(f.name, text) };
    } catch (e) { errors.push(`${f.name}: ${(e as Error).message}`); }
  }
  await refreshLibrary();
  if (last) show(last.text, last.file);
  if (errors.length) alert(`Not imported:\n${errors.join('\n')}`);
}

async function save(as: boolean): Promise<void> {
  // "Save" never overwrites a fixed preset; editing one and saving makes a custom copy.
  let f = filePath?.startsWith(presetsDir) ? null : filePath;
  if (as || !f) f = await window.forge.saveDialog(layoutsDir, `${layout.name.replace(/[^\p{L}\p{N}_-]+/gu, '_')}.station.json`);
  if (!f) return;
  await window.forge.writeText(f, JSON.stringify(layout, null, 1));
  filePath = f;
  await refreshLibrary();
  refresh();
}

/** Write the game's station library (presets + `count` random stations per theme and tier). */
async function exportPool(file: string, count: number): Promise<string> {
  const presets = (await window.forge.library()).presets.map((f) => ({
    id: f.file.split(/[\\/]/).pop()!.replace('.station.json', ''),
    ...parseLayout(cat, f.text),
  }));
  const { pool, short } = buildPool(cat, presets, count);
  await window.forge.writeText(file, JSON.stringify(pool));
  return `${pool.stations.length} stations + ${presets.length} presets -> ${file}` + (short.length ? `\nNot enough distinct stations: ${short.join(', ')}` : '');
}

async function reloadAll(): Promise<void> {
  const init = await window.forge.init();
  await loadCatalog(init.catalog);
  partsFolder = init.partsFolder;
  await loadMeshes();
  refresh();
}

// ---------- wiring ----------
$('gen').onclick = () => doGenerate(+$<HTMLInputElement>('seed').value || 1);
$('rand').onclick = () => { const s = Math.floor(Math.random() * 1e6); $<HTMLInputElement>('seed').value = String(s); doGenerate(s); };
$('vars').onclick = doVariants;
$('undo').onclick = () => { const p = undo.pop(); if (p) { redo.push(layout); layout = p; refresh(); } };
$('redo').onclick = () => { const p = redo.pop(); if (p) { undo.push(layout); layout = p; refresh(); } };
const fail = (e: unknown) => alert((e as Error).message);
$('open').onclick = async () => { const f = await window.forge.openDialog(layoutsDir); if (f) await loadLayoutFile(f).catch(fail); };
$('library').onchange = () => {
  const el = $<HTMLSelectElement>('library');
  const f = el.value ? library[+el.value] : undefined;
  el.value = '';
  if (f) try { show(f.text, f.file); } catch (e) { fail(e); }
};
$('import').onclick = () => $('importfile').click();
$('export').onclick = async () => {
  const count = Math.min(100, Math.max(1, Math.floor(+$<HTMLInputElement>('poolcount').value) || 20));
  const f = await window.forge.saveDialog(`${partsFolder}/../Data`, 'StationPool.json');
  if (f) await exportPool(f, count).then(alert, fail);
};
$('importfile').onchange = async () => {
  const el = $<HTMLInputElement>('importfile');
  if (el.files?.length) await importFiles(el.files);
  el.value = '';
};
document.addEventListener('dragover', (e) => e.preventDefault());
document.addEventListener('drop', (e) => {
  e.preventDefault();
  if (e.dataTransfer?.files.length) void importFiles(e.dataTransfer.files);
});
$('save').onclick = () => void save(false);
$('saveas').onclick = () => void save(true);
$('folder').onclick = async () => { const f = await window.forge.chooseFolder(); if (f) { partsFolder = f; await reloadAll(); } };
$('reload').onclick = () => void reloadAll();
$('fit').onclick = () => view.fit();
$('showsock').onchange = () => refresh();
$('tier').onchange = () => { layout = { ...layout, settings: settings() }; };
$('theme').onchange = () => { layout = { ...layout, settings: settings() }; };
$('adapters').onchange = () => { layout = { ...layout, settings: settings() }; };

$('left').ondblclick = (e) => {
  const el = (e.target as HTMLElement).closest<HTMLElement>('[data-part]');
  if (el) newRoot(el.dataset.part!);
};
$('menu').onclick = (e) => {
  const el = (e.target as HTMLElement).closest<HTMLElement>('[data-attach]');
  if (!el) return;
  const [part, sock] = el.dataset.attach!.split('|');
  const m = $('menu');
  commit(attach(layout, m.dataset.node!, m.dataset.socket!, part, sock));
  hideMenu();
};
$('right').onclick = (e) => {
  const act = (e.target as HTMLElement).dataset.act;
  const n = selected ? layout.nodes.find((x) => x.id === selected) : null;
  if (!act || !n) return;
  if (act === 'roll-' || act === 'roll+') {
    const next = clone(layout);
    const t = next.nodes.find((x) => x.id === n.id)!;
    t.roll = (((t.roll ?? 0) + (act === 'roll+' ? 90 : -90)) % 360 + 360) % 360;
    commit(next);
  } else if (act === 'del') commit(removeSubtree(layout, n.id));
  else if (act === 'reroll') commit(rerollSubtree(cat, layout, n.id, ++rerollCount));
};
$('right').onchange = (e) => {
  const t = e.target as HTMLSelectElement;
  if (t.id !== 'repl' || !t.value || !selected) return;
  const r = replacePart(cat, layout, selected, t.value);
  commit(r.layout);
};
document.addEventListener('keydown', (e) => {
  if ((e.target as HTMLElement).tagName === 'INPUT') return;
  if (e.ctrlKey && e.key === 'z') $('undo').click();
  else if (e.ctrlKey && e.key === 'y') $('redo').click();
  else if (e.key === 'F5') { e.preventDefault(); void reloadAll(); }
  else if (e.key === 'Delete' && selected && layout.nodes.find((n) => n.id === selected)?.parent) commit(removeSubtree(layout, selected));
  else if (e.key === 'Escape') hideMenu();
});

// dev/automation hook (used by --script in electron/main.cjs)
(window as unknown as Record<string, unknown>).__sf = {
  select: (id: string | null) => { selected = id; refresh(); },
  openMenu: showMenu,
  /** Clean PNG of the current station for previews; dir is the camera direction from the centre. */
  shot: (w: number, h: number, dir?: [number, number, number]) =>
    view.thumbnail(buildGroup(cat, layout, resolve(cat, layout).placed, meshes, { sockets: false }), w, h, dir),
  load: loadLayoutFile,
  exportPool,
  state: () => JSON.stringify({ nodes: layout.nodes, selected, undo: undo.length, redo: redo.length }),
};

// ---------- start ----------
(async () => {
  const init = await window.forge.init();
  await loadCatalog(init.catalog);
  partsFolder = init.partsFolder;
  layoutsDir = init.layoutsDir;
  presetsDir = init.presetsDir;
  await loadMeshes();
  await refreshLibrary();
  refresh();
  const a = init.args;
  if (a.open) await loadLayoutFile(a.open);
  else if (a.seed) { $<HTMLInputElement>('seed').value = a.seed; doGenerate(+a.seed); }
  if (a.variants) doVariants();
  window.forge.ready();
})().catch((e) => { document.body.insertAdjacentHTML('beforeend', `<pre style="color:#f88;position:fixed;top:40px;left:10px">${esc(String(e?.stack ?? e))}</pre>`); window.forge.ready(); });
