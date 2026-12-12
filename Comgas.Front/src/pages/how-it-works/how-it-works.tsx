import { ArrowRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { ContentSection, ContentSectionText } from 'components/content-section';
import { routes } from 'constants/routes';
import { useContent } from 'hooks/use-content';
import { ContentPage } from 'layouts/content-page';

import styles from './how-it-works.module.css';

const SECTIONS = [
  { id: 'contract', ordered: false },
  { id: 'buy', ordered: true },
  { id: 'afterPayment', ordered: false },
  { id: 'pickup', ordered: false },
] as const;

/** Cómo funciona, paso a paso, y política de envase. */
export const HowItWorks = () => {
  const { t } = useTranslation();
  const content = useContent();

  return (
    <ContentPage title={t('howItWorksPage.title')} lead={t('howItWorksPage.lead')}>
      {SECTIONS.map(({ id, ordered }) => (
        <ContentSection
          key={id}
          id={id}
          ordered={ordered}
          content={content<ContentSectionText>(`howItWorksPage.sections.${id}`)}
        />
      ))}
      <div className={styles.ctas}>
        <ButtonLink
          to={routes.contract}
          size="lg"
          iconEnd={<ArrowRight aria-hidden="true" size={20} />}
        >
          {t('home.hero.contractCta')}
        </ButtonLink>
        <ButtonLink to={routes.buy} size="lg" variant="secondary">
          {t('home.hero.buyCta')}
        </ButtonLink>
      </div>
      <ContentSection
        id="container"
        tone="warning"
        content={content<ContentSectionText>('howItWorksPage.sections.container')}
      />
      <ContentSection
        id="limits"
        tone="info"
        content={content<ContentSectionText>('howItWorksPage.sections.limits')}
      />
    </ContentPage>
  );
};
