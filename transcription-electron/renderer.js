const dropzone = document.getElementById('dropzone');
const fileInput = document.getElementById('fileInput');
const dropLabel = document.getElementById('dropLabel');
const statusEl = document.getElementById('status');
const previewEl = document.getElementById('preview');
const apiBaseEl = document.getElementById('apiBase');
const openAiKeyEl = document.getElementById('openAiKey');
const resultBlock = document.getElementById('resultBlock');
const pathLink = document.getElementById('pathLink');
const btnOpen = document.getElementById('btnOpen');
const btnReveal = document.getElementById('btnReveal');

let lastOutputPath = '';

function setStatus(msg, kind) {
  statusEl.textContent = msg;
  statusEl.className = `status${kind ? ` ${kind}` : ''}`;
}

function resetResult() {
  resultBlock.hidden = true;
  lastOutputPath = '';
  previewEl.hidden = true;
  previewEl.textContent = '';
}

dropzone.addEventListener('click', () => fileInput.click());

fileInput.addEventListener('change', () => {
  const f = fileInput.files?.[0];
  if (f) void handleFile(f);
  fileInput.value = '';
});

dropLabel.addEventListener('click', (e) => e.stopPropagation());

['dragenter', 'dragover'].forEach((ev) => {
  dropzone.addEventListener(ev, (e) => {
    e.preventDefault();
    e.stopPropagation();
    dropzone.style.borderColor = '#3fb950';
  });
});

['dragleave', 'drop'].forEach((ev) => {
  dropzone.addEventListener(ev, (e) => {
    e.preventDefault();
    e.stopPropagation();
    dropzone.style.borderColor = '';
  });
});

dropzone.addEventListener('drop', (e) => {
  const f = e.dataTransfer?.files?.[0];
  if (f) void handleFile(f);
});

async function handleFile(file) {
  resetResult();
  const filePath = window.transcriptionClient.getPathForFile(file);
  if (!filePath) {
    setStatus('Could not read file path. Try choosing the file with the picker.', 'error');
    return;
  }

  dropLabel.textContent = file.name;
  setStatus('Transcribing…');
  try {
    const apiBase = apiBaseEl.value.trim();
    const openAiApiKey = openAiKeyEl.value.trim();
    const { outputPath, preview } = await window.transcriptionClient.transcribe(
      filePath,
      apiBase,
      openAiApiKey || undefined,
    );
    lastOutputPath = outputPath;
    pathLink.textContent = outputPath;
    resultBlock.hidden = false;
    setStatus('Done. Transcript saved next to your audio file.', 'ok');
    if (preview) {
      previewEl.textContent = preview + (preview.length >= 500 ? '\n…' : '');
      previewEl.hidden = false;
    }
  } catch (err) {
    setStatus(err?.message || String(err), 'error');
  }
}

pathLink.addEventListener('click', () => {
  if (lastOutputPath) void window.transcriptionClient.openFile(lastOutputPath);
});

btnOpen.addEventListener('click', () => {
  if (lastOutputPath) void window.transcriptionClient.openFile(lastOutputPath);
});

btnReveal.addEventListener('click', () => {
  if (lastOutputPath) void window.transcriptionClient.revealFile(lastOutputPath);
});
