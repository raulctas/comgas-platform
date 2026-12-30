import { useEffect, useRef, useState } from 'react';
import { Camera, CameraOff } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { panelStyles } from 'components/panel';

import styles from './deliver-order.module.css';
import { loadQrReader } from './load-qr-reader';

/** Con lo que empieza el QR de un pedido (PickupCode en la API). */
const PICKUP_CODE_PREFIX = 'CG1.';
const READ_EVERY_MS = 200;
/** Ancho al que se analiza la imagen: de sobra para el QR y rápido en un móvil. */
const FRAME_WIDTH = 640;

/** El aviso de cada fallo de la cámara, por su nombre en el navegador. Otro cualquiera, `other`. */
const CAMERA_ERRORS = {
  NotAllowedError: 'denied',
  NotFoundError: 'missing',
  NotReadableError: 'busy',
} as const;
type CameraError = (typeof CAMERA_ERRORS)[keyof typeof CAMERA_ERRORS] | 'download' | 'other';

/** No se ha podido descargar el lector: la cámara no tiene la culpa. */
class ReaderDownloadError extends Error {}

const cameraErrorOf = (error: unknown): CameraError =>
  error instanceof ReaderDownloadError
    ? 'download'
    : CAMERA_ERRORS[(error as Error | null)?.name as keyof typeof CAMERA_ERRORS] ?? 'other';

/** Lee códigos con la cámara hasta encontrar el de un pedido. Devuelve cómo apagarla. */
const scan = (video: HTMLVideoElement, onRead: (content: string) => void) => {
  let stream: MediaStream | null = null;
  let timer: ReturnType<typeof setInterval> | undefined;
  let isStopped = false;
  const stop = () => {
    isStopped = true;
    clearInterval(timer);
    stream?.getTracks().forEach((track) => track.stop());
  };

  const start = async () => {
    // A la vez que la cámara. Si falla, se sabe después, con la cámara ya apuntada en
    // `stream`: así se puede apagar.
    const reader = loadQrReader().catch(() => null);
    const camera = await navigator.mediaDevices.getUserMedia({
      video: { facingMode: 'environment' },
    });
    stream = camera;
    const jsQR = isStopped ? null : await reader;
    if (isStopped) {
      stop();
      return;
    }
    if (!jsQR) {
      throw new ReaderDownloadError();
    }
    video.srcObject = camera;
    await video.play();
    const canvas = document.createElement('canvas');
    const context = canvas.getContext('2d', { willReadFrequently: true });
    timer = setInterval(() => {
      if (!context || !video.videoWidth) return;
      canvas.width = Math.min(FRAME_WIDTH, video.videoWidth);
      canvas.height = Math.round((video.videoHeight * canvas.width) / video.videoWidth);
      context.drawImage(video, 0, 0, canvas.width, canvas.height);
      const frame = context.getImageData(0, 0, canvas.width, canvas.height);
      const content = jsQR(frame.data, frame.width, frame.height)?.data;
      if (content?.startsWith(PICKUP_CODE_PREFIX)) {
        stop();
        onRead(content);
      }
    }, READ_EVERY_MS);
  };

  return { started: start(), stop };
};

type QrScannerProps = {
  onRead: (content: string) => void;
};

/** La cámara se enciende al pulsar, y se apaga al leer el código, al parar o al salir. */
export const QrScanner = ({ onRead }: QrScannerProps) => {
  const { t } = useTranslation();
  const [isOn, setIsOn] = useState(false);
  const [error, setError] = useState<CameraError | null>(null);
  const video = useRef<HTMLVideoElement>(null);
  const read = useRef(onRead);
  read.current = onRead;

  useEffect(() => {
    if (!isOn || !video.current) return undefined;
    const reading = scan(video.current, (content) => {
      setIsOn(false);
      read.current(content);
    });
    let isCurrent = true;
    reading.started.catch((reason: unknown) => {
      reading.stop();
      if (isCurrent) {
        setError(cameraErrorOf(reason));
        setIsOn(false);
      }
    });
    return () => {
      isCurrent = false;
      reading.stop();
    };
  }, [isOn]);

  return (
    <div className={styles.scanner}>
      {error && <Alert variant="error">{t(`deliverOrder.cameraErrors.${error}`)}</Alert>}
      {isOn ? (
        <>
          <video
            ref={video}
            className={styles.video}
            muted
            playsInline
            aria-label={t('deliverOrder.camera')}
          />
          <p className={panelStyles.meta}>{t('deliverOrder.scanning')}</p>
          <Button
            variant="outline"
            iconStart={<CameraOff aria-hidden="true" />}
            onClick={() => setIsOn(false)}
          >
            {t('deliverOrder.stopScan')}
          </Button>
        </>
      ) : (
        <Button
          iconStart={<Camera aria-hidden="true" />}
          onClick={() => {
            setError(null);
            setIsOn(true);
          }}
        >
          {t('deliverOrder.scan')}
        </Button>
      )}
    </div>
  );
};
