import { ChevronDown } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { useContent } from 'hooks/use-content';
import { ContentPage } from 'layouts/content-page';

import styles from './faq.module.css';

interface FaqGroup {
  title: string;
  questions: { q: string; a: string[] }[];
}

/** Preguntas frecuentes en desplegables nativos (accesibles con teclado y lector de pantalla). */
export const Faq = () => {
  const { t } = useTranslation();
  const groups = useContent()<FaqGroup[]>('faqPage.groups');

  return (
    <ContentPage title={t('faqPage.title')} lead={t('faqPage.lead')}>
      {groups.map((group) => (
        <section key={group.title} aria-label={group.title} className={styles.group}>
          <h2>{group.title}</h2>
          <div className={styles.questions}>
            {group.questions.map(({ q, a }) => (
              <details key={q} className={styles.question}>
                <summary>
                  <span>{q}</span>
                  <ChevronDown aria-hidden="true" size={20} className={styles.chevron} />
                </summary>
                <div className={styles.answer}>
                  {a.map((paragraph) => (
                    <p key={paragraph}>{paragraph}</p>
                  ))}
                </div>
              </details>
            ))}
          </div>
        </section>
      ))}
    </ContentPage>
  );
};
