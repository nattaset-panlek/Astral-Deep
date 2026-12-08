const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('forge', {
  init: () => ipcRenderer.invoke('init'),
  readMesh: (folder, mesh) => ipcRenderer.invoke('mesh:read', folder, mesh),
  readText: (file) => ipcRenderer.invoke('text:read', file),
  writeText: (file, text) => ipcRenderer.invoke('text:write', file, text),
  openDialog: (dir) => ipcRenderer.invoke('dialog:open', dir),
  saveDialog: (dir, name) => ipcRenderer.invoke('dialog:save', dir, name),
  chooseFolder: () => ipcRenderer.invoke('dialog:folder'),
  library: () => ipcRenderer.invoke('library'),
  addToLibrary: (name, text) => ipcRenderer.invoke('library:add', name, text),
  ready: () => ipcRenderer.send('ready'),
});
