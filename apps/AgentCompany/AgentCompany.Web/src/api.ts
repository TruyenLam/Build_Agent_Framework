// The calls to the C# server.

export type Department = { name: string; description: string };
export type Task = { id: number; question: string; answer: string };
export type Message = {
  id: number;
  task: number;
  parent: number | null;
  sender: string;
  receiver: string;
  question: string;
  answer: string | null;
  tools: string;
};
export type Proposal = { id: number; task: number; department: string; description: string; status: "waiting" | "done" | "rejected" | "replaced"; result: string | null };
export type Office = { departments: Department[]; tasks: Task[]; messages: Message[]; proposals: Proposal[]; money: number };

export type OfficeEvent =
  | { type: "task" | "done"; task: Task }
  | { type: "message"; message: Message }
  | { type: "proposal"; proposal: Proposal }
  | { type: "text"; text: string }
  | { type: "clear" };

async function send(method: string, path: string, body?: unknown, signal?: AbortSignal): Promise<Response> {
  const response = await fetch(`/api${path}`, {
    method,
    headers: body === undefined ? {} : { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  });
  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    throw new Error(problem?.detail ?? `The server answered ${response.status}.`);
  }
  return response;
}

export const getOffice = async (): Promise<Office> => (await send("GET", "/office")).json();
export const startAgain = () => send("DELETE", "/office");
export const decide = async (id: number, approved: boolean): Promise<Proposal> => (await send("POST", `/proposals/${id}`, { approved })).json();

/** Sends a question, and gives back everything that happens in the office until the answer is ready. */
export async function* ask(question: string, signal: AbortSignal): AsyncGenerator<OfficeEvent> {
  const response = await send("POST", "/tasks", { question }, signal);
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
