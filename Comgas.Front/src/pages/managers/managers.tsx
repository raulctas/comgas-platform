import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { usePageTitle } from 'hooks/use-page-title';
import type { Manager } from 'interfaces/people';
import { formatDateTime } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useManagers } from 'queries/people';

import styles from '../managed-orders/managed-orders.module.css';

const STATUS_STYLES: Record<Manager['status'], string> = {
  Active: styles.ready,
  Pending: styles.active,
  Inactive: styles.closed,
};

const ManagersList = () => {
  const { t, i18n } = useTranslation();
  const managers = useManagers();
  usePageTitle(t('managers.title'));

  return (
    <div className={styles.page}>
      <h1>{t('managers.title')}</h1>
      {managers.isPending && <PageLoader label={t('managers.loading')} />}
      {managers.isError && <Alert variant="error">{t('managers.error')}</Alert>}
      {managers.data?.length === 0 && <p>{t('managers.empty')}</p>}
      {managers.data && managers.data.length > 0 && (
        <ul className={styles.list}>
          {managers.data.map((manager) => (
            <li key={manager.userId} className={`${styles.row} ${styles.person}`}>
              <div className={styles.rowMain}>
                <strong className={styles.holder}>{manager.fullName}</strong>
                <span className={styles.contact}>
                  <a href={`mailto:${manager.email}`}>{manager.email}</a>
                </span>
                <span className={styles.muted}>
                  {manager.lastLoginAt
                    ? t('managers.lastLogin', {
                        date: formatDateTime(manager.lastLoginAt, i18n.language),
                      })
                    : t('managers.neverLoggedIn')}
                </span>
              </div>
              <span className={`${styles.status} ${STATUS_STYLES[manager.status]}`}>
                {t(`managers.status.${manager.status}`)}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
};

/** /account/managers: los gestores (solo administradores). */
export const Managers = () => (
  <StaffOnly administratorOnly>
    <ManagersList />
  </StaffOnly>
);
