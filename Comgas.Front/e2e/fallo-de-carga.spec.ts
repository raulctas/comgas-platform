import { expect, test } from '@playwright/test';

const PAGE_CSS = /\/assets\/about-us-[^/]+\.css$/;

test('si falla la descarga de una página, se recarga sola y se ve', async ({ page }) => {
  let requests = 0;
  await page.route(PAGE_CSS, (route) => {
    requests += 1;
    return requests === 1 ? route.abort() : route.continue();
  });

  await page.goto('/about-us');

  await expect(page.getByRole('heading', { level: 1, name: 'Quiénes somos' })).toBeVisible();
  expect(requests).toBe(2);
});

test('si sigue fallando, avisa y deja reintentar', async ({ page }) => {
  let requests = 0;
  await page.route(PAGE_CSS, (route) => {
    requests += 1;
    return route.abort();
  });

  await page.goto('/about-us');

  await expect(
    page.getByRole('heading', { level: 1, name: 'No hemos podido cargar la página' }),
  ).toBeVisible();
  expect(requests).toBe(2);

  await page.unroute(PAGE_CSS);
  await page.getByRole('button', { name: 'Reintentar' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Quiénes somos' })).toBeVisible();
});

test('si no llegan los textos, avisa en vez de enseñar las claves', async ({ page }) => {
  const LOCALES = /\/locales\//;
  await page.route(LOCALES, (route) => route.fulfill({ status: 404 }));

  await page.goto('/about-us');
  await expect(
    page.getByRole('heading', { level: 1, name: 'No hemos podido cargar la página' }),
  ).toBeVisible();

  await page.unroute(LOCALES);
  await page.getByRole('button', { name: 'Reintentar · Try again' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Quiénes somos' })).toBeVisible();
});
