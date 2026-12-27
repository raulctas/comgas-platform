import { Download, MessageCircle, Share2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';
import { capitalize, formatDateTime, formatOpeningHours } from 'libs/format';
import { isPreparing } from 'libs/order-status';
import { toPngFile } from 'libs/qr-image';
import type { CustomerOrder, PickupCode } from 'queries/customer-orders';

import orderStyles from './my-order.module.css';

/** El mensaje para quien recoge: lleva los dos códigos, que en el punto valen igual que el QR. */
const useMessage = (order: CustomerOrder, verificationCode: string) => {
  const { t, i18n } = useTranslation();
  const { pickupPoint, pickupPerson, messenger, pickupAvailableFrom, emptyCylinders } = order;

  return [
    t('myOrders.send.hello', {
      name: (messenger ?? pickupPerson).fullName,
      code: order.reservationCode,
    }),
    pickupPoint &&
      t('myOrders.send.where', { point: pickupPoint.name, address: pickupPoint.address }),
    pickupAvailableFrom &&
      isPreparing(order.status) &&
      t('myOrders.send.readyBy', { date: formatDateTime(pickupAvailableFrom, i18n.language) }),
    pickupPoint &&
      pickupPoint.openingHours.length > 0 &&
      t('myOrders.send.hours', {
        hours: formatOpeningHours(pickupPoint.openingHours, i18n.language)
          .map(({ days, opensAt, closesAt }) =>
            t('pickupPoints.hoursLine', {
              days: capitalize(days, i18n.language),
              opensAt,
              closesAt,
            }),
          )
          .join(' · '),
      }),
    t('myOrders.send.codes', { code: order.reservationCode, verification: verificationCode }),
    messenger && t('myOrders.send.onBehalfOf', { name: pickupPerson.fullName }),
    t('myOrders.send.id'),
    emptyCylinders > 0 && t('myOrders.send.cylinders', { count: emptyCylinders }),
    t('myOrders.send.check'),
  ]
    .filter(Boolean)
    .join('\n');
};

/**
 * Enviar el código a quien recoge: por WhatsApp, con el mensaje ya escrito y a su teléfono; y la
 * imagen del QR, para compartirla (móvil) o descargarla.
 */
export const SendPickupCode = ({ order, code }: { order: CustomerOrder; code: PickupCode }) => {
  const { t } = useTranslation();
  const message = useMessage(order, code.verificationCode);
  const { fullName, phone } = order.messenger ?? order.pickupPerson;
  const fileName = `comgas-${order.reservationCode}.png`;

  // Se prepara antes de pulsar: el navegador solo deja compartir justo después del clic.
  const [file, setFile] = useState<File | null>(null);
  useEffect(() => {
    let isCurrent = true;
    toPngFile(code.qrImage, fileName).then(
      (png) => isCurrent && setFile(png),
      () => undefined, // Sin imagen queda el mensaje, que basta para recoger.
    );
    return () => {
      isCurrent = false;
    };
  }, [code.qrImage, fileName]);
  const canShare = file !== null && Boolean(navigator.canShare?.({ files: [file] }));

  const share = async (image: File) => {
    try {
      await navigator.share({ files: [image], text: message });
    } catch {
      // Ha cerrado el menú de compartir: no hay nada que decir.
    }
  };
  const download = (image: File) => {
    const url = URL.createObjectURL(image);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className={orderStyles.send}>
      <a
        className={orderStyles.whatsApp}
        href={`https://wa.me/${phone.replace(/\D/g, '')}?text=${encodeURIComponent(message)}`}
        target="_blank"
        rel="noopener noreferrer"
      >
        <MessageCircle aria-hidden="true" size={18} />
        {t('myOrders.send.whatsApp', { name: fullName })}
        <span className="visually-hidden"> {t('common.newTab')}</span>
      </a>
      {file && (
        <Button
          variant="outline"
          iconStart={
            canShare ? (
              <Share2 aria-hidden="true" size={18} />
            ) : (
              <Download aria-hidden="true" size={18} />
            )
          }
          onClick={() => (canShare ? void share(file) : download(file))}
        >
          {t(canShare ? 'myOrders.send.share' : 'myOrders.send.download')}
        </Button>
      )}
      <p className={orderStyles.sendNote}>{t('myOrders.send.note')}</p>
    </div>
  );
};
