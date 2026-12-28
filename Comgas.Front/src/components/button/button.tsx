import { ButtonHTMLAttributes, forwardRef, ReactNode } from 'react';
import { Link, LinkProps } from 'react-router-dom';

import { Spinner } from 'components/spinner';

import styles from './button.module.css';

export type ButtonVariant = 'primary' | 'outline' | 'ghost' | 'danger';
export type ButtonSize = 'md' | 'lg';

interface ButtonLookProps {
  /**
   * primary: la acción principal; outline: las demás; ghost: solo cancelar o volver; danger: confirmar lo que
   * no se puede deshacer.
   */
  variant?: ButtonVariant;
  size?: ButtonSize;
  fullWidth?: boolean;
  iconStart?: ReactNode;
  iconEnd?: ReactNode;
}

const buttonClassName = (
  { variant = 'primary', size = 'md', fullWidth = false }: ButtonLookProps,
  extra?: string,
) =>
  [styles.button, styles[variant], styles[size], fullWidth && styles.fullWidth, extra]
    .filter(Boolean)
    .join(' ');

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement>, ButtonLookProps {
  /** Muestra el indicador de carga y bloquea el botón. */
  isLoading?: boolean;
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(
  (
    {
      variant,
      size,
      fullWidth,
      iconStart,
      iconEnd,
      isLoading = false,
      disabled,
      type = 'button',
      className,
      children,
      ...rest
    },
    ref,
  ) => (
    <button
      ref={ref}
      type={type}
      className={buttonClassName({ variant, size, fullWidth }, className)}
      disabled={disabled || isLoading}
      aria-busy={isLoading || undefined}
      {...rest}
    >
      {isLoading ? <Spinner size="sm" /> : iconStart}
      <span>{children}</span>
      {!isLoading && iconEnd}
    </button>
  ),
);
Button.displayName = 'Button';

export type ButtonLinkProps = LinkProps & ButtonLookProps;

/** Enlace con aspecto de botón, para navegar (no para acciones). */
export const ButtonLink = forwardRef<HTMLAnchorElement, ButtonLinkProps>(
  ({ variant, size, fullWidth, iconStart, iconEnd, className, children, ...rest }, ref) => (
    <Link ref={ref} className={buttonClassName({ variant, size, fullWidth }, className)} {...rest}>
      {iconStart}
      <span>{children}</span>
      {iconEnd}
    </Link>
  ),
);
ButtonLink.displayName = 'ButtonLink';
