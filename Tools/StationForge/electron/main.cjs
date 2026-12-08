const { app, BrowserWindow, ipcMain, dialog } = require('electron');
const fs = require('node:fs');
const path = require('node:path');

const dataDir = app.isPackaged ? path.join(process.resourcesPath, 'data') : path.join(__dirname, '..', 'data');
const cfgFile = () => path.join(app.getPath('userData'), 'config.json');
const FALLBACK_PARTS = 'D:\\Game Project\\Astral Deep RENEW\\Assets\\Addressable\\Stations';
const DEV_PARTS = path.join(__dirname, '..', '..', '..', 'Assets', 'Addressable', 'Stations');

// dev flags for automation: --open <layout.json> --seed <n> --variants --screenshot <png>
const flag = (n) => { const i = process.argv.indexOf(`--${n}`); return i < 0 ? null : (process.argv[i + 1] ?? true); };
const args = { open: flag('open'), seed: flag('seed'), variants: flag('variants') !== null, screenshot: flag('screenshot'), script: flag('script') };

function readCfg() {
  try { return JSON.parse(fs.readFileSync(cfgFile(), 'utf8')); } catch { return {}; }
}
function partsFolder() {
  const c = readCfg().partsFolder;
  return [c, DEV_PARTS, FALLBACK_PARTS].find((p) => p && fs.existsSync(p)) ?? c ?? DEV_PARTS;
}

let win;
function createWindow() {
  win = new BrowserWindow({
    width: 1500, height: 900, backgroundColor: '#0b0d12', title: 'StationForge',
    webPreferences: { preload: path.join(__dirname, 'preload.cjs'), contextIsolation: true, nodeIntegration: false },
  });
  win.setMenuBarVisibility(false);
  win.loadFile(path.join(__dirname, '..', 'dist', 'index.html'));
}

// Presets ship with the app; custom stations live in userData so a rebuild never deletes them.
const presetsDir = path.join(dataDir, 'layouts');
const customDir = () => path.join(app.getPath('userData'), 'stations');
const listDir = (dir) => (fs.existsSync(dir) ? fs.readdirSync(dir) : [])
  .filter((f) => f.endsWith('.json'))
  .map((f) => ({ file: path.join(dir, f), text: fs.readFileSync(path.join(dir, f), 'utf8') }));

ipcMain.handle('library', () => ({ presets: listDir(presetsDir), custom: listDir(customDir()) }));
// Copy an imported station into the custom folder without overwriting an existing one.
ipcMain.handle('library:add', (_e, name, text) => {
  const base = path.basename(String(name)).replace(/(\.station)?\.json$/i, '').replace(/[^\p{L}\p{N}_-]+/gu, '_') || 'station';
  fs.mkdirSync(customDir(), { recursive: true });
  let file = path.join(customDir(), `${base}.station.json`);
  for (let i = 2; fs.existsSync(file); i++) file = path.join(customDir(), `${base}_${i}.station.json`);
  fs.writeFileSync(file, text, 'utf8');
  return file;
});

ipcMain.handle('init', () => ({
  args,
  partsFolder: partsFolder(),
  catalog: fs.readFileSync(path.join(dataDir, 'catalog.json'), 'utf8'),
  layoutsDir: (fs.mkdirSync(customDir(), { recursive: true }), customDir()),
  presetsDir,
}));

ipcMain.handle('mesh:read', (_e, folder, mesh) => {
  const full = path.resolve(folder, mesh);
  if (!full.startsWith(path.resolve(folder)) || !fs.existsSync(full)) return null;
  return fs.readFileSync(full);
});

ipcMain.handle('text:read', (_e, file) => fs.readFileSync(file, 'utf8'));
ipcMain.handle('text:write', (_e, file, text) => { fs.writeFileSync(file, text, 'utf8'); return true; });

ipcMain.handle('dialog:open', async (_e, dir) => {
  const r = await dialog.showOpenDialog(win, { defaultPath: dir, filters: [{ name: 'Station layout', extensions: ['json'] }], properties: ['openFile'] });
  return r.canceled ? null : r.filePaths[0];
});
ipcMain.handle('dialog:save', async (_e, dir, name) => {
  fs.mkdirSync(dir, { recursive: true });
  const r = await dialog.showSaveDialog(win, { defaultPath: path.join(dir, name), filters: [{ name: 'Station file', extensions: ['json'] }] });
  return r.canceled ? null : r.filePath;
});
ipcMain.handle('dialog:folder', async () => {
  const r = await dialog.showOpenDialog(win, { properties: ['openDirectory'], defaultPath: partsFolder() });
  if (r.canceled) return null;
  fs.mkdirSync(path.dirname(cfgFile()), { recursive: true });
  fs.writeFileSync(cfgFile(), JSON.stringify({ ...readCfg(), partsFolder: r.filePaths[0] }));
  return r.filePaths[0];
});

ipcMain.on('ready', async () => {
  if (args.script) {
    const out = await win.webContents.executeJavaScript(fs.readFileSync(args.script, 'utf8'));
    console.log('SCRIPT RESULT', JSON.stringify(out));
  }
  if (!args.screenshot) return;
  await new Promise((r) => setTimeout(r, 1200));
  const img = await win.webContents.capturePage();
  fs.writeFileSync(args.screenshot, img.toPNG());
  app.quit();
});

app.whenReady().then(createWindow);
app.on('window-all-closed', () => app.quit());
