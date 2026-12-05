import { WebSocketServer } from 'ws';

const wss = new WebSocketServer({ port: 8080 });
let unityClient = null;

wss.on('connection', (ws) => {
    console.log('client connected');
    ws.on('message', (raw) => {
        const text = raw.toString();

        // Unity meldet sich beim Verbinden als Empfänger an
        if (text === '{"role":"unity"}') {
            console.log('unity there');
            unityClient = ws;
            return;
        }

        // Controller-Pakete (P1 / P2) direkt an Unity weiterleiten
        if (unityClient && unityClient.readyState === ws.OPEN) {
            console.log(text, " msg")
            unityClient.send(text);
        }

        console.log("msg here but error somewhere " + text);
    });

    ws.on('close', () => {
        if (ws === unityClient) unityClient = null;
    });
});

console.log('WebSocket Relay läuft auf Port 8080');