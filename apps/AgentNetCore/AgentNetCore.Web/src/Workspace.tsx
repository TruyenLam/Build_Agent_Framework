import { AssistantRuntimeProvider, useExternalStoreRuntime, type ThreadMessageLike } from "@assistant-ui/react";
import { useEffect, useRef, useState } from "react";
import * as api from "./api";
import { Thread } from "./Thread";

/** Holds the messages, and connects assistant-ui with the C# server. */
export function Workspace({ user, onSignOut }: { user: api.User; onSignOut: () => void }) {
  const [conversations, setConversations] = useState<api.Conversation[]>([]);
  const [conversationId, setConversationId] = useState<string>();
  const [messages, setMessages] = useState<api.Message[]>([]);
  const [isRunning, setIsRunning] = useState(false);
  const [notice, setNotice] = useState("");
  const running = useRef<AbortController>(null);

  useEffect(() => {
    api.getConversations().then(setConversations, (error: Error) => setNotice(error.message));
    return () => running.current?.abort();
  }, []);

  async function run(request: api.ChatRequest, start: api.Message[]) {
    const before = messages;
    const abort = new AbortController();
    running.current = abort;
    setNotice("");
    setIsRunning(true);
    setMessages(start);
    try {
      for await (const event of api.chat({ conversationId, ...request }, abort.signal)) {
        if (event.type === "error") throw new Error(event.text);
        if (event.type === "done") {
          setConversationId(event.conversation.id);
          setConversations((list) => [event.conversation, ...list.filter((item) => item.id !== event.conversation.id)]);
        } else {
          setMessages((list) => [...list.slice(0, -1), addStep(list.at(-1)!, event)]);
        }
      }
    } catch (error) {
      // The server saves an answer only when it is complete. A decision that did not arrive can be made again.
      if (request.allowed !== undefined) setMessages(before);
      setNotice(abort.signal.aborted ? "Stopped. The assistant will not remember this answer." : (error as Error).message);
    } finally {
      setIsRunning(false);
    }
  }

  const runtime = useExternalStoreRuntime({
    messages,
    isRunning,
    convertMessage: toAssistantUi,
    onNew: async (message) => {
      const text = message.content.map((part) => (part.type === "text" ? part.text : "")).join("");
      // A new message instead of a decision means no. The server does the same.
      const decided = messages.map((item) => decide(item, "denied"));
      await run({ message: text }, [...decided, { role: "user", parts: [{ text }] }, { role: "assistant", parts: [] }]);
    },
    onRespondToToolApproval: ({ approved }) =>
      run({ allowed: approved }, messages.map((item) => decide(item, approved ? "allowed" : "denied"))),
    onCancel: async () => running.current?.abort(),
  });

  function open(id: string | undefined) {
    running.current?.abort();
    setNotice("");
    setConversationId(id);
    setMessages([]);
    if (id) api.getMessages(id).then(setMessages, (error: Error) => setNotice(error.message));
  }

  async function remove(conversation: api.Conversation) {
    if (!confirm(`Delete "${conversation.title}"?`)) return;
    try {
      await api.deleteConversation(conversation.id);
      setConversations((list) => list.filter((item) => item.id !== conversation.id));
      if (conversation.id === conversationId) open(undefined);
    } catch (error) {
      setNotice((error as Error).message);
    }
  }

  return (
    <AssistantRuntimeProvider runtime={runtime}>
      <div className="workspace">
        <nav aria-label="Conversations">
          <h1>AgentNetCore</h1>
          <button className="new" onClick={() => open(undefined)} disabled={isRunning}>New conversation</button>
          <ul>
            {conversations.map((item) => (
              <li key={item.id} aria-current={item.id === conversationId || undefined}>
                <button className="title" onClick={() => open(item.id)} disabled={isRunning}>{item.title}</button>
                <button className="delete" onClick={() => remove(item)} disabled={isRunning} aria-label={`Delete ${item.title}`}>×</button>
              </li>
            ))}
          </ul>
          <footer>
            <span>{user.name}, {user.isManager ? "manager" : "staff"}</span>
            <button onClick={onSignOut}>Sign out</button>
          </footer>
        </nav>
        <Thread notice={notice} />
      </div>
    </AssistantRuntimeProvider>
  );
}

/** Adds one event to the answer. New text goes to the last text, and a tool replaces its earlier state. */
function addStep(message: api.Message, event: { type: "text"; text: string } | { type: "tool"; tool: api.Part }): api.Message {
  const parts = [...message.parts];
  if (event.type === "text") {
    const last = parts.at(-1);
    if (last && !last.toolCallId) parts[parts.length - 1] = { text: last.text + event.text };
    else parts.push({ text: event.text });
  } else {
    const index = parts.findIndex((part) => part.toolCallId === event.tool.toolCallId);
    if (index >= 0) parts[index] = event.tool;
    else parts.push(event.tool);
  }
  return { ...message, parts };
}

function decide(message: api.Message, approval: "allowed" | "denied"): api.Message {
  return { ...message, parts: message.parts.map((part) => (part.approval === "waiting" ? { ...part, approval } : part)) };
}

/** Changes a message of our server into the form that assistant-ui expects. */
function toAssistantUi(message: api.Message, index: number): ThreadMessageLike {
  const waiting = message.parts.filter((part) => part.approval === "waiting");
  return {
    id: String(index),
    role: message.role,
    content: message.parts.map((part) =>
      part.toolCallId
        ? {
            type: "tool-call" as const,
            toolCallId: part.toolCallId,
            toolName: part.toolName!,
            args: part.arguments ?? {},
            artifact: { details: part.details, waiting: part === waiting.at(-1) ? waiting.length : 0 },
            result: part.result ?? undefined,
            approval: part.approval
              ? { id: part.toolCallId, approved: part.approval === "waiting" ? undefined : part.approval === "allowed" }
              : undefined,
          }
        : { type: "text" as const, text: part.text ?? "" },
    ),
  };
}
