export class TiltProcessor {
    constructor({ maxAngle = 30, deadzone = 0.06 } = {}) {
        this.maxAngle = maxAngle;
        this.deadzone = deadzone;
        this.centerBeta = 0;
        this.centerGamma = 0;
        this.rawBeta = 0;
        this.rawGamma = 0;
    }

    updateRaw(beta, gamma) {
        if (typeof beta === 'number') this.rawBeta = beta;
        if (typeof gamma === 'number') this.rawGamma = gamma;
    }

    calibrate() {
        this.centerBeta = this.rawBeta;
        this.centerGamma = this.rawGamma;
    }

    getVector() {
        // gamma = Links/Rechts (-90..90), beta = Vor/Zurück (-180..180)
        let x = (this.rawGamma - this.centerGamma) / this.maxAngle;
        let y = (this.rawBeta - this.centerBeta) / this.maxAngle;

        // Vektorlänge auf maximal 1 begrenzen (ClampMagnitude)
        const mag = Math.hypot(x, y);
        if (mag > 1) {
            x /= mag;
            y /= mag;
        }

        // Deadzone anwenden
        if (Math.hypot(x, y) < this.deadzone) {
            return { x: 0, y: 0 };
        }

        return {
            x: Number(x.toFixed(3)),
            y: Number(y.toFixed(3)),
        };
    }
}