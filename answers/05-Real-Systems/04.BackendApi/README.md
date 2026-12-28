# Sample answer: 04. Backend API

Lesson: [04.BackendApi](../../../src/05-Real-Systems/04.BackendApi/README.md)

## Exercise

Add an endpoint that deletes a conversation. An app must not be able to delete the conversation of another app.

## Hint

`AgentSessionStore` has the method `DeleteSessionAsync`. It does nothing if there is no such conversation. How do you find out whether the app has a conversation with that ID?

## Answer

<details>
<summary>Show the answer</summary>

The changes are in [Program.cs](Program.cs) and [Conversations.cs](Conversations.cs). The rest is the same as in the lesson.

- `DeleteAsync` in [Conversations.cs](Conversations.cs) first opens the conversation. That uses the name of the app, so the conversation of another app is not found.
- The server answers 204 after deleting, and 404 if there is nothing to delete.
- It also answers 404 for a conversation of another app. An answer such as "this is not yours" would tell the caller that the ID exists.

[chat.http](chat.http) has a request for it.

Run it from the root of the repository:

```
dotnet run --project answers/05-Real-Systems/04.BackendApi
```

</details>
