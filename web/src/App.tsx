import { useEffect, useState } from "react";
import { getParts } from "./api";
import Chat from "./components/Chat";
import PartPanel from "./components/PartPanel";
import PartsTable from "./components/PartsTable";
import type { Part } from "./types";

export default function App() {
  const [parts, setParts] = useState<Part[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getParts()
      .then(setParts)
      .catch((e: Error) => setError(e.message));
  }, []);

  const selected = parts.find((p) => p.id === selectedId) ?? null;

  return (
    <div className="layout">
      <aside className="column chat-column">
        <h1>Parts Assistant (v1.0)</h1>
        <Chat selectedPart={selected} />
      </aside>

      <main className="column">
        <h2>Bill of materials</h2>
        {error && <p className="error">Could not load parts: {error}</p>}
        <PartsTable parts={parts} selectedId={selectedId} onSelect={setSelectedId} />
      </main>

      <aside className="column">
        <PartPanel part={selected} allParts={parts} onClose={() => setSelectedId(null)} onSelect={setSelectedId} />
      </aside>
    </div>
  );
}
