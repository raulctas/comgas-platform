import { useTranslation } from 'react-i18next';

import { ContentSection, ContentSectionText } from 'components/content-section';
import { useContent } from 'hooks/use-content';
import { ContentPage } from 'layouts/content-page';

import styles from './safety.module.css';

/** Guía de seguridad del cliente; la emergencia va primero en el índice y destacada. */
const SECTIONS = [
  { id: 'location', ordered: false, tone: 'default' },
  { id: 'connect', ordered: true, tone: 'default' },
  { id: 'test', ordered: true, tone: 'default' },
  { id: 'daily', ordered: false, tone: 'default' },
  { id: 'emergency', ordered: true, tone: 'warning' },
  { id: 'limits', ordered: false, tone: 'warning' },
] as const;

export const Safety = () => {
  const { t } = useTranslation();
  const content = useContent();
  const sections = SECTIONS.map((section) => ({
    ...section,
    content: content<ContentSectionText>(`safetyPage.sections.${section.id}`),
  }));
  const emergency = sections.find(({ id }) => id === 'emergency')!;

  return (
    <ContentPage title={t('safetyPage.title')} lead={t('safetyPage.lead')}>
      <nav aria-labelledby="safety-index" className={styles.index}>
        <h2 id="safety-index">{t('safetyPage.index')}</h2>
        <ol>
          <li className={styles.urgent}>
            <a href="#emergency">{emergency.content.title}</a>
          </li>
          {sections
            .filter(({ id }) => id !== 'emergency')
            .map(({ id, content: section }) => (
              <li key={id}>
                <a href={`#${id}`}>{section.title}</a>
              </li>
            ))}
        </ol>
      </nav>
      {sections.map(({ id, ordered, tone, content: section }) => (
        <ContentSection key={id} id={id} ordered={ordered} tone={tone} content={section} />
      ))}
    </ContentPage>
  );
};
