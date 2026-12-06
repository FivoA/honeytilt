export class ControllerSocket {
    constructor(url, onStatusChange) {
        this.url = url;
        this.onStatusChange = onStatusChange;
        this.ws = null;
        this.reconnectTimer = null;
        this.closedByServer = false;
        this.connect();
    }

    connect() {
        if (this.reconnectTimer) {
            clearTimeout(this.reconnectTimer);
            this.reconnectTimer = null;
        }

        this.closedByServer = false;
        const socket = new WebSocket(this.url);
        this.ws = socket;

        socket.onopen = () => {
            if (this.ws !== socket) return;
            this.onStatusChange?.(true);
        };

        socket.onclose = (event) => {
            if (this.ws !== socket) return;
            this.ws = null;
            this.onStatusChange?.(false);

            // Code 1000 mit Grund vom Server = gezieltes Trennen durch Unity
            const wasClosedByUnity = event.code === 1000 && event.reason === 'Closed by Unity';
            this.closedByServer = wasClosedByUnity;

            if (!wasClosedByUnity) {
                this.reconnectTimer = setTimeout(() => this.connect(), 1500);
            }
        };

        socket.onerror = () => {
            if (socket.readyState === WebSocket.OPEN || socket.readyState === WebSocket.CONNECTING) {
                socket.close();
            }
        };
    }

    sendState(payload) {
        if (this.ws && this.ws.readyState === WebSocket.OPEN) {
            this.ws.send(JSON.stringify(payload));
        }
    }
}