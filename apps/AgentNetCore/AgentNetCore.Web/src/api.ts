// The calls to the C# server. The types are the same as in Chat/Messages.cs.

export type User = { name: string; isManager: boolean };
export type Conversation = { id: string; title: string; updatedAt: string };

export type Part = {
  text?: string | null;
  toolCallId?: string | null;
  toolName?: string | null;
  arguments?: Record<string, string | null> | null;
  result?: string | null;
  approval?: "waiting" | "allowed" | "denied" | null;
  details?: string | null;
};

export type Message = { role: "user" | "assistant"; parts: Part[] };

export type ChatRequest = { conversationId?: string; message?: string; allowed?: boolean };

export type ChatEvent =
  | { type: "text"; text: string }
  | { type: "tool"; tool: Part }
  | { type: "done"; conversation: Conversation }
  | { type: "error"; text: string };

async function send(method: string, path: string, body?: unknown, signal?: AbortSignal): Promise<Response> {
  const response = await fetch(`/api${path}`, {
    method,
    headers: body === undefined ? {} : { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  });
  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    const wait = response.status === 429 ? "You sent many messages. Wait a minute and try again." : null;
    throw new Error(wait ?? problem?.detail ?? `The server answered ${response.status}.`);
  }
  return response;
}

export const getMe = async (): Promise<User | null> => {
  const response = await fetch("/api/me");
  return response.ok ? response.json() : null;
};
export const getDemoUsers = async (): Promise<User[]> => (await send("GET", "/demo-users")).json();
export const signIn = async (name: string): Promise<User> => (await send("POST", "/sign-in", { name })).json();
export const signOut = () => send("POST", "/sign-out");
export const getConversations = async (): Promise<Conversation[]> => (await send("GET", "/conversations")).json();
export const getMessages = async (id: string): Promise<Message[]> => (await send("GET", `/conversations/${id}`)).json();
export const deleteConversation = (id: string) => send("DELETE", `/conversations/${id}`);

/** Sends a message or a decision, and gives back the steps of the answer while the agent works. */
export async function* chat(request: ChatRequest, signal: AbortSignal): AsyncGenerator<ChatEvent> {
  const response = await send("POST", "/chat", request, signal);
  const reader = response.body!.pipeThrough(new TextDecoderStream()).getReader();
  let buffer = "";
  while (true) {
    const { done, value } = await reader.read();
    if (done) return;
    buffer += value;

    // An empty line ends each event. The last piece can be incomplete, so it stays in the buffer.
    const events = buffer.split("\n\n");
    buffer = events.pop()!;
    for (const event of events) {
      const data = event.split("\n").find((line) => line.startsWith("data: "));
      if (data) yield JSON.parse(data.slice(6));
    }
  }
}
