import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Button, ButtonLink } from './button';

describe('Button', () => {
  it('es un botón de tipo button por defecto y responde al clic', async () => {
    const onClick = vi.fn();
    renderWithProviders(<Button onClick={onClick}>Comprar</Button>);

    const button = screen.getByRole('button', { name: 'Comprar' });
    expect(button).toHaveAttribute('type', 'button');
    await userEvent.click(button);
    expect(onClick).toHaveBeenCalledTimes(1);
  });

  it('cargando: queda bloqueado y lo anuncia', async () => {
    const onClick = vi.fn();
    renderWithProviders(
      <Button isLoading onClick={onClick}>
        Guardar
      </Button>,
    );

    const button = screen.getByRole('button', { name: 'Guardar' });
    expect(button).toBeDisabled();
    expect(button).toHaveAttribute('aria-busy', 'true');
    await userEvent.click(button);
    expect(onClick).not.toHaveBeenCalled();
  });

  it('desactivado: no responde al clic', async () => {
    const onClick = vi.fn();
    renderWithProviders(
      <Button disabled onClick={onClick}>
        Pagar
      </Button>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Pagar' }));
    expect(onClick).not.toHaveBeenCalled();
  });

  it('aplica la variante y el tamaño', () => {
    renderWithProviders(
      <Button variant="secondary" size="lg" fullWidth>
        Contratar
      </Button>,
    );

    expect(screen.getByRole('button')).toHaveClass('secondary', 'lg', 'fullWidth');
  });

  it('ButtonLink es un enlace', () => {
    renderWithProviders(<ButtonLink to="/products">Ver servicios</ButtonLink>);

    expect(screen.getByRole('link', { name: 'Ver servicios' })).toHaveAttribute(
      'href',
      '/products',
    );
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(
      <>
        <Button>Comprar</Button>
        <Button variant="outline" disabled>
          Pagar
        </Button>
        <ButtonLink to="/">Inicio</ButtonLink>
      </>,
    );

    expect(await axe(container)).toHaveNoViolations();
  });
});
