import { CircleAlert, Info } from 'lucide-react';
import { ReactNode } from 'react';

import styles from './content-section.module.css';

/** Un punto de una lista: texto suelto o con una etiqueta destacada delante. */
export type ContentItem = string | { label: string; text: string };

/** Textos de una sección tal como vienen de los ficheros de traducción. */
export interface ContentSectionText {
  title: string;
  text?: string[];
  items?: ContentItem[];
  /** Párrafos después de la lista. */
  after?: string[];
}

interface ContentSectionProps {
  content: ContentSectionText;
  id?: string;
  ordered?: boolean;
  /** `warning`: emergencias y límites; `info`: notas. */
  tone?: 'default' | 'warning' | 'info';
  headingLevel?: 2 | 3;
  children?: ReactNode;
}

const renderItem = (item: ContentItem) =>
  typeof item === 'string' ? (
    item
  ) : (
    <>
      <strong>{item.label}</strong> {item.text}
    </>
  );

/** Sección de una página de contenido: título, párrafos y lista, con un tono opcional. */
export const ContentSection = ({
  content,
  id,
  ordered = false,
  tone = 'default',
  headingLevel = 2,
  children,
}: ContentSectionProps) => {
  const Heading = `h${headingLevel}` as const;
  const List = ordered ? 'ol' : 'ul';
  const headingId = id ? `${id}-title` : undefined;
  const Icon = tone === 'warning' ? CircleAlert : Info;

  return (
    <section id={id} aria-labelledby={headingId} className={`${styles.section} ${styles[tone]}`}>
      <Heading id={headingId} className={styles.title}>
        {tone !== 'default' && <Icon aria-hidden="true" size={24} className={styles.icon} />}
        {content.title}
      </Heading>
      {content.text?.map((paragraph) => <p key={paragraph}>{paragraph}</p>)}
      {content.items && content.items.length > 0 && (
        <List className={ordered ? styles.ordered : styles.list}>
          {content.items.map((item) => (
            <li key={typeof item === 'string' ? item : item.label}>{renderItem(item)}</li>
          ))}
        </List>
      )}
      {content.after?.map((paragraph) => <p key={paragraph}>{paragraph}</p>)}
      {children}
    </section>
  );
};
