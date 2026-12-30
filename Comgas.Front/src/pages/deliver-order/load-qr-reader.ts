/** El lector de QR pesa: solo se descarga al usar la cámara. */
export const loadQrReader = () => import('jsqr').then((module) => module.default);
