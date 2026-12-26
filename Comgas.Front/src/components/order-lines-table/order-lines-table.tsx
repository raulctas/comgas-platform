import { useTranslation } from 'react-i18next';

import type { LocalizedText, Money } from 'interfaces/catalog';
import { formatMoney, localized } from 'libs/format';

import styles from './order-lines-table.module.css';

interface OrderLinesTableProps {
  lines: {
    slug: string;
    name: LocalizedText;
    quantity: number;
    unitPrice: Money;
    lineTotal: Money;
  }[];
  total: Money;
}

/** Los productos de un pedido con sus importes, para el cliente y para el panel. */
export const OrderLinesTable = ({ lines, total }: OrderLinesTableProps) => {
  const { t, i18n } = useTranslation();

  return (
    <table className={styles.table}>
      <thead>
        <tr>
          <th scope="col">{t('managedOrders.detail.product')}</th>
          <th scope="col">{t('managedOrders.detail.quantity')}</th>
          <th scope="col">{t('managedOrders.detail.unitPrice')}</th>
          <th scope="col">{t('managedOrders.detail.lineTotal')}</th>
        </tr>
      </thead>
      <tbody>
        {lines.map((line) => (
          <tr key={line.slug}>
            <td>{localized(line.name, i18n.language)}</td>
            <td>{line.quantity}</td>
            <td>{formatMoney(line.unitPrice, i18n.language)}</td>
            <td>{formatMoney(line.lineTotal, i18n.language)}</td>
          </tr>
        ))}
      </tbody>
      <tfoot>
        <tr>
          <th scope="row" colSpan={3}>
            {t('managedOrders.detail.total')}
          </th>
          <td>{formatMoney(total, i18n.language)}</td>
        </tr>
      </tfoot>
    </table>
  );
};
