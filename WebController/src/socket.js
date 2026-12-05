export class ControllerSocket {
    constructor(url, onStatusChange) {
        this.url = url;
        this.onStatusChange = onStatusChange;
        this.ws = null;
        this.connect();
    }

    connect() {
        this.ws = new WebSocket(this.url);

        this.ws.onopen = () => this.onStatusChange(true);
        this.ws.onclose = () => {
            this.onStatusChange(false);
            setTimeout(() => this.connect(), 1500);
        };
        this.ws.onerror = () => this.ws.close();
    }

    sendState(payload) {
        if (this.ws && this.ws.readyState === WebSocket.OPEN) {
            console.log('sending', payload)
            this.ws.send(JSON.stringify(payload));
        }
    }
}