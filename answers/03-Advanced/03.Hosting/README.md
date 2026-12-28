# Sample answer: 03. Hosting

Lesson: [03.Hosting](../../../src/03-Advanced/03.Hosting/README.md)

## Exercise

Add a second agent with other instructions, and give it its own endpoint. Add its name to the session key with `WithPartition`, so that the two agents never share a conversation.

## Hint

Register a second agent with another name. The code of the endpoint is almost the same for both agents, so move it to a method. `AgentSessionStoreKey.AgentIdPartitionName` is a ready-made name for the partition.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

- `AddChatClientAgent` registers the second agent under the name `travel`.
- Both endpoints call `AnswerAsync`, so the checks are the same for both.
- `WithPartition` adds the name of the agent to the key. The ID of a chat with the assistant finds nothing at `/travel`, and the server answers 404.

[chat.http](chat.http) has three requests that show this.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/03.Hosting
```

</details>
