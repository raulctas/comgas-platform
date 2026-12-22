import { useState } from 'react';
import { ChevronLeft, ChevronRight, Package, Search } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { usePageTitle } from 'hooks/use-page-title';
import {
  type ManagedOrderSummary,
  ORDER_FILTERS_BY_TAB,
  type OrdersTab,
} from 'interfaces/managed-orders';
import { useManagedOrders } from 'queries/managed-orders';

import { ChangeStatusForm } from './change-status';
import styles from './managed-orders.module.css';
import { OrderRow } from './order-row';
import { StaffOnly } from './staff-only';

const TABS: OrdersTab[] = ['open', 'history'];

/** El límite de la API. */
const SEARCH_MAX_LENGTH = 60;

const OrdersList = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const tab: OrdersTab = params.get('tab') === 'history' ? 'history' : 'open';
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const filter = ORDER_FILTERS_BY_TAB[tab].find((item) => item === params.get('status'));
  const search = (params.get('search') ?? '').trim().slice(0, SEARCH_MAX_LENGTH);
  const isFiltered = Boolean(filter || search);
  const orders = useManagedOrders({ tab, filter, search, pageIndex });
  usePageTitle(t(`managedOrders.tabs.${tab}`));
  /** El pedido al que se le está cambiando el estado, y cómo fue el último cambio. */
  const [openCode, setOpenCode] = useState<string | null>(null);
  const [notice, setNotice] = useState<{ variant: 'success' | 'error'; text: string } | null>(null);

  /** Cambia lo que se indique y conserva lo demás; salvo al pasar de página, vuelve a la primera. */
  const goTo = (next: { tab?: OrdersTab; filter?: string; search?: string; page?: number }) => {
    const query = new URLSearchParams();
    const values = {
      tab: (next.tab ?? tab) === 'history' ? 'history' : '',
      // Cada pestaña tiene sus estados: al cambiar de pestaña se quita el filtro.
      status: next.filter ?? (next.tab ? '' : filter),
      search: next.search ?? search,
      page: next.page ? String(next.page) : '',
    };
    Object.entries(values).forEach(([key, value]) => value && query.set(key, value));
    setParams(query);
  };

  const changeStatus = (order: ManagedOrderSummary) =>
    openCode === order.reservationCode ? (
      <ChangeStatusForm
        order={order}
        onCancel={() => setOpenCode(null)}
        onChanged={(status) => {
          setOpenCode(null);
          setNotice({
            variant: 'success',
            text: t('managedOrders.changeStatus.done', {
              code: order.reservationCode,
              status: t(`orderStatus.${status}`),
            }),
          });
        }}
        onConflict={() => {
          setOpenCode(null);
          setNotice({ variant: 'error', text: t('managedOrders.changeStatus.conflict') });
        }}
      />
    ) : (
      <Button
        variant="outline"
        aria-label={t('managedOrders.changeStatus.open', { name: order.holderFullName })}
        onClick={() => {
          setOpenCode(order.reservationCode);
          setNotice(null);
        }}
      >
        {t('managedOrders.changeStatus.title')}
      </Button>
    );

  return (
    <div className={styles.page}>
      <h1>{t('managedOrders.title')}</h1>
      <div className={styles.tabs} role="tablist" aria-label={t('managedOrders.title')}>
        {TABS.map((item) => (
          <button
            key={item}
            type="button"
            role="tab"
            id={`orders-tab-${item}`}
            aria-selected={item === tab}
            aria-controls="orders-panel"
            className={styles.tab}
            onClick={() => goTo({ tab: item })}
          >
            {t(`managedOrders.tabs.${item}`)}
          </button>
        ))}
      </div>

      <form
        // Al limpiar los filtros o volver atrás, el campo muestra otra vez lo que dice la dirección.
        key={search}
        role="search"
        className={styles.filters}
        onSubmit={(event) => {
          event.preventDefault();
          goTo({ search: String(new FormData(event.currentTarget).get('search')).trim() });
        }}
      >
        <div className={styles.search}>
          <TextField
            label={t('managedOrders.filters.search')}
            type="search"
            name="search"
            maxLength={SEARCH_MAX_LENGTH}
            defaultValue={search}
          />
          <Button type="submit" variant="outline" iconStart={<Search aria-hidden="true" />}>
            {t('managedOrders.filters.submit')}
          </Button>
        </div>
        <SelectField
          label={t('managedOrders.filters.status')}
          placeholder={t('managedOrders.filters.all')}
          value={filter ?? ''}
          options={ORDER_FILTERS_BY_TAB[tab].map((value) => ({
            value,
            label:
              value === 'NotCollected'
                ? t('managedOrders.notCollected')
                : t(`orderStatus.${value}`),
          }))}
          onChange={(event) => goTo({ filter: event.target.value })}
        />
      </form>

      {notice && <Alert variant={notice.variant}>{notice.text}</Alert>}

      <div id="orders-panel" role="tabpanel" aria-labelledby={`orders-tab-${tab}`}>
        {orders.isPending && <PageLoader label={t('managedOrders.loading')} />}
        {orders.isError && <Alert variant="error">{t('managedOrders.error')}</Alert>}
        {orders.data && orders.data.items.length === 0 && (
          <EmptyState
            icon={<Package />}
            title={t(`managedOrders.empty.${isFiltered ? 'filtered' : tab}`)}
            action={
              isFiltered && (
                <Button variant="outline" onClick={() => goTo({ filter: '', search: '' })}>
                  {t('managedOrders.filters.clear')}
                </Button>
              )
            }
          />
        )}
        {orders.data && orders.data.items.length > 0 && (
          <>
            <p className={styles.count}>
              {t('managedOrders.count', { count: orders.data.totalCount })}
            </p>
            <ul className={styles.list}>
              {orders.data.items.map((order) => (
                <li key={order.reservationCode}>
                  <OrderRow
                    order={order}
                    action={order.allowedStatuses.length > 0 && changeStatus(order)}
                  />
                </li>
              ))}
            </ul>
            {orders.data.totalPages > 1 && (
              <nav className={styles.pager} aria-label={t('managedOrders.pages')}>
                <Button
                  variant="outline"
                  iconStart={<ChevronLeft aria-hidden="true" />}
                  disabled={pageIndex === 0}
                  onClick={() => goTo({ page: pageIndex - 1 })}
                >
                  {t('managedOrders.previous')}
                </Button>
                <span>
                  {t('managedOrders.page', {
                    page: pageIndex + 1,
                    total: orders.data.totalPages,
                  })}
                </span>
                <Button
                  variant="outline"
                  iconEnd={<ChevronRight aria-hidden="true" />}
                  disabled={pageIndex + 1 >= orders.data.totalPages}
                  onClick={() => goTo({ page: pageIndex + 1 })}
                >
                  {t('managedOrders.next')}
                </Button>
              </nav>
            )}
          </>
        )}
      </div>
    </div>
  );
};

/** /account/orders: pedidos abiertos e historial, los más recientes primero (gestores). */
export const ManagedOrders = () => (
  <StaffOnly>
    <OrdersList />
  </StaffOnly>
);
