import { useTranslation } from 'react-i18next';

import { PageLoader } from 'components/page-loader';
import { PublicLayout } from 'layouts/public-layout';
import { StaffLayout } from 'layouts/staff-layout';
import { isStaff, useCurrentUser } from 'queries/accounts';

/**
 * Páginas de /account: un cliente las ve dentro de la web; un gestor o un administrador, con su
 * propia estructura, sin la web pública. Espera a saber quién es para no mostrar la que no toca.
 */
export const AccountAreaLayout = () => {
  const { t } = useTranslation();
  const user = useCurrentUser();

  if (user.isPending) {
    return <PageLoader label={t('common.loading')} />;
  }
  return isStaff(user.data) ? <StaffLayout /> : <PublicLayout />;
};
