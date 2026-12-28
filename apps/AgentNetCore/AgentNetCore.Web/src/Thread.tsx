import { AuiIf, ComposerPrimitive, MessagePrimitive, ThreadPrimitive, type ToolCallMessagePartProps } from "@assistant-ui/react";
import { MarkdownTextPrimitive } from "@assistant-ui/react-markdown";
import remarkGfm from "remark-gfm";

const suggestions = [
  "Which camping products are sold out?",
  "Please refund order 1001.",
  "Why did revenue fall in autumn 2026?",
  "Write a report about sales in our stores and online.",
];

/** The conversation. assistant-ui gives us the behaviour, and styles.css gives it the look. */
export function Thread({ notice }: { notice: string }) {
  return (
    <ThreadPrimitive.Root className="thread">
      <ThreadPrimitive.Viewport className="viewport">
        <AuiIf condition={(state) => state.thread.isEmpty}>
          <section className="welcome">
            <h2>What do you need to find out?</h2>
            <p>Ask about products, orders, the rules of the shop, or two years of sales.</p>
            {suggestions.map((prompt) => (
              <ThreadPrimitive.Suggestion key={prompt} prompt={prompt} send>{prompt}</ThreadPrimitive.Suggestion>
            ))}
          </section>
        </AuiIf>
        <ThreadPrimitive.Messages>
          {({ message }) => (message.role === "user" ? <UserMessage /> : <AssistantMessage />)}
        </ThreadPrimitive.Messages>
      </ThreadPrimitive.Viewport>
      {notice && <p className="notice" role="alert">{notice}</p>}
      <ComposerPrimitive.Root className="composer">
        <ComposerPrimitive.Input placeholder="Write a message" aria-label="Message" maxLength={4000} submitMode="enter" autoFocus />
        <AuiIf condition={(state) => !state.thread.isRunning}>
          <ComposerPrimitive.Send>Send</ComposerPrimitive.Send>
        </AuiIf>
        <AuiIf condition={(state) => state.thread.isRunning}>
          <ComposerPrimitive.Cancel>Stop</ComposerPrimitive.Cancel>
        </AuiIf>
      </ComposerPrimitive.Root>
    </ThreadPrimitive.Root>
  );
}

function UserMessage() {
  return (
    <MessagePrimitive.Root className="message user">
      <MessagePrimitive.Parts />
    </MessagePrimitive.Root>
  );
}

function AssistantMessage() {
  return (
    <MessagePrimitive.Root className="message assistant">
      <MessagePrimitive.Parts components={{ Text: Markdown, tools: { Fallback: ToolStep } }} />
      <AuiIf condition={(state) => state.thread.isRunning && state.message.isLast}>
        <p className="working">Working on it</p>
      </AuiIf>
    </MessagePrimitive.Root>
  );
}

const Markdown = () => <MarkdownTextPrimitive className="markdown" remarkPlugins={[remarkGfm]} />;

const toolNames: Record<string, string> = {
  FindProducts: "Look up products",
  FindOrders: "Look up orders",
  AskAnalyst: "Ask the data analyst",
  WriteReport: "Let the team write a report",
  RefundOrder: "Refund an order",
  Remember: "Remember a fact about you",
  Forget: "Forget a fact about you",
  load_skill: "Read working instructions",
};

/** One tool, as a mark on the trail of the answer. If it needs a yes, it has two buttons. */
function ToolStep({ toolName, args, artifact, result, approval, respondToApproval }: ToolCallMessagePartProps) {
  const isWaiting = approval !== undefined && approval.approved === undefined;
  const state = isWaiting ? "waiting" : approval?.approved === false ? "denied" : result === undefined ? "running" : "done";
  const values = Object.entries(args).filter(([, value]) => value);

  if (isWaiting) {
    return (
      <div className="step" data-state={state}>
        <strong>Refund order {String(args.orderNumber)}?</strong>
        <p>{String(artifact ?? "")}</p>
        <p>The customer gets the money back. You cannot undo this.</p>
        <button className="allow" onClick={() => respondToApproval({ approved: true })}>Refund</button>
        <button onClick={() => respondToApproval({ approved: false })}>Do not refund</button>
      </div>
    );
  }

  return (
    <details className="step" data-state={state}>
      <summary>
        {toolNames[toolName] ?? toolName}
        <span>{{ waiting: "", running: "working", denied: "you said no", done: "done" }[state]}</span>
      </summary>
      {values.map(([name, value]) => (
        <p key={name}><b>{name}</b> {String(value)}</p>
      ))}
      {result !== undefined && <pre>{String(result)}</pre>}
    </details>
  );
}
