import type { Department, Message, Proposal } from "./api";

const coordinator = "Coordinator";

/** The desks of the office. A line shows that two of them have talked, and it moves while somebody waits for an answer. */
export function FloorPlan({ departments, messages, isRunning }: { departments: Department[]; messages: Message[]; isRunning: boolean }) {
  const place = (name: string) => {
    if (name === coordinator) return { x: 300, y: 165 };
    const angle = (departments.findIndex((item) => item.name === name) / departments.length) * 2 * Math.PI - Math.PI / 2;
    return { x: 300 + 215 * Math.cos(angle), y: 165 + 125 * Math.sin(angle) };
  };

  // Both directions share one line, so sort the two names.
  const lines = new Map<string, { from: string; to: string; count: number; isOpen: boolean }>();
  for (const message of messages) {
    const [from, to] = [message.sender, message.receiver].sort();
    const line = lines.get(from + to) ?? { from, to, count: 0, isOpen: false };
    line.count++;
    line.isOpen ||= isRunning && message.answer === null;
    lines.set(from + to, line);
  }

  return (
    <svg className="floor" viewBox="0 0 600 330" role="img" aria-label={`${messages.length} messages between the departments`}>
      {[...lines.values()].map((line) => {
        const [a, b] = [place(line.from), place(line.to)];
        return (
          <g key={line.from + line.to} className={line.isOpen ? "line open" : "line"}>
            <line x1={a.x} y1={a.y} x2={b.x} y2={b.y} strokeWidth={1.5 + Math.min(line.count, 6)} />
          </g>
        );
      })}
      {[coordinator, ...departments.map((item) => item.name)].map((name) => {
        const { x, y } = place(name);
        const isBusy = isRunning && (name === coordinator || messages.some((message) => message.receiver === name && message.answer === null));
        return (
          <g key={name} className={isBusy ? "desk busy" : "desk"} data-name={name} transform={`translate(${x} ${y})`}>
            <rect x="-68" y="-19" width="136" height="38" rx="19" />
            <text textAnchor="middle" dy="5">{name}</text>
          </g>
        );
      })}
    </svg>
  );
}

const states = { done: "Done", rejected: "You said no", replaced: "Replaced by a new one" };

/** What the departments want to do. Only the owner can say yes. */
export function Decisions({ proposals, onDecide }: { proposals: Proposal[]; onDecide: (id: number, approved: boolean) => void }) {
  if (proposals.length === 0) return null;
  return (
    <section className="decisions">
      <h2>Your decisions</h2>
      {proposals.map((item) => (
        <div key={item.id} className="decision" data-name={item.department} data-status={item.status}>
          <p>
            <b>{item.department}</b> {item.description}
            {item.result && <strong role="alert">{item.result}</strong>}
          </p>
          {item.status === "waiting" ? (
            <>
              <button className="yes" onClick={() => onDecide(item.id, true)} aria-label={`Approve: ${item.description}`}>Approve</button>
              <button onClick={() => onDecide(item.id, false)} aria-label={`Reject: ${item.description}`}>Reject</button>
            </>
          ) : (
            <span>{states[item.status]}</span>
          )}
        </div>
      ))}
    </section>
  );
}

/** Who asked whom. A question that led to another question stands above it. */
export function Log({ messages }: { messages: Message[] }) {
  if (messages.length === 0) return <p className="empty">The messages between the departments appear here.</p>;
  const children = (parent: number | null) => messages.filter((message) => message.parent === parent);
  const show = (message: Message) => (
    <li key={message.id}>
      <details data-name={message.receiver}>
        <summary>
          <b>{message.sender}</b> asks <b data-name={message.receiver}>{message.receiver}</b>
          <span>{message.question}</span>
        </summary>
        <p>{message.question}</p>
        <p className="answer">{message.answer ?? "Waiting for the answer"}</p>
        {message.tools && <p className="tools">Looked up with {message.tools}</p>}
      </details>
      {children(message.id).length > 0 && <ul>{children(message.id).map(show)}</ul>}
    </li>
  );
  return (
    <section className="log">
      <h2>Who asked whom</h2>
      <ul>{children(null).map(show)}</ul>
    </section>
  );
}
