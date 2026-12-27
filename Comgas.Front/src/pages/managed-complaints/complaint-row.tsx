import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import type { Complaint } from 'interfaces/complaints';
import { formatDateTime } from 'libs/format';
import { useSetComplaintStatus } from 'queries/complaints';

import styles from '../managed-orders/managed-orders.module.css';
import ownStyles from './managed-complaints.module.css';

/** Una queja o sugerencia: se responde por correo y después se marca como respondida. */
export const ComplaintRow = ({ complaint }: { complaint: Complaint }) => {
  const { t, i18n } = useTranslation();
  const setStatus = useSetComplaintStatus(complaint.id);
  const { trackingCode: code, reservationCode, senderEmail } = complaint;
  const isOpen = complaint.status === 'Open';
  const subject = encodeURIComponent(t('complaints.replySubject', { code }));

  return (
    <li className={`${styles.row} ${styles.product}`}>
      <div className={styles.person}>
        <div className={styles.rowMain}>
          <h3 className={ownStyles.title}>
            {t(`complaints.types.${complaint.type}`)} {code}
          </h3>
          <span className={styles.muted}>
            {complaint.pointName ?? t('complaints.noPoint')}
            {' · '}
            {formatDateTime(complaint.createdAt, i18n.language)}
          </span>
        </div>
        <span className={`${styles.status} ${isOpen ? styles.pending : styles.ready}`}>
          {t(`complaints.status.${complaint.status}`)}
        </span>
      </div>
      <p className={ownStyles.message}>{complaint.message}</p>
      <div className={styles.contact}>
        <span>{complaint.senderName}</span>
        <a href={`mailto:${senderEmail}`}>{senderEmail}</a>
        {reservationCode && (
          <span>
            {t('complaints.order')}{' '}
            {complaint.hasOrder ? (
              <Link to={routes.accountOrder(reservationCode)}>{reservationCode}</Link>
            ) : (
              t('complaints.unknownOrder', { code: reservationCode })
            )}
          </span>
        )}
      </div>
      {complaint.answeredAt && (
        <p className={styles.muted}>
          {t('complaints.answered', { date: formatDateTime(complaint.answeredAt, i18n.language) })}
          {complaint.answeredByName && ` · ${complaint.answeredByName}`}
        </p>
      )}
      {setStatus.isError && <Alert variant="error">{t('complaints.statusError')}</Alert>}
      <div className={ownStyles.actions}>
        {isOpen && (
          <ButtonLink to={`mailto:${senderEmail}?subject=${subject}`} variant="outline">
            {t('complaints.reply')}
          </ButtonLink>
        )}
        <Button
          variant={isOpen ? 'primary' : 'outline'}
          isLoading={setStatus.isPending}
          onClick={() => setStatus.mutate(isOpen ? 'Answered' : 'Open')}
        >
          {t(isOpen ? 'complaints.markAnswered' : 'complaints.reopen')}
        </Button>
      </div>
    </li>
  );
};
