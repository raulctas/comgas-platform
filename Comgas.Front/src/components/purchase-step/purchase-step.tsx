import { Check, Lock } from 'lucide-react';
import { ReactNode, useEffect, useRef } from 'react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';

import styles from './purchase-step.module.css';

export type PurchaseStepStatus = 'open' | 'done' | 'locked';

interface PurchaseStepProps {
  number: number;
  title: string;
  status: PurchaseStepStatus;
  /** Resumen cuando el paso está cerrado. */
  summary?: ReactNode;
  onChange?: () => void;
  children?: ReactNode;
}

/** Paso de la compra: abierto con su contenido, cerrado con resumen y "Cambiar", o bloqueado. */
export const PurchaseStep = ({
  number,
  title,
  status,
  summary,
  onChange,
  children,
}: PurchaseStepProps) => {
  const { t } = useTranslation();
  const headingId = `purchase-step-${number}`;
  const headingRef = useRef<HTMLHeadingElement>(null);
  const previousStatus = useRef(status);

  // Al abrirse (no al cargar la página), el foco y la vista van a su título: en
  // móvil el paso nuevo quedaría fuera de la pantalla.
  useEffect(() => {
    if (status === 'open' && previousStatus.current !== 'open') {
      headingRef.current?.focus();
      headingRef.current?.scrollIntoView?.({ block: 'start', behavior: 'smooth' });
    }
    previousStatus.current = status;
  }, [status]);

  return (
    <section
      aria-labelledby={headingId}
      aria-current={status === 'open' ? 'step' : undefined}
      className={`${styles.step} ${styles[status]}`}
    >
      <header className={styles.header}>
        <span className={styles.badge} aria-hidden="true">
          {status === 'done' ? (
            <Check size={18} />
          ) : status === 'locked' ? (
            <Lock size={16} />
          ) : (
            number
          )}
        </span>
        <h2 id={headingId} ref={headingRef} tabIndex={-1} className={styles.title}>
          <span className="visually-hidden">{t('buyPage.stepOf', { number, total: 3 })} </span>
          {title}
        </h2>
        {status === 'done' && onChange && (
          <Button variant="outline" onClick={onChange}>
            {t('buyPage.change')}
            <span className="visually-hidden"> {title}</span>
          </Button>
        )}
      </header>
      {status === 'done' && summary && <div className={styles.summary}>{summary}</div>}
      {status === 'open' && <div className={styles.body}>{children}</div>}
    </section>
  );
};
