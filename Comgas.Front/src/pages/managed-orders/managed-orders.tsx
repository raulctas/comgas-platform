import { useState } from 'react';
import { Package, Search } from 'lucide-react';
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
import { useCurrentUser } from 'queries/accounts';
import { useManagedOrders, useOrderPickupPoints } from 'queries/managed-orders';

import styles from './managed-orders.module.css';
import { OrderActions } from './order-actions';
import { OrderRow } from './order-row';
import { Pager } from './pager';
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
  const pickupPointId = params.get('point') ?? '';
  const isFiltered = Boolean(filter || search || pickupPointId);
  const role = useCurrentUser().data?.role;
  const points = useOrderPickupPoints();
  const orders = useManagedOrders({ tab, filter, search, pickupPointId, pageIndex });
  usePageTitle(t(`managedOrders.tabs.${tab}`));
  /** Cómo fue lo último que se hizo desde la lista. */
  const [notice, setNotice] = useState<{ variant: 'success' | 'error'; text: string } | null>(null);

  /** Cambia lo que se indique y conserva lo demás; salvo al pasar de página, vuelve a la primera. */
  const goTo = (next: {
    tab?: OrdersTab;
    filter?: string;
    search?: string;
    point?: string;
    page?: number;
  }) => {
    const query = new URLSearchParams();
    const values = {
      tab: (next.tab ?? tab) === 'history' ? 'history' : '',
      // Cada pestaña tiene sus estados: al cambiar de pestaña se quita el filtro.
      status: next.filter ?? (next.tab ? '' : filter),
      search: next.search ?? search,
      point: next.point ?? pickupPointId,
      page: next.page ? String(next.page) : '',
    };
    Object.entries(values).forEach(([key, value]) => value && query.set(key, value));
    setParams(query);
  };

  const actions = (order: ManagedOrderSummary) => (
    <OrderActions
      order={order}
      onStart={() => setNotice(null)}
      onStatusChanged={(status) =>
        setNotice({
          variant: 'success',
          text: t('managedOrders.changeStatus.done', {
            code: order.reservationCode,
            status: t(`orderStatus.${status}`),
          }),
        })
      }
      onConflict={() =>
        setNotice({ variant: 'error', text: t('managedOrders.changeStatus.conflict') })
      }
      onContactSaved={() =>
        setNotice({
          variant: 'success',
          text: t('managedOrders.contacts.saved', { name: order.holderFullName }),
        })
      }
    />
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
                : value === 'Delayed'
                  ? t('managedOrders.delayed')
                  : value === 'RefundPending'
                    ? t('managedOrders.refund.pendingFilter')
                    : t(`orderStatus.${value}`),
          }))}
          onChange={(event) => goTo({ filter: event.target.value })}
        />
        {/* Un gestor solo ve los de sus puntos: con uno, no hay nada que filtrar. */}
        {(role !== 'Manager' || (points.data?.length ?? 0) > 1) && (
          <SelectField
            label={t('managedOrders.filters.point')}
            placeholder={t('managedOrders.filters.allPoints')}
            value={pickupPointId}
            options={(points.data ?? []).map((point) => ({
              value: point.pickupPointId,
              label: point.name,
            }))}
            onChange={(event) => goTo({ point: event.target.value })}
          />
        )}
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
                <Button
                  variant="outline"
                  onClick={() => goTo({ filter: '', search: '', point: '' })}
                >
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
                    action={tab === 'open' && role !== 'AdministrativeDirector' && actions(order)}
                  />
                </li>
              ))}
            </ul>
            <Pager
              pageIndex={pageIndex}
              totalPages={orders.data.totalPages}
              onChange={(page) => goTo({ page })}
            />
          </>
        )}
      </div>
    </div>
  );
};

/** /account/orders: pedidos abiertos e historial, los más recientes primero. La dirección solo consulta. */
export const ManagedOrders = () => (
  <StaffOnly roles={['Manager', 'Administrator', 'AdministrativeDirector']}>
    <OrdersList />
  </StaffOnly>
);
