import { Trans } from 'react-i18next';

import { COMPANY } from 'constants/company';
import { phoneHref } from 'libs/format';

/** El teléfono de guardia, para averías y fugas. Un enlace, para llamar con un toque desde el móvil. */
export const GuardPhone = () => (
  <p>
    <strong>
      <Trans
        i18nKey="guardPhone"
        values={{ phone: COMPANY.guardPhone }}
        components={{
          phone: <a href={phoneHref(COMPANY.guardPhone)} style={{ whiteSpace: 'nowrap' }} />,
        }}
      />
    </strong>
  </p>
);
