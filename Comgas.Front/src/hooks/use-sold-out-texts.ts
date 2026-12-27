import { useTranslation } from 'react-i18next';

import type { PickupPoint } from 'interfaces/catalog';
import { formatDay } from 'libs/format';

/**
 * Disculpas por lo agotado en un punto, con el día en que vuelve si se sabe: una frase por
 * fecha y otra para lo que no la tiene.
 */
export const useSoldOutTexts = () => {
  const { t, i18n } = useTranslation();
  return (
    { backOnSale }: PickupPoint,
    productIds: string[],
    nameOf: (productId: string) => string,
  ) =>
    [...new Set(productIds.map((id) => backOnSale[id]))].map((date) => {
      const products = new Intl.ListFormat(i18n.language).format(
        productIds.filter((id) => backOnSale[id] === date).map(nameOf),
      );
      return date
        ? t('pickupPoints.soldOutUntil', { products, date: formatDay(date, i18n.language) })
        : t('pickupPoints.soldOut', { products });
    });
};
