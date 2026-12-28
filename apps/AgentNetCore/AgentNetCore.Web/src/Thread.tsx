import { AuiIf, ComposerPrimitive, MessagePrimitive, ThreadPrimitive, type ToolCallMessagePartProps } from "@assistant-ui/react";
import { MarkdownTextPrimitive } from "@assistant-ui/react-markdown";
import remarkGfm from "remark-gfm";

const suggestions = [
  "Which materials are too low?",
  "Please issue the fabric for order 1001.",
  "Which sewing line uses too much fabric, and since when?",
  "Write a report about sales in 2026.",
];

/** The conversation. assistant-ui gives us the behaviour, and styles.css gives it the look. */
export function Thread({ notice }: { notice: string }) {
  return (
    <ThreadPrimitive.Root className="thread">
      <ThreadPrimitive.Viewport className="viewport">
        <AuiIf condition={(state) => state.thread.isEmpty}>
          <section className="welcome">
            <h2>What do you need to find out?</h2>
            <p>Ask about orders, fabric and trims, finished goods, the rules of the factory, or two years of sales and production.</p>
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
  FindProducts: "Look up finished goods",
  FindMaterials: "Look up fabric and trims",
  FindOrders: "Look up orders",
  GetBillOfMaterials: "Read the bill of materials",
  AskAnalyst: "Ask the data analyst",
  WriteReport: "Let the team write a report",
  IssueMaterial: "Issue a material",
  Remember: "Remember a fact about you",
  Forget: "Forget a fact about you",
  load_skill: "Read working instructions",
};

/** One tool, as a mark on the seam of the answer. If it needs a yes, it has two buttons. */
function ToolStep({ toolName, args, artifact, result, approval, respondToApproval }: ToolCallMessagePartProps) {
  const isWaiting = approval !== undefined && approval.approved === undefined;
  const state = isWaiting ? "waiting" : approval?.approved === false ? "denied" : result === undefined ? "running" : "done";
  const values = Object.entries(args).filter(([, value]) => value);

  if (isWaiting) {
    // One decision counts for all materials that wait, so only the last card has the buttons.
    const { details, waiting } = artifact as { details: string; waiting: number };
    return (
      <div className="step" data-state={state}>
        <strong>Issue {String(args.quantity)} of {String(args.material)} for order {String(args.orderNumber)}?</strong>
        <pre>{details}</pre>
        {waiting > 0 && (
          <>
            <p>The material leaves the stock at once.</p>
            <button className="allow" onClick={() => respondToApproval({ approved: true })}>{waiting > 1 ? `Issue all ${waiting}` : "Issue"}</button>
            <button onClick={() => respondToApproval({ approved: false })}>{waiting > 1 ? "Issue nothing" : "Do not issue"}</button>
          </>
        )}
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
