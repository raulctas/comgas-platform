import { screen } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { TextareaField } from './textarea-field';

describe('TextareaField', () => {
  it('muestra la etiqueta y el error', async () => {
    const { container } = renderWithProviders(
      <TextareaField label="Mensaje" error="Escribe tu mensaje" required />,
    );

    const textarea = screen.getByRole('textbox', { name: /Mensaje/ });
    expect(textarea.tagName).toBe('TEXTAREA');
    expect(textarea).toHaveAttribute('aria-invalid', 'true');
    expect(await axe(container)).toHaveNoViolations();
  });
});
