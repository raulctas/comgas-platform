import { useTranslation } from 'react-i18next';

import { ContentSection, ContentSectionText } from 'components/content-section';
import { useContent } from 'hooks/use-content';
import { ContentPage } from 'layouts/content-page';

import styles from './rights.module.css';

const GROUPS = [
  { id: 'company', sections: ['companyDuties', 'companyRights'] },
  { id: 'customer', sections: ['customerRights', 'customerDuties'] },
] as const;

/** Derechos y deberes de la empresa y de los clientes (texto del cliente ya ajustado). */
export const Rights = () => {
  const { t } = useTranslation();
  const content = useContent();

  return (
    <ContentPage title={t('rightsPage.title')} lead={t('rightsPage.lead')}>
      {GROUPS.map((group) => (
        <div key={group.id} className={styles.group}>
          <h2 className={styles.groupTitle}>{t(`rightsPage.${group.id}Title`)}</h2>
          {group.sections.map((id) => (
            <ContentSection
              key={id}
              id={id}
              headingLevel={3}
              content={content<ContentSectionText>(`rightsPage.sections.${id}`)}
            />
          ))}
        </div>
      ))}
    </ContentPage>
  );
};
