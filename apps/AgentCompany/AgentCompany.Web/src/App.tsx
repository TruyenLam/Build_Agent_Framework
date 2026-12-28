import { AssistantRuntimeProvider, useExternalStoreRuntime, type ThreadMessageLike } from "@assistant-ui/react";
import { useEffect, useRef, useState } from "react";
import * as api from "./api";
import { Chat } from "./Chat";
import { Decisions, FloorPlan, Log } from "./Office";

/** Holds the state of the office. The chat is on the left, and the work of the agents is on the right. */
export function App() {
  const [office, setOffice] = useState<api.Office>();
  const [selected, setSelected] = useState<number>();
  const [isRunning, setIsRunning] = useState(false);
  const [notice, setNotice] = useState("");
  const running = useRef<AbortController>(null);

  const load = () => api.getOffice().then(setOffice, () => setNotice("The office did not load. Check that the C# server is running, then reload this page."));
  useEffect(() => {
    load();
    return () => running.current?.abort();
  }, []);

  async function ask(question: string) {
    const abort = new AbortController();
    running.current = abort;
    setNotice("");
    setIsRunning(true);
    try {
      for await (const event of api.ask(question, abort.signal)) {
        if (event.type === "task") setSelected(event.task.id);
        setOffice((old) => old && apply(old, event));
      }
    } catch (error) {
      if (!abort.signal.aborted) setNotice((error as Error).message);
    } finally {
      setIsRunning(false);
      if (abort.signal.aborted) {
        // The server needs a moment to stop the agents and to write down how far they came.
        await new Promise((resolve) => setTimeout(resolve, 500));
        await load();
      }
    }
  }

  const tasks = office?.tasks ?? [];
  const runtime = useExternalStoreRuntime({
    messages: tasks.flatMap((task): ThreadMessageLike[] => [
      { id: `q${task.id}`, role: "user", content: task.question },
      { id: `a${task.id}`, role: "assistant", content: task.answer ? [{ type: "text", text: task.answer }] : [] },
    ]),
    isRunning,
    convertMessage: (message: ThreadMessageLike) => message,
    onNew: (message) => ask(message.content.map((part) => (part.type === "text" ? part.text : "")).join("")),
    onCancel: async () => running.current?.abort(),
  });

  async function decide(id: number, approved: boolean) {
    try {
      await api.decide(id, approved);
      setNotice("");
    } catch (error) {
      setNotice((error as Error).message);
    }
    await load();
  }

  async function startAgain() {
    if (!confirm("Delete all questions and decisions, and start again with the first data?")) return;
    try {
      await api.startAgain();
      setSelected(undefined);
      await load();
    } catch (error) {
      setNotice((error as Error).message);
    }
  }

  if (!office) return notice ? <p className="notice" role="alert">{notice}</p> : null;

  const current = selected ?? tasks.at(-1)?.id;
  const messages = office.messages.filter((message) => message.task === current);
  return (
    <AssistantRuntimeProvider runtime={runtime}>
      <div className="app">
        <header>
          <h1>AgentCompany</h1>
          <p>Heron Garments, Monday 4 January 2027</p>
          <p className="money">{Math.round(office.money).toLocaleString("en")} dollars in the bank</p>
          <button onClick={startAgain} disabled={isRunning}>Start again</button>
        </header>
        <Chat notice={notice} />
        <section className="office" aria-label="Office">
          <FloorPlan departments={office.departments} messages={messages} isRunning={isRunning} />
          <Decisions proposals={office.proposals} onDecide={decide} />
          {tasks.length > 1 && (
            <label className="choose">
              Show the messages for{" "}
              <select value={current} onChange={(event) => setSelected(Number(event.target.value))} disabled={isRunning}>
                {tasks.map((task) => <option key={task.id} value={task.id}>{task.question.slice(0, 70)}</option>)}
              </select>
            </label>
          )}
          <Log messages={messages} />
        </section>
      </div>
    </AssistantRuntimeProvider>
  );
}

/** Adds one event to the state of the office. */
function apply(office: api.Office, event: api.OfficeEvent): api.Office {
  const changeLast = (change: (task: api.Task) => api.Task) => ({ ...office, tasks: office.tasks.map((task, index) => (index === office.tasks.length - 1 ? change(task) : task)) });
  switch (event.type) {
    case "task":
      return { ...office, tasks: [...office.tasks, event.task] };
    case "text":
      return changeLast((task) => ({ ...task, answer: task.answer + event.text }));
    case "clear":
      return changeLast((task) => ({ ...task, answer: "" }));
    case "done":
      return changeLast(() => event.task);
    case "message":
      return { ...office, messages: put(office.messages, event.message) };
    case "proposal":
      return { ...office, proposals: put(office.proposals, event.proposal) };
  }
}

function put<T extends { id: number }>(list: T[], item: T): T[] {
  return list.some((old) => old.id === item.id) ? list.map((old) => (old.id === item.id ? item : old)) : [...list, item];
}
