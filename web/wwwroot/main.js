import { dotnet } from './_framework/dotnet.js'

const statusEl = document.getElementById('status');
const canvas = document.getElementById('screen');
const ctx = canvas.getContext('2d');
const machineSelect = document.getElementById('machine');
const pauseButton = document.getElementById('pause');
const tapeButton = document.getElementById('tape');
const debugToggle = document.getElementById('debug');
const debugInfo = document.getElementById('debug-info');
const maxSpeedToggle = document.getElementById('max-speed');

let api = null;
let audio = null;
let worklet = null;
let bufferedSamples = 0;
let audioStarted = false;
let hiddenPaused = false;
let image = null;
let debugEnabled = false;
let debugFrames = 0;
let debugFrameMs = 0;
let debugWindowStart = 0;
let maxSpeed = false;
let audioSampleRate = 44100;
let lastPumpTime = 0;
let frameDebtMs = 0;
const frameDurationMs = 1000 / 50;
const maxCatchUpFrames = 4;

function setStatus(text) {
  statusEl.textContent = text;
}

function pageBase() {
  return new URL('.', location.href).href;
}

function confirmText(text) {
  return confirm(text);
}

function promptText(text, value) {
  return prompt(text, value ?? '');
}

function present(view, width, height, ratio) {
  if (!image || canvas.width !== width || canvas.height !== height) {
    canvas.width = width;
    canvas.height = height;
    image = ctx.createImageData(width, height);
  }
  const bytes = new Uint8Array(width * height * 4);
  view.copyTo(bytes);
  image.data.set(bytes);
  ctx.putImageData(image, 0, 0);
  const displayRatio = ratio > 0 ? ratio : 1;
  canvas.style.aspectRatio = `${width} / ${height * displayRatio}`;
}

function resampleToContext(samples, fromRate, toRate) {
  if (fromRate === toRate)
    return samples;
  const inFrames = samples.length / 2;
  const outFrames = Math.max(1, Math.round(inFrames * toRate / fromRate));
  const out = new Int16Array(outFrames * 2);
  for (let i = 0; i < outFrames; i++) {
    const src = i * fromRate / toRate;
    const i0 = Math.min(inFrames - 1, Math.floor(src));
    const i1 = Math.min(inFrames - 1, i0 + 1);
    const frac = src - i0;
    out[i * 2] = samples[i0 * 2] + (samples[i1 * 2] - samples[i0 * 2]) * frac;
    out[i * 2 + 1] = samples[i0 * 2 + 1] + (samples[i1 * 2 + 1] - samples[i0 * 2 + 1]) * frac;
  }
  return out;
}

function queueAudio(view) {
  if (!worklet)
    return;
  const maxBufferedSamples = audioSampleRate / 50 * 4;
  if (maxSpeed && bufferedSamples > maxBufferedSamples)
    return;
  const bytes = new Uint8Array(view.length);
  view.copyTo(bytes);
  const input = new Int16Array(bytes.buffer, bytes.byteOffset, bytes.byteLength / 2);
  const samples = resampleToContext(input, 44100, audioSampleRate);
  worklet.port.postMessage(samples);
  bufferedSamples += samples.length / 2;
}

async function startAudio() {
  if (audioStarted || startAudio.pending)
    return;
  startAudio.pending = true;
  try {
    audio = new AudioContext({ sampleRate: 44100 });
    audioSampleRate = audio.sampleRate || 44100;
    await audio.audioWorklet.addModule('./audio-worklet.js');
    worklet = new AudioWorkletNode(audio, 'kozynax-player', { outputChannelCount: [2] });
    worklet.port.onmessage = (event) => { bufferedSamples = event.data; };
    worklet.connect(audio.destination);
    if (audio.state === 'suspended')
      await audio.resume();
    audioStarted = true;
  } catch (error) {
    worklet = null;
    audioStarted = false;
    console.warn(error);
  } finally {
    startAudio.pending = false;
  }
}

function runFrame() {
  runFrames(1);
}

function runFrames(count) {
  const start = debugEnabled ? performance.now() : 0;
  api.RunFrames(count);
  if (!debugEnabled)
    return;
  debugFrames += count;
  debugFrameMs += performance.now() - start;
}

function updateDebugInfo() {
  if (!debugEnabled)
    return;
  const now = performance.now();
  const elapsed = now - debugWindowStart;
  if (elapsed < 500)
    return;
  const fps = debugFrames * 1000 / elapsed;
  const frameMs = debugFrames ? debugFrameMs / debugFrames : 0;
  const audioMs = bufferedSamples * 1000 / audioSampleRate;
  debugInfo.textContent =
    `FPS: ${fps.toFixed(2)}\n` +
    `Frame: ${frameMs.toFixed(2)} ms\n` +
    `Target: ${maxSpeed ? 'max' : '50.00'}\n` +
    `Canvas: ${canvas.width} x ${canvas.height}\n` +
    `Audio: ${audioStarted ? audioMs.toFixed(1) + ' ms' : 'off'}\n` +
    `Paused: ${api?.IsPaused() || hiddenPaused ? 'yes' : 'no'}`;
  debugFrames = 0;
  debugFrameMs = 0;
  debugWindowStart = now;
}

function setDebugEnabled(enabled) {
  debugEnabled = enabled;
  debugInfo.hidden = !enabled;
  debugFrames = 0;
  debugFrameMs = 0;
  debugWindowStart = performance.now();
  debugInfo.textContent = enabled ? 'FPS: …' : '';
  localStorage.setItem('kozynax.debugInfo', enabled ? '1' : '0');
}

function pump() {
  if (!api || api.IsPaused() || hiddenPaused) {
    lastPumpTime = performance.now();
    frameDebtMs = 0;
    updateDebugInfo();
    return;
  }
  const now = performance.now();
  if (maxSpeed) {
    const start = now;
    let frames = 0;
    while (frames < 64 && performance.now() - start < 12) {
      runFrames(4);
      frames += 4;
    }
    lastPumpTime = performance.now();
    frameDebtMs = 0;
  } else {
    if (!lastPumpTime) {
      lastPumpTime = now;
      runFrame();
      updateDebugInfo();
      return;
    }
    frameDebtMs += now - lastPumpTime;
    lastPumpTime = now;
    let ran = 0;
    while (frameDebtMs >= frameDurationMs && ran < maxCatchUpFrames) {
      runFrame();
      frameDebtMs -= frameDurationMs;
      ran++;
    }
    if (frameDebtMs > 100)
      frameDebtMs = 0;
  }
  updateDebugInfo();
}

function schedule() {
  requestAnimationFrame(schedule);
  pump();
}

async function openBytes(file) {
  const data = new Uint8Array(await file.arrayBuffer());
  api.OpenFile(file.name, data);
}

const { setModuleImports, getAssemblyExports, getConfig, runMain } = await dotnet.create();
setModuleImports('main.js', {
  pageBase,
  setStatus,
  confirmText,
  promptText,
  present,
  queueAudio,
});
await runMain();
const config = getConfig();
const exports = await getAssemblyExports(config.mainAssemblyName);
api = exports.Kozynax.Web.Program;

setStatus('Starting...');
await api.Init();

const saved = localStorage.getItem('kozynax.machine');
const names = api.GetMachines();
for (const name of names) {
  const option = document.createElement('option');
  option.value = name;
  option.textContent = name;
  machineSelect.appendChild(option);
}
const initial = names.includes(saved) ? saved : api.GetDefaultMachine();
machineSelect.value = initial;
api.LoadMachine(initial);

machineSelect.addEventListener('change', () => {
  localStorage.setItem('kozynax.machine', machineSelect.value);
  api.LoadMachine(machineSelect.value);
  canvas.focus();
});

function focusScreen() {
  canvas.focus();
}

document.getElementById('open').addEventListener('click', () => document.getElementById('file').click());
document.getElementById('file').addEventListener('change', async (event) => {
  const file = event.target.files[0];
  if (file)
    await openBytes(file);
  event.target.value = '';
  focusScreen();
});
document.getElementById('reset').addEventListener('click', () => {
  api.Reset();
  focusScreen();
});
pauseButton.addEventListener('click', () => {
  const paused = !api.IsPaused();
  api.SetPaused(paused);
  pauseButton.textContent = paused ? 'Resume' : 'Pause';
  focusScreen();
});
tapeButton.addEventListener('click', () => {
  const playing = api.ToggleTape();
  tapeButton.textContent = playing ? 'Tape stop' : 'Tape play';
  focusScreen();
});
document.getElementById('boot').addEventListener('click', () => {
  api.QuickBoot();
  focusScreen();
});
document.getElementById('full').addEventListener('click', () => {
  if (!document.fullscreenElement)
    canvas.requestFullscreen();
  else
    document.exitFullscreen();
  focusScreen();
});
document.getElementById('arrows').addEventListener('change', (event) => {
  api.SetArrowsAsJoystick(event.target.checked);
  focusScreen();
});
maxSpeedToggle.addEventListener('change', (event) => {
  maxSpeed = event.target.checked;
  lastPumpTime = performance.now();
  frameDebtMs = 0;
  focusScreen();
});
debugToggle.checked = localStorage.getItem('kozynax.debugInfo') === '1';
setDebugEnabled(debugToggle.checked);
debugToggle.addEventListener('change', (event) => {
  setDebugEnabled(event.target.checked);
  canvas.focus();
});

window.addEventListener('keydown', (event) => {
  if (event.target instanceof HTMLSelectElement || event.target instanceof HTMLInputElement)
    return;
  startAudio();
  api.SetKey(event.code, true);
  if (['Enter', 'Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Tab'].includes(event.code))
    event.preventDefault();
});
window.addEventListener('keyup', (event) => {
  api.SetKey(event.code, false);
});
window.addEventListener('blur', () => api.ReleaseKeys());
document.addEventListener('visibilitychange', () => {
  hiddenPaused = document.hidden;
  lastPumpTime = performance.now();
  frameDebtMs = 0;
  if (document.hidden)
    api.ReleaseKeys();
});

window.addEventListener('pointerdown', () => { startAudio(); canvas.focus(); });

window.addEventListener('dragover', (event) => {
  event.preventDefault();
  document.body.classList.add('drop');
});
window.addEventListener('dragleave', () => document.body.classList.remove('drop'));
window.addEventListener('drop', async (event) => {
  event.preventDefault();
  document.body.classList.remove('drop');
  const file = event.dataTransfer.files[0];
  if (file)
    await openBytes(file);
});

function pollPad() {
  const pads = navigator.getGamepads ? navigator.getGamepads() : [];
  let left = false, right = false, up = false, down = false, fire = false;
  for (const pad of pads) {
    if (!pad)
      continue;
    const x = pad.axes[0] || 0;
    const y = pad.axes[1] || 0;
    left ||= x < -0.4 || pad.buttons[14]?.pressed;
    right ||= x > 0.4 || pad.buttons[15]?.pressed;
    up ||= y < -0.4 || pad.buttons[12]?.pressed;
    down ||= y > 0.4 || pad.buttons[13]?.pressed;
    fire ||= pad.buttons.some((button) => button.pressed);
  }
  api.SetPad(left, right, up, down, fire);
  requestAnimationFrame(pollPad);
}

canvas.tabIndex = 0;
canvas.focus();
schedule();
pollPad();
setStatus(initial);
