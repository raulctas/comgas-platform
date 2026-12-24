import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes, useLocation } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { TestPayment } from './test-payment';

const Where = () => {
  const { pathname, search } = useLocation();
  return <p>{pathname + search}</p>;
};

const renderPage = (language = 'es') =>
  renderWithProviders(
    <Routes>
      <Route path="/test-payment/:paymentId" element={<TestPayment />} />
      <Route path="*" element={<Where />} />
    </Routes>,
    { route: '/test-payment/p-1?order=ABCDEFGHJK&amount=42.50&currency=USD', language },
  );

describe('TestPayment', () => {
  afterEach(() => vi.restoreAllMocks());

  it('enseña el pedido y el total y avisa de que no se cobra nada', async () => {
    const { container } = renderPage();

    expect(screen.getByRole('heading', { name: 'Pago de prueba' })).toBeInTheDocument();
    expect(screen.getByText('ABCDEFGHJK')).toBeInTheDocument();
    expect(screen.getByText(/42,50\sUS\$/)).toBeInTheDocument();
    expect(screen.getByText(/Aquí no se cobra nada/)).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it.each([
    ['Approve the payment', true, 'ok'],
    ['Reject the payment', false, 'failed'],
  ])('%s vuelve al pedido con el resultado', async (name, succeeded, result) => {
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });
    renderPage('en');

    await userEvent.setup().click(screen.getByRole('button', { name }));

    expect(
      await screen.findByText(`/account/my-orders/ABCDEFGHJK?payment=${result}`),
    ).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/fake-payments/p-1/result', { succeeded });
  });

  it('si el pago ya había terminado, lleva de vuelta al pedido', async () => {
    vi.spyOn(apiClient, 'put').mockRejectedValue(new ApiError(409));
    renderPage();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Aprobar el pago' }));

    expect(await screen.findByRole('link', { name: 'Volver al pedido' })).toHaveAttribute(
      'href',
      '/account/my-orders/ABCDEFGHJK',
    );
  });
});
