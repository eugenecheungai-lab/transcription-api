const { contextBridge, ipcRenderer, webUtils } = require('electron');

contextBridge.exposeInMainWorld('transcriptionClient', {
  getPathForFile(file) {
    if (!file || !(file instanceof File)) return null;
    return webUtils.getPathForFile(file);
  },
  transcribe(filePath, apiBase, openAiApiKey) {
    return ipcRenderer.invoke('transcribe', { filePath, apiBase, openAiApiKey });
  },
  openFile(filePath) {
    return ipcRenderer.invoke('open-file', filePath);
  },
  revealFile(filePath) {
    return ipcRenderer.invoke('reveal-file', filePath);
  },
});
