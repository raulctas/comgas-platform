import { readdirSync, readFileSync, statSync } from 'node:fs';
import { extname, join, resolve } from 'node:path';

/**
 * Diseño de la web, Accesibilidad y rendimiento: imágenes en WebP con tamaño
 * declarado. Hoy la web solo usa SVG; cuando lleguen las fotos del cliente, estos tests
 * impiden subirlas en otro formato o sin tamaño.
 */
const ROOT = resolve(__dirname, '../..');

const filesIn = (folder: string): string[] =>
  readdirSync(folder).flatMap((name) => {
    const path = join(folder, name);
    return statSync(path).isDirectory() ? filesIn(path) : [path];
  });

const projectFiles = [...filesIn(join(ROOT, 'src')), ...filesIn(join(ROOT, 'public'))];

/** Los iconos del teléfono, la vista previa de los enlaces y los correos no admiten WebP. */
const BRAND_PNG = [
  'apple-touch-icon.png',
  'icon-192.png',
  'icon-512.png',
  'icon-maskable-512.png',
  'logo-email.png',
  'og-image.png',
].map((name) => join(ROOT, 'public', name));

describe('imágenes', () => {
  it('los iconos que nombran index.html y el manifiesto existen', () => {
    const html = readFileSync(join(ROOT, 'index.html'), 'utf8');
    const manifest = JSON.parse(readFileSync(join(ROOT, 'public/site.webmanifest'), 'utf8')) as {
      icons: { src: string }[];
    };
    const named = [
      ...[...html.matchAll(/<link rel="[^"]*"[^>]*href="([^"]+)"/g)].map(([, href]) => href),
      ...[...html.matchAll(/content="https:\/\/www\.energycomgas\.com([^"]+)"/g)].map(
        ([, path]) => path,
      ),
      ...manifest.icons.map(({ src }) => src),
    ];

    expect(named).toHaveLength(8);
    const files = named.map((path) => path.split('?')[0]);
    expect(files.filter((path) => !projectFiles.includes(join(ROOT, 'public', path)))).toEqual([]);

    // Sin la misma versión en todos, el navegador seguiría mostrando algún icono antiguo.
    const versions = named.filter((path) => path !== '/og-image.png').map((p) => p.split('?')[1]);
    expect(new Set(versions).size).toBe(1);
    expect(versions[0]).toMatch(/^v=\d+$/);
  });

  it('las imágenes de mapa de bits son WebP, salvo las de la marca', () => {
    const raster = projectFiles.filter(
      (file) =>
        !BRAND_PNG.includes(file) &&
        ['.png', '.jpg', '.jpeg', '.gif', '.bmp', '.avif'].includes(extname(file).toLowerCase()),
    );
    expect(raster).toEqual([]);
  });

  it('cada <img> declara su ancho y su alto (sin saltos al cargar)', () => {
    const withoutSize = projectFiles
      .filter((file) => file.endsWith('.tsx'))
      .flatMap((file) =>
        [...readFileSync(file, 'utf8').matchAll(/<img\b[^>]*>/g)]
          .map(([tag]) => tag)
          .filter((tag) => !/\swidth=/.test(tag) || !/\sheight=/.test(tag))
          .map((tag) => `${file}: ${tag}`),
      );
    expect(withoutSize).toEqual([]);
  });

  it('los SVG en línea llevan viewBox para escalar sin deformarse', () => {
    const withoutViewBox = projectFiles
      .filter((file) => file.endsWith('.tsx'))
      .flatMap((file) =>
        [...readFileSync(file, 'utf8').matchAll(/<svg\b[^>]*>/g)]
          .map(([tag]) => tag)
          .filter((tag) => !/viewBox=/.test(tag))
          .map((tag) => `${file}: ${tag}`),
      );
    expect(withoutViewBox).toEqual([]);
  });
});
