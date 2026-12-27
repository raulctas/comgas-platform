import { useState } from 'react';
import { UserPlus, Users } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { usePageTitle } from 'hooks/use-page-title';
import { MANAGER_STATUSES } from 'interfaces/people';
import { StaffOnly } from 'pages/managed-orders';
import { SearchFilters } from 'pages/people';
import { useCurrentUser } from 'queries/accounts';
import { useManagers } from 'queries/people';

import styles from '../managed-orders/managed-orders.module.css';
import { ManagerForm } from './manager-form';
import { ManagerRow } from './manager-row';

/** Sin mayúsculas ni acentos: «Pérez» también sale con «perez». */
const plain = (text: string) =>
  text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLowerCase();

const ManagersList = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const search = (params.get('search') ?? '').trim();
  const status = MANAGER_STATUSES.find((item) => item === params.get('status'));
  const userId = useCurrentUser().data?.userId;
  const managers = useManagers();
  const [isAdding, setIsAdding] = useState(false);
  /** Cómo fue lo último que se hizo. */
  const [notice, setNotice] = useState<string | null>(null);
  usePageTitle(t('managers.title'));

  const found = managers.data?.filter(
    (manager) =>
      (!status || manager.status === status) &&
      plain(`${manager.fullName} ${manager.email}`).includes(plain(search)),
  );

  const goTo = (next: { search?: string; status?: string }) => {
    const query = new URLSearchParams();
    const values = { search: next.search ?? search, status: next.status ?? status };
    Object.entries(values).forEach(([key, value]) => value && query.set(key, value));
    setParams(query);
  };

  return (
    <div className={styles.page}>
      <div className={styles.titleRow}>
        <h1>{t('managers.title')}</h1>
        {!isAdding && (
          <Button
            iconStart={<UserPlus aria-hidden="true" />}
            onClick={() => {
              setNotice(null);
              setIsAdding(true);
            }}
          >
            {t('managers.add')}
          </Button>
        )}
      </div>
      {isAdding && (
        <section className={styles.card} aria-labelledby="new-manager">
          <h2 id="new-manager">{t('managers.new')}</h2>
          <ManagerForm
            onClose={() => setIsAdding(false)}
            onSaved={(name) => {
              setIsAdding(false);
              setNotice(t('people.invited', { name }));
            }}
          />
        </section>
      )}
      <SearchFilters
        label={t('managers.search')}
        maxLength={60}
        search={search}
        status={status ?? ''}
        statusOptions={MANAGER_STATUSES.map((value) => ({
          value,
          label: t(`managers.status.${value}`),
        }))}
        onChange={goTo}
      />
      {notice && <Alert variant="success">{notice}</Alert>}
      {managers.isPending && <PageLoader label={t('managers.loading')} />}
      {managers.isError && <Alert variant="error">{t('managers.error')}</Alert>}
      {found?.length === 0 && (
        <EmptyState
          icon={<Users />}
          title={t(search || status ? 'managers.notFound' : 'managers.empty')}
          action={
            (search || status) && (
              <Button variant="outline" onClick={() => goTo({ search: '', status: '' })}>
                {t('managedOrders.filters.clear')}
              </Button>
            )
          }
        />
      )}
      {found && found.length > 0 && (
        <ul className={styles.list}>
          {found.map((manager) => (
            <ManagerRow
              key={manager.userId}
              manager={manager}
              isSelf={manager.userId === userId}
              onNotice={setNotice}
            />
          ))}
        </ul>
      )}
    </div>
  );
};

/** /account/managers: gestores y administradores (solo administradores). */
export const Managers = () => (
  <StaffOnly roles={['Administrator']}>
    <ManagersList />
  </StaffOnly>
);
