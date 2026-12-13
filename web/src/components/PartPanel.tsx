import type { Part } from "../types";

interface Props {
  part: Part | null;
  allParts: Part[];
  onClose: () => void;
  onSelect: (id: string) => void;
}

export default function PartPanel({ part, allParts, onClose, onSelect }: Props) {
  if (!part) {
    return (
      <div className="panel empty">
        <h2>Selected part</h2>
        <p className="muted">Click a row in the table. The chat will then understand "this part".</p>
      </div>
    );
  }

  const nameOf = (id: string) => allParts.find((p) => p.id === id)?.name ?? id;

  return (
    <div className="panel">
      <div className="panel-head">
        <h2>{part.name}</h2>
        <button className="icon-btn" onClick={onClose} aria-label="Close">
          ✕
        </button>
      </div>

      <dl>
        <dt>ID</dt>
        <dd>{part.id}</dd>
        <dt>Assembly</dt>
        <dd>{part.assembly}</dd>
        <dt>Material</dt>
        <dd>{part.material}</dd>
        <dt>Supplier</dt>
        <dd>
          {part.supplier} ({part.region})
        </dd>
        <dt>Unit price</dt>
        <dd>
          {part.unitPrice.toFixed(2)} {part.currency}
        </dd>
        <dt>Quantity</dt>
        <dd>{part.quantity}</dd>
        <dt>Shipping</dt>
        <dd>
          {part.shippingCarrier}, {part.shippingCost.toFixed(2)} {part.currency}
        </dd>
        <dt>Lead time</dt>
        <dd>{part.leadTimeDays} days</dd>
        <dt>Connected to</dt>
        <dd>
          {part.connectedTo.length === 0
            ? "None"
            : part.connectedTo.map((id) => (
                <button key={id} className="link-btn" onClick={() => onSelect(id)}>
                  {nameOf(id)}
                </button>
              ))}
        </dd>
        <dt>Tickets</dt>
        <dd>{part.tickets.length === 0 ? "None" : part.tickets.join(", ")}</dd>
      </dl>
    </div>
  );
}
