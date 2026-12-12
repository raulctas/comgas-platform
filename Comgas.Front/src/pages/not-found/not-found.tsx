import { ArrowRight, MapPinOff } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';

import styles from './not-found.module.css';

const SUGGESTED_LINKS = [
  { id: 'allProducts', to: routes.products },
  { id: 'pickupPoints', to: routes.pickupPoints },
  { id: 'faq', to: routes.faq },
  { id: 'contact', to: routes.contact },
];

export const NotFound = () => {
  const { t } = useTranslation();
  usePageTitle(t('notFound.title'));

  return (
    <div className={styles.notFound}>
      <MapPinOff aria-hidden="true" size={48} className={styles.icon} />
      <p className={styles.code}>{t('notFound.code')}</p>
      <h1>{t('notFound.title')}</h1>
      <p className={styles.text}>{t('notFound.text')}</p>
      <ButtonLink to={routes.home} size="lg">
        {t('common.homeLink')}
      </ButtonLink>

      <nav aria-labelledby="not-found-links" className={styles.suggestions}>
        <h2 id="not-found-links" className={styles.suggestionsTitle}>
          {t('notFound.suggestions')}
        </h2>
        <ul>
          {SUGGESTED_LINKS.map((link) => (
            <li key={link.id}>
              <Link to={link.to}>
                {t(`nav.items.${link.id}`)}
                <ArrowRight aria-hidden="true" size={16} />
              </Link>
            </li>
          ))}
        </ul>
      </nav>
    </div>
  );
};
