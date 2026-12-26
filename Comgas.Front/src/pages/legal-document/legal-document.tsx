import { FileWarning } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router-dom';

import { Alert } from 'components/alert';
import { LegalText } from 'components/legal-text';
import { LEGAL_SECTION } from 'constants/navigation';
import { useContent } from 'hooks/use-content';
import { ContentPage } from 'layouts/content-page';

import styles from './legal-document.module.css';

interface LegalSectionText {
  title: string;
  text?: string[];
  items?: string[];
  after?: string[];
}

interface LegalPart {
  /** Clave del título de la parte, si el documento tiene varias. */
  titleKey?: string;
  sectionsKey: string;
  /** Sección que lleva la tabla (`<documento>.table`) delante de sus párrafos finales. */
  tableAt?: number;
  /** Sección cuya lista es numerada. */
  orderedAt?: number;
}

export interface LegalDocumentProps {
  /** Prefijo del documento en los ficheros de traducción, por ejemplo `privacyPage`. */
  documentKey: 'legalPage' | 'privacyPage' | 'termsPage';
  parts: LegalPart[];
}

const VERSION = '0.1';

/**
 * Texto legal en borrador (Textos legales): aviso de borrador, versión y huecos
 * pendientes marcados. El mismo texto en español e inglés.
 */
export const LegalDocument = ({ documentKey, parts }: LegalDocumentProps) => {
  const { t } = useTranslation();
  const content = useContent();
  const { pathname } = useLocation();

  const renderTable = () => {
    const headers = content<string[]>(`${documentKey}.tableHeaders`);
    const rows = content<string[][]>(`${documentKey}.table`);
    return (
      <div
        className={styles.tableWrapper}
        role="region"
        aria-label={t('legalDocument.tableLabel')}
        // Se desplaza hacia los lados en el móvil: sin foco no se podría con el teclado.
        tabIndex={0}
      >
        <table className={styles.table}>
          <thead>
            <tr>
              {headers.map((header) => (
                <th key={header} scope="col">
                  {header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rows.map(([who, ...cells]) => (
              <tr key={who}>
                <th scope="row">{who}</th>
                {cells.map((cell) => (
                  <td key={cell}>{cell}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    );
  };

  return (
    <ContentPage title={t(`${documentKey}.title`)}>
      <div className={styles.meta}>
        <Alert variant="warning" title={t('legalDocument.draftTitle')}>
          {t('legalDocument.draftText')}
        </Alert>
        <p className={styles.version}>
          <FileWarning aria-hidden="true" size={18} />
          <span>{t('legalDocument.version', { version: VERSION })}</span>
        </p>
        <p className={styles.prevails}>{t('legalDocument.prevails')}</p>
      </div>

      {parts.map(({ titleKey, sectionsKey, tableAt, orderedAt }) => {
        const sections = content<LegalSectionText[]>(sectionsKey);
        const Heading = titleKey ? 'h3' : 'h2';
        return (
          <div key={sectionsKey} className={styles.part}>
            {titleKey && <h2 className={styles.partTitle}>{t(titleKey)}</h2>}
            {sections.map((section, index) => {
              const List = index === orderedAt ? 'ol' : 'ul';
              return (
                <section key={section.title} className={styles.section}>
                  <Heading className={styles.sectionTitle}>{section.title}</Heading>
                  {section.text?.map((paragraph) => (
                    <p key={paragraph}>
                      <LegalText text={paragraph} />
                    </p>
                  ))}
                  {section.items && (
                    <List className={styles.list}>
                      {section.items.map((item) => (
                        <li key={item}>
                          <LegalText text={item} />
                        </li>
                      ))}
                    </List>
                  )}
                  {index === tableAt && renderTable()}
                  {section.after?.map((paragraph) => (
                    <p key={paragraph}>
                      <LegalText text={paragraph} />
                    </p>
                  ))}
                </section>
              );
            })}
          </div>
        );
      })}

      <nav aria-labelledby="legal-others" className={styles.others}>
        <h2 id="legal-others">{t('legalDocument.otherDocuments')}</h2>
        <ul>
          {LEGAL_SECTION.items
            .filter(({ to }) => to !== pathname)
            .map(({ id, to }) => (
              <li key={id}>
                <Link to={to}>{t(`nav.items.${id}`)}</Link>
              </li>
            ))}
        </ul>
      </nav>
    </ContentPage>
  );
};

/** Los tres textos legales de la web. */
export const LegalNotice = () => (
  <LegalDocument documentKey="legalPage" parts={[{ sectionsKey: 'legalPage.sections' }]} />
);

export const PrivacyPolicy = () => (
  <LegalDocument
    documentKey="privacyPage"
    parts={[{ sectionsKey: 'privacyPage.sections', tableAt: 1 }]}
  />
);

export const Terms = () => (
  <LegalDocument
    documentKey="termsPage"
    parts={[
      { titleKey: 'termsPage.partsTitle.0', sectionsKey: 'termsPage.service', orderedAt: 3 },
      { titleKey: 'termsPage.partsTitle.1', sectionsKey: 'termsPage.sale' },
    ]}
  />
);
