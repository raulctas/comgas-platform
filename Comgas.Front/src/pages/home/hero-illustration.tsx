import cylinder from 'src/assets/products/cilindro-nuevo-10kg.webp';

/** Imagen decorativa de la portada: el cilindro y un punto de entrega. */
export const HeroIllustration = () => (
  <svg viewBox="0 0 320 320" overflow="visible" aria-hidden="true" focusable="false">
    <circle cx="160" cy="160" r="150" fill="#E8F4FB" />
    <circle cx="160" cy="160" r="112" fill="#FFFFFF" opacity="0.7" />
    <image href={cylinder} x="-50" y="8" width="400" height="300" />
    <g transform="translate(228 44)">
      <path d="M36 0C16 0 0 15 0 35c0 26 36 61 36 61s36-35 36-61C72 15 56 0 36 0Z" fill="#FC7800" />
      <circle cx="36" cy="34" r="13" fill="#FFFFFF" />
    </g>
  </svg>
);
