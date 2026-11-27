import { useState } from "react";
import type { ItemRequest } from "../api/items";

type Props = {
    initial?: ItemRequest,
    submitLabel: string,
    onSubmit: (item: ItemRequest) => Promise<boolean>,
    onCancel?: () => void,
}

export function ItemForm({ initial, submitLabel, onSubmit, onCancel }: Props) {
    const [name, setName] = useState(initial?.name ?? '')
    const [quantity, setQuantity] = useState(initial?.quantity ?? 1)
    return (
    <form
      onSubmit={async (e) => {
        e.preventDefault()
        const ok = await onSubmit({ name: name.trim(), quantity })
        if (ok && !initial) {
          setName('')
          setQuantity(1)
        }
      }}
    >
      <fieldset role="group">
        <input aria-label="Name" placeholder="Item name" value={name} onChange={(e) => setName(e.target.value)}
          required maxLength={200} pattern=".*\S.*" />
        <input aria-label="Quantity" type="number" min={1} step={1} required
          value={quantity} onChange={(e) => setQuantity(Number(e.target.value))} />
        <button type="submit">{submitLabel}</button>
        {onCancel && <button type="button" className="secondary" onClick={onCancel}>Cancel</button>}
      </fieldset>
    </form>
  )
}
