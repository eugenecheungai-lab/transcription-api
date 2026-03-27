const { app, BrowserWindow, ipcMain, shell } = require('electron');
const path = require('path');
const fs = require('fs');
const axios = require('axios');
const FormData = require('form-data');

const DEFAULT_API_BASE = 'http://127.0.0.1:5088';

function createWindow() {
  const win = new BrowserWindow({
    width: 520,
    height: 520,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
    },
  });

  win.loadFile('index.html');
}

app.whenReady().then(createWindow);

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});

app.on('activate', () => {
  if (BrowserWindow.getAllWindows().length === 0) createWindow();
});

ipcMain.handle('transcribe', async (_event, { filePath, apiBase, openAiApiKey }) => {
  const base = (apiBase || DEFAULT_API_BASE).replace(/\/$/, '');
  const url = `${base}/v1/transcribe`;

  const form = new FormData();
  form.append('file', fs.createReadStream(filePath), path.basename(filePath));
  form.append('backend', 'cloud');

  const headers = { ...form.getHeaders() };
  if (openAiApiKey && String(openAiApiKey).trim()) {
    headers['X-OpenAI-Api-Key'] = String(openAiApiKey).trim();
  }

  let res;
  try {
    res = await axios.post(url, form, {
      headers,
      maxBodyLength: Infinity,
      maxContentLength: Infinity,
      validateStatus: () => true,
    });
  } catch (err) {
    throw new Error(err.message || 'Network error calling API');
  }

  if (res.status < 200 || res.status >= 300) {
    const body = res.data;
    const detail =
      typeof body === 'object' && body !== null
        ? body.detail || body.title || JSON.stringify(body)
        : String(body || res.statusText);
    throw new Error(detail || `HTTP ${res.status}`);
  }

  const data = res.data;
  const text = typeof data.text === 'string' ? data.text : '';

  const parsed = path.parse(filePath);
  const outputPath = path.join(parsed.dir, `${parsed.name}.transcript.txt`);
  await fs.promises.writeFile(outputPath, text, 'utf8');

  return { outputPath, preview: text.slice(0, 500) };
});

ipcMain.handle('open-file', async (_event, filePath) => {
  const err = await shell.openPath(filePath);
  if (err) throw new Error(err);
});

ipcMain.handle('reveal-file', async (_event, filePath) => {
  shell.showItemInFolder(filePath);
});
