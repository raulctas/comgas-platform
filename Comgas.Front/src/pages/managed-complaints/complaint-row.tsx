import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { Badge, PanelItem, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import type { Complaint } from 'interfaces/complaints';
import { formatDateTime } from 'libs/format';
import { useSetComplaintStatus } from 'queries/complaints';

import styles from './managed-complaints.module.css';

/** Una consulta, queja o sugerencia: se responde por correo y después se marca como respondida. */
export const ComplaintRow = ({ complaint }: { complaint: Complaint }) => {
  const { t, i18n } = useTranslation();
  const setStatus = useSetComplaintStatus(complaint.id);
  const { trackingCode: code, reservationCode, senderEmail } = complaint;
  const isOpen = complaint.status === 'Open';
  const subject = encodeURIComponent(t('complaints.replySubject', { code }));

  return (
    <PanelItem
      title={`${t(`complaints.types.${complaint.type}`)} ${code}`}
      details={
        <span className={panelStyles.meta}>
          {/* En una consulta no se pregunta el punto. */}
          {complaint.type !== 'Contact' && `${complaint.pointName ?? t('complaints.noPoint')} · `}
          {formatDateTime(complaint.createdAt, i18n.language)}
        </span>
      }
      aside={
        <Badge tone={isOpen ? 'warning' : 'success'}>
          {t(`complaints.status.${complaint.status}`)}
        </Badge>
      }
    >
      <p className={styles.message}>{complaint.message}</p>
      <div className={panelStyles.links}>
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
        <p className={panelStyles.meta}>
          {t('complaints.answered', { date: formatDateTime(complaint.answeredAt, i18n.language) })}
          {complaint.answeredByName && ` · ${complaint.answeredByName}`}
        </p>
      )}
      {setStatus.isError && <Alert variant="error">{t('complaints.statusError')}</Alert>}
      <div className={panelStyles.actions}>
        {isOpen && (
          <ButtonLink to={`mailto:${senderEmail}?subject=${subject}`} variant="outline">
            {t('complaints.reply')}
          </ButtonLink>
        )}
        <Button
          variant={isOpen ? 'ghost' : 'outline'}
          isLoading={setStatus.isPending}
          onClick={() => setStatus.mutate(isOpen ? 'Answered' : 'Open')}
        >
          {t(isOpen ? 'complaints.markAnswered' : 'complaints.reopen')}
        </Button>
      </div>
    </PanelItem>
  );
};
