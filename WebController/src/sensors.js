export class SensorManager {
    constructor(onReading) {
        this.onReading = onReading;
        this.active = false;
        this._handleOrientation = (e) => {
            this.onReading(e.beta, e.gamma);
        };
    }

    async start() {
        // iOS 13+ erfordert explizite Permission nach User-Interaktion
        if (
            typeof DeviceOrientationEvent !== 'undefined' &&
            typeof DeviceOrientationEvent.requestPermission === 'function'
        ) {
            const response = await DeviceOrientationEvent.requestPermission();
            if (response !== 'granted') {
                throw new Error('Sensor-Berechtigung verweigert');
            }
        }

        if (!this.active) {
            window.addEventListener('deviceorientation', this._handleOrientation, true);
            this.active = true;
        }
    }
}