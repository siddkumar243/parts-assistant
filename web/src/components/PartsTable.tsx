import type { Part } from "../types";

interface Props {
  parts: Part[];
  selectedId: string | null;
  onSelect: (id: string) => void;
}

export default function PartsTable({ parts, selectedId, onSelect }: Props) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>ID</th>
            <th>Name</th>
            <th>Assembly</th>
            <th className="num">Unit price</th>
            <th className="num">Qty</th>
          </tr>
        </thead>
        <tbody>
          {parts.map((p) => (
            <tr key={p.id} className={p.id === selectedId ? "selected" : ""} onClick={() => onSelect(p.id)}>
              <td>{p.id}</td>
              <td>{p.name}</td>
              <td>{p.assembly}</td>
              <td className="num">
                {p.unitPrice.toFixed(2)} {p.currency}
              </td>
              <td className="num">{p.quantity}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
