import { useTranslation } from 'react-i18next';

import { ContentSection, ContentSectionText } from 'components/content-section';
import { useContent } from 'hooks/use-content';
import { ContentPage } from 'layouts/content-page';
import soapTest from 'src/assets/safety/prueba-agua-jabon.svg';

import { SafetyImage } from './safety-image';
import { SafetySummary } from './safety-summary';
import styles from './safety.module.css';

/** Guía de seguridad del cliente; el índice sigue el orden de las secciones y destaca las de aviso. */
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

  return (
    <ContentPage title={t('safetyPage.title')} lead={t('safetyPage.lead')}>
      <SafetySummary />
      <nav aria-labelledby="safety-index" className={styles.index}>
        <h2 id="safety-index">{t('safetyPage.index')}</h2>
        <ol>
          {/* En el mismo orden que las secciones; las de aviso, destacadas como en el texto. */}
          {sections.map(({ id, tone, content: section }) => (
            <li key={id} className={tone === 'warning' ? styles.urgent : undefined}>
              <a href={`#${id}`}>{section.title}</a>
            </li>
          ))}
        </ol>
      </nav>
      {sections.map(({ id, ordered, tone, content: section }) => (
        <ContentSection key={id} id={id} ordered={ordered} tone={tone} content={section}>
          {id === 'test' && (
            <figure className={styles.figure}>
              <SafetyImage src={soapTest} alt={t('safetyPage.testImageAlt')} />
              <figcaption>{t('safetyPage.testImageCaption')}</figcaption>
            </figure>
          )}
        </ContentSection>
      ))}
    </ContentPage>
  );
};
