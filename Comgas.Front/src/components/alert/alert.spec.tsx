import { screen } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Alert } from './alert';

describe('Alert', () => {
  it('un error se anuncia enseguida', () => {
    renderWithProviders(<Alert variant="error" title="No se pudo enviar" />);

    expect(screen.getByRole('alert')).toHaveTextContent('No se pudo enviar');
  });

  it.each(['info', 'success', 'warning'] as const)('%s se anuncia como estado', (variant) => {
    renderWithProviders(<Alert variant={variant}>Versión de demostración</Alert>);

    expect(screen.getByRole('status')).toHaveTextContent('Versión de demostración');
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(
      <Alert variant="warning" title="Aviso" action={<a href="/contact">Contactar</a>}>
        El pago en línea estará disponible próximamente.
      </Alert>,
    );

    expect(await axe(container)).toHaveNoViolations();
  });
});
