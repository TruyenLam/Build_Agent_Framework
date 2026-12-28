import { AuiIf, ComposerPrimitive, MessagePrimitive, ThreadPrimitive } from "@assistant-ui/react";
import { MarkdownTextPrimitive } from "@assistant-ui/react-markdown";
import remarkGfm from "remark-gfm";

const suggestions = [
  "Nordhaven Fashion wants 1200 navy polo shirts by 12 February 2027 with 5% discount: 200 S, 400 M, 400 L, 200 XL. Can we do it, and is it worth it?",
  "Prepare everything that is needed for this order, so that I can decide.",
  "How many grey hoodies can we have ready by the end of February?",
];

/** The conversation of the owner with the coordinator. */
export function Chat({ notice }: { notice: string }) {
  return (
    <ThreadPrimitive.Root className="chat">
      <ThreadPrimitive.Viewport className="viewport">
        <AuiIf condition={(state) => state.thread.isEmpty}>
          <section className="welcome">
            <h2>You own the factory</h2>
            <p>Ask the coordinator a question. It asks the departments, and they ask each other.</p>
            {suggestions.map((prompt) => (
              <ThreadPrimitive.Suggestion key={prompt} prompt={prompt} send>{prompt}</ThreadPrimitive.Suggestion>
            ))}
          </section>
        </AuiIf>
        <ThreadPrimitive.Messages>
          {({ message }) => (message.role === "user" ? <UserMessage /> : <CoordinatorMessage />)}
        </ThreadPrimitive.Messages>
      </ThreadPrimitive.Viewport>
      {notice && <p className="notice" role="alert">{notice}</p>}
      <ComposerPrimitive.Root className="composer">
        <ComposerPrimitive.Input placeholder="Ask the coordinator" aria-label="Question" maxLength={4000} submitMode="enter" autoFocus />
        <AuiIf condition={(state) => !state.thread.isRunning}>
          <ComposerPrimitive.Send>Ask</ComposerPrimitive.Send>
        </AuiIf>
        <AuiIf condition={(state) => state.thread.isRunning}>
          <ComposerPrimitive.Cancel>Stop</ComposerPrimitive.Cancel>
        </AuiIf>
      </ComposerPrimitive.Root>
    </ThreadPrimitive.Root>
  );
}

const UserMessage = () => (
  <MessagePrimitive.Root className="message user">
    <MessagePrimitive.Parts />
  </MessagePrimitive.Root>
);

const CoordinatorMessage = () => (
  <MessagePrimitive.Root className="message">
    <MessagePrimitive.Parts components={{ Text: Markdown }} />
    <AuiIf condition={(state) => state.thread.isRunning && state.message.isLast}>
      <p className="working">The office is working on it. This can take a minute.</p>
    </AuiIf>
  </MessagePrimitive.Root>
);

const Markdown = () => <MarkdownTextPrimitive className="markdown" remarkPlugins={[remarkGfm]} />;
