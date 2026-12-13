import type { ChatApiResponse, ChatMessage, Part } from "./types";

const API_KEY = import.meta.env.VITE_API_KEY ?? "";

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const res = await fetch(url, {
    ...init,
    headers: { "Content-Type": "application/json", "X-Api-Key": API_KEY, ...init?.headers },
  });

  if (!res.ok) {
    // The API returns { title, detail } on errors.
    let message = `Request failed (${res.status})`;
    try {
      const body = await res.json();
      message = body.detail ?? body.title ?? message;
    } catch {
      /* not JSON - keep default message */
    }
    throw new Error(message);
  }
  return (await res.json()) as T;
}

export const getParts = () => request<Part[]>("/api/parts");

export const sendChat = (messages: ChatMessage[], selectedPartId: string | null) =>
  request<ChatApiResponse>("/api/chat", {
    method: "POST",
    body: JSON.stringify({
      // Only role + content go to the server (toolsUsed is UI-only).
      messages: messages.map(({ role, content }) => ({ role, content })),
      selectedPartId,
    }),
  });
