/** Ilustración decorativa de la portada: un cilindro de gas junto a un punto de entrega. */
export const HeroIllustration = () => (
  <svg viewBox="0 0 320 320" aria-hidden="true" focusable="false">
    <circle cx="160" cy="160" r="150" fill="#E8F4FB" />
    <circle cx="160" cy="160" r="112" fill="#FFFFFF" opacity="0.7" />
    <ellipse cx="150" cy="276" rx="78" ry="12" fill="#002A6E" opacity="0.12" />
    <rect x="118" y="44" width="64" height="26" rx="8" fill="#002A6E" />
    <rect x="138" y="30" width="24" height="18" rx="5" fill="#5A6880" />
    <path
      d="M100 96c0-17 14-30 31-30h38c17 0 31 13 31 30v158c0 11-9 20-20 20h-60c-11 0-20-9-20-20V96Z"
      fill="#002A6E"
    />
    <rect x="100" y="132" width="100" height="44" fill="#FC7800" />
    <text
      x="150"
      y="161"
      textAnchor="middle"
      fontFamily="Space Grotesk, sans-serif"
      fontWeight="700"
      fontSize="22"
      fill="#002A6E"
    >
      GLP
    </text>
    <rect x="116" y="196" width="10" height="56" rx="5" fill="#FFFFFF" opacity="0.18" />
    <g transform="translate(212 70)">
      <path d="M36 0C16 0 0 15 0 35c0 26 36 61 36 61s36-35 36-61C72 15 56 0 36 0Z" fill="#FC7800" />
      <circle cx="36" cy="34" r="13" fill="#FFFFFF" />
    </g>
    <path
      d="M232 196c10-14 26-14 36 0"
      stroke="#002A6E"
      strokeWidth="6"
      fill="none"
      strokeLinecap="round"
      opacity="0.25"
    />
  </svg>
);
