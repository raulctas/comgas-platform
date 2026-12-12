import { readdirSync, readFileSync, statSync } from 'node:fs';
import { extname, join, resolve } from 'node:path';

/**
 * Diseño de la web, Accesibilidad y rendimiento: imágenes en WebP con tamaño
 * declarado. Hoy la web solo usa SVG (ilustraciones y favicon); cuando lleguen las
 * fotos del cliente, estos tests impiden subirlas en otro formato o sin tamaño.
 */
const ROOT = resolve(__dirname, '../..');

const filesIn = (folder: string): string[] =>
  readdirSync(folder).flatMap((name) => {
    const path = join(folder, name);
    return statSync(path).isDirectory() ? filesIn(path) : [path];
  });

const projectFiles = [...filesIn(join(ROOT, 'src')), ...filesIn(join(ROOT, 'public'))];

describe('imágenes', () => {
  it('las imágenes de mapa de bits son WebP', () => {
    const raster = projectFiles.filter((file) =>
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
