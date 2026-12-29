import type { ReactNode } from 'react';

import styles from './order-card.module.css';

interface OrderCardProps {
  /** Los datos de la franja de arriba, en el mismo orden en todas las tarjetas. */
  facts: { label: string; value: ReactNode }[];
  /** El estado. */
  badges: ReactNode;
  /** Qué pedido es: productos y, en el panel, el cliente. */
  children: ReactNode;
  /** A la derecha si cabe; debajo si no. */
  aside: ReactNode;
  /** Lo que se puede hacer sin salir de la lista, a todo el ancho. */
  actions?: ReactNode;
}

/**
 * Un pedido en una lista, para el cliente y para el panel: franja con sus datos y, debajo, estado, contenido y
 * acciones. El enlace con `orderCardStyles.link` ocupa toda la tarjeta.
 */
export const OrderCard = ({ facts, badges, children, aside, actions }: OrderCardProps) => (
  <article className={styles.card}>
    <dl className={styles.facts}>
      {facts.map(({ label, value }) => (
        <div key={label}>
          <dt>{label}</dt>
          <dd>{value}</dd>
        </div>
      ))}
    </dl>
    <div className={styles.body}>
      <div className={styles.main}>
        <div className={styles.badges}>{badges}</div>
        {children}
      </div>
      {aside}
    </div>
    {actions && <div className={styles.actions}>{actions}</div>}
  </article>
);
