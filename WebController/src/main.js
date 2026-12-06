import { TiltProcessor } from './tiltMath.js';
import { SensorManager } from './sensors.js';
import { ControllerSocket } from './socket.js';

const WS_URL = "wss://31.70.91.191.sslip.io/ws";

let playerId = 1;
const radarEl = document.querySelector('.radar');
const dotEl = document.getElementById('dot');
const statusEl = document.getElementById('status');
const calibrateBtn = document.getElementById('btn-calibrate');

const tilt = new TiltProcessor({ maxAngle: 28, deadzone: 0.06 });
const sensors = new SensorManager((beta, gamma) => tilt.updateRaw(beta, gamma));

const socket = new ControllerSocket(WS_URL, (connected) => {
    statusEl.textContent = connected ? 'Connected' : 'Disconnected';
    statusEl.className = `status ${connected ? 'connected' : 'disconnected'}`;
});

// Spieler-Auswahl (P1 / P2)
document.querySelectorAll('.player-switch button').forEach((btn) => {
    btn.addEventListener('click', () => {
        document.querySelectorAll('.player-switch button').forEach((b) => b.classList.remove('active'));
        btn.classList.add('active');
        playerId = Number(btn.dataset.player);
    });
});

// Sensoren starten & Nullpunkt setzen
calibrateBtn.addEventListener('click', async () => {
    try {
        await sensors.start();
        setTimeout(() => {
            tilt.calibrate();
            calibrateBtn.textContent = 'Mitte neu kalibrieren';
        }, 60);

        if ('wakeLock' in navigator) {
            navigator.wakeLock.request('screen').catch(() => {});
        }
    } catch (err) {
        alert(err.message);
    }
});

// Sendeschleife mit ~50 Hz (alle 20 ms)
setInterval(() => {
    const vec = tilt.getVector();
    const baseRadius = radarEl ? (radarEl.clientWidth * 0.42) : 115;
    const maxRadius = baseRadius * 0.66;

    dotEl.style.transform = `translate(calc(-50% + ${vec.x * maxRadius}px), calc(-50% + ${vec.y * maxRadius}px))`;

    socket.sendState({
        p: playerId,
        x: vec.x,
        y: vec.y,
    });
}, 20);