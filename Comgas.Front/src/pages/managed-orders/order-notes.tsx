import { FormEvent, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PanelLog, PanelSection, panelStyles } from 'components/panel';
import { TextareaField } from 'components/textarea-field';
import type { ManagedOrder } from 'interfaces/managed-orders';
import { useAddOrderNote } from 'queries/managed-orders';

/** El límite de la API. */
const NOTE_MAX_LENGTH = 500;

/** Notas internas del pedido, la más reciente primero, y el formulario para añadir otra. */
export const OrderNotes = ({ order, canManage }: { order: ManagedOrder; canManage: boolean }) => {
  const { t } = useTranslation();
  const [note, setNote] = useState('');
  const [isAdding, setIsAdding] = useState(false);
  const fieldRef = useRef<HTMLTextAreaElement>(null);
  const add = useAddOrderNote(order.reservationCode);
  const notes = order.timeline.filter((event) => event.isNote).reverse();

  useEffect(() => {
    if (isAdding) fieldRef.current?.focus();
  }, [isAdding]);

  const close = () => {
    setIsAdding(false);
    setNote('');
    add.reset();
  };

  const submit = (event: FormEvent) => {
    event.preventDefault();
    add.mutate(note.trim(), { onSuccess: close });
  };

  if (!canManage && notes.length === 0) {
    return null;
  }

  return (
    <PanelSection title={t('managedOrders.notes.title')}>
      {notes.length > 0 && (
        <PanelLog
          entries={notes.map((item) => ({
            id: `${item.occurredAt}-${item.note ?? ''}`,
            at: item.occurredAt,
            author: item.author,
            text: item.note,
          }))}
        />
      )}
      {isAdding ? (
        <form className={panelStyles.form} onSubmit={submit}>
          <TextareaField
            ref={fieldRef}
            label={t('managedOrders.notes.label')}
            hint={t('managedOrders.notes.hint')}
            rows={2}
            maxLength={NOTE_MAX_LENGTH}
            value={note}
            onChange={(event) => setNote(event.target.value)}
          />
          {add.isError && <Alert variant="error">{t('managedOrders.notes.error')}</Alert>}
          <div className={panelStyles.actions}>
            <Button type="submit" isLoading={add.isPending} disabled={!note.trim()}>
              {t('managedOrders.notes.save')}
            </Button>
            <Button variant="ghost" disabled={add.isPending} onClick={close}>
              {t('managedOrders.changeStatus.cancel')}
            </Button>
          </div>
        </form>
      ) : (
        canManage && (
          <div className={panelStyles.actions}>
            <Button variant="outline" onClick={() => setIsAdding(true)}>
              {t('managedOrders.notes.add')}
            </Button>
          </div>
        )
      )}
    </PanelSection>
  );
};
