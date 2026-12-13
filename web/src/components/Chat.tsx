import { useEffect, useRef, useState } from "react";
import { sendChat } from "../api";
import type { ChatMessage, Part } from "../types";

const SUGGESTIONS = [
  "What assemblies do we have?",
  "What is the price for this part?",
  "Which parts are connected to this part?",
];

export default function Chat({ selectedPart }: { selectedPart: Part | null }) {
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [input, setInput] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const bottomRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages, loading]);

  async function send(text: string) {
    const trimmed = text.trim();
    if (!trimmed || loading) return;

    const next: ChatMessage[] = [...messages, { role: "user", content: trimmed }];
    setMessages(next);
    setInput("");
    setError(null);
    setLoading(true);

    try {
      const res = await sendChat(next, selectedPart?.id ?? null);
      setMessages([...next, { role: "assistant", content: res.reply, toolsUsed: res.toolsUsed }]);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="chat">
      <div className="messages">
        {messages.length === 0 && (
          <div className="suggestions">
            <p className="muted">Try:</p>
            {SUGGESTIONS.map((s) => (
              <button key={s} className="chip" onClick={() => send(s)}>
                {s}
              </button>
            ))}
          </div>
        )}

        {messages.map((m, i) => (
          <div key={i} className={`bubble ${m.role}`}>
            <div className="bubble-text">{m.content}</div>
            {m.toolsUsed && m.toolsUsed.length > 0 && (
              <div className="tools-used">Tools used: {m.toolsUsed.join(", ")}</div>
            )}
          </div>
        ))}

        {loading && <div className="bubble assistant muted">Thinking…</div>}
        {error && <div className="error">{error}</div>}
        <div ref={bottomRef} />
      </div>

      {selectedPart && <div className="context-note">Context: {selectedPart.name}</div>}

      <form
        className="composer"
        onSubmit={(e) => {
          e.preventDefault();
          void send(input);
        }}
      >
        <input
          value={input}
          onChange={(e) => setInput(e.target.value)}
          placeholder="Ask about a part…"
          disabled={loading}
          maxLength={500}
        />
        <button type="submit" disabled={loading || !input.trim()}>
          Send
        </button>
      </form>
    </div>
  );
}
