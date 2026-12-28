import { useEffect, useState } from "react";
import * as api from "./api";
import { Workspace } from "./Workspace";

export function App() {
  // undefined: we do not know yet. null: nobody is signed in.
  const [user, setUser] = useState<api.User | null>();

  useEffect(() => {
    api.getMe().then(setUser, () => setUser(null));
  }, []);

  if (user === undefined) return null;
  if (user === null) return <SignIn onSignIn={setUser} />;
  return <Workspace key={user.name} user={user} onSignOut={() => api.signOut().finally(() => setUser(null))} />;
}

function SignIn({ onSignIn }: { onSignIn: (user: api.User) => void }) {
  const [users, setUsers] = useState<api.User[]>([]);
  const [problem, setProblem] = useState("");

  useEffect(() => {
    api.getDemoUsers().then(setUsers, () => setProblem("The list of people did not load. Check that the C# server is running, then reload this page."));
  }, []);

  return (
    <main className="sign-in">
      <h1>AgentNetCore</h1>
      <p>An assistant for the people who work at Heron Garments, a clothing factory. Who are you today?</p>
      {users.map((user) => (
        <button key={user.name} className="person" onClick={() => api.signIn(user.name).then(onSignIn, (error: Error) => setProblem(error.message))}>
          <strong>{user.name}</strong>
          <span>{user.isManager ? "Manager, may issue more material than an order needs" : "Staff, may issue what an order needs"}</span>
        </button>
      ))}
      {problem && <p className="notice" role="alert">{problem}</p>}
      <p className="hint">This is a demo with made-up people, so there is no password.</p>
    </main>
  );
}
