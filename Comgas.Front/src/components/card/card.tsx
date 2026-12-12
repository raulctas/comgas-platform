import { HTMLAttributes, ReactNode } from 'react';

import styles from './card.module.css';

export interface CardProps extends HTMLAttributes<HTMLElement> {
  as?: 'div' | 'article' | 'section' | 'li' | 'aside';
  padding?: 'md' | 'lg';
  tone?: 'default' | 'muted' | 'highlight';
  /** Eleva la tarjeta al pasar el ratón (tarjetas que enlazan a algo). */
  interactive?: boolean;
  children: ReactNode;
}

/** Contenedor con borde, radio y sombra suave. */
export const Card = ({
  as: Element = 'div',
  padding = 'md',
  tone = 'default',
  interactive = false,
  className,
  children,
  ...rest
}: CardProps) => (
  <Element
    className={[
      styles.card,
      styles[padding],
      styles[tone],
      interactive && styles.interactive,
      className,
    ]
      .filter(Boolean)
      .join(' ')}
    {...rest}
  >
    {children}
  </Element>
);
