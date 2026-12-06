import { WebSocketServer } from 'ws';

const wss = new WebSocketServer({ port: 8080 });
let unityClient = null;
const controllerClients = new Set();

wss.on('connection', (ws) => {
    console.log('client connected');
    controllerClients.add(ws);
    ws.on('message', (raw) => {
        const text = raw.toString();

        // Unity meldet sich beim Verbinden als Empfänger an
        if (text === '{"role":"unity"}') {
            console.log('unity there');
            unityClient = ws;
            return;
        }

        if (ws === unityClient && text === '{"action":"closeControllers"}') {
            for (const client of controllerClients) {
                if (client.readyState === client.OPEN) {
                    client.close(1000, 'Closed by Unity');
                }
            }
            controllerClients.clear();
            return;
        }

        // Controller-Pakete (P1 / P2) direkt an Unity weiterleiten
        if (unityClient && unityClient.readyState === ws.OPEN) {
            unityClient.send(text);
        }
    });

    ws.on('close', () => {
        if (ws === unityClient) unityClient = null;
    });
});

console.log('WebSocket Relay läuft auf Port 8080');