# Codegraph

This page shows how the parts of the repository fit together. GitHub draws the diagrams for you.

## Projects

An arrow means "uses".

```mermaid
flowchart LR
    subgraph L0["00-Start-Here"]
        S1["01.TalkToAModel"]
    end
    subgraph L1["01-Basics"]
        B1["01.FirstAgent"]
        B2["02.Tools"]
        B3["03.Conversations"]
    end
    subgraph L2["02-Intermediate"]
        I1["01.StructuredOutput"]
        I2["02.Memory"]
        I3["03.AgentHarness"]
        I4["04.Rag"]
        I5["05.Middleware"]
        I6["06.AgentSkills"]
        I7["07.ToolApproval"]
        I8["08.BackgroundAgents"]
    end
    subgraph L3["03-Advanced"]
        A1["01.FirstWorkflow"]
        A2["02.SequentialAgents"]
        A3["03.Hosting"]
        A4["04.ConcurrentAgents"]
        A5["05.Handoff"]
        A6["06.GroupChat"]
        A7["07.HumanApproval"]
        A8["08.Checkpoints"]
    end
    subgraph L4["04-Capstone"]
        C1["01.SupportAssistant"]
    end
    subgraph L5["05-Real-Systems"]
        R1["01.Database"]
        R2["02.DataAnalysis"]
        R3["03.McpServer"]
        R4["04.BackendApi"]
        R5["05.ModelProxy"]
    end
    Shared["Shared: ModelClient"]
    Packages["NuGet packages:<br/>Microsoft.Agents.AI<br/>Microsoft.Agents.AI.Workflows<br/>Microsoft.Extensions.AI.OpenAI"]
    Tests["Lessons.Tests"]

    L0 --> Shared
    L1 --> Shared
    L2 --> Shared
    L3 --> Shared
    L4 --> Shared
    L5 --> Shared
    Shared --> Packages
    Tests -. "runs each lesson" .-> L0
    Tests -.-> L1
    Tests -.-> L2
    Tests -.-> L3
    Tests -.-> L4
    Tests -.-> L5
```

No lesson uses another lesson. In `05-Real-Systems`, each lesson except the last adds a package for its own subject, and `05.ModelProxy` calls the model service directly, without `Shared`. `03.AgentHarness` and `03.Hosting` each add one package of their own: `Microsoft.Agents.AI.Harness` and `Microsoft.Agents.AI.Hosting`. `01.FirstWorkflow` and `08.Checkpoints` get their packages through `Shared` but never call a model.

## What happens when you run a lesson

```mermaid
sequenceDiagram
    participant P as Program.cs
    participant C as ModelClient
    participant A as Agent
    participant M as Model service
    P->>C: Create()
    C->>C: Read AI_ENDPOINT, AI_MODEL, AI_API_KEY
    C-->>P: IChatClient
    P->>A: AsAIAgent(instructions, tools)
    P->>A: RunAsync(question)
    A->>M: Instructions, question, tools
    opt The model wants a tool
        M-->>A: Call this tool
        A->>A: Run your method
        A->>M: Tool result
    end
    M-->>A: Answer
    A-->>P: Response
```

## Where to find each idea

| Lesson | Main types and methods |
|---|---|
| [01.TalkToAModel](../src/00-Start-Here/01.TalkToAModel/Program.cs) | `IChatClient`, `GetResponseAsync` |
| [01.FirstAgent](../src/01-Basics/01.FirstAgent/Program.cs) | `AIAgent`, `AsAIAgent`, `RunAsync`, `RunStreamingAsync` |
| [02.Tools](../src/01-Basics/02.Tools/Program.cs) | `AIFunctionFactory`, `[Description]` |
| [03.Conversations](../src/01-Basics/03.Conversations/Program.cs) | `AgentSession`, `SerializeSessionAsync`, `DeserializeSessionAsync` |
| [01.StructuredOutput](../src/02-Intermediate/01.StructuredOutput/Program.cs) | `RunAsync<T>`, `AgentResponse<T>` |
| [02.Memory](../src/02-Intermediate/02.Memory/Program.cs) | `AIContextProvider`, `AIContext`, `ChatClientAgentOptions` |
| [03.AgentHarness](../src/02-Intermediate/03.AgentHarness/Program.cs) | `AsHarnessAgent`, `TodoProvider`, `AgentModeProvider` |
| [04.Rag](../src/02-Intermediate/04.Rag/Program.cs) | `TextSearchProvider`, `TextSearchProviderOptions` |
| [05.Middleware](../src/02-Intermediate/05.Middleware/Program.cs) | `AsBuilder`, `Use`, `FunctionInvocationContext` |
| [06.AgentSkills](../src/02-Intermediate/06.AgentSkills/Program.cs) | `AgentSkillsProvider`, `SKILL.md` |
| [07.ToolApproval](../src/02-Intermediate/07.ToolApproval/Program.cs) | `ApprovalRequiredAIFunction`, `ToolApprovalRequestContent` |
| [08.BackgroundAgents](../src/02-Intermediate/08.BackgroundAgents/Program.cs) | `BackgroundAgentsProvider` |
| [01.FirstWorkflow](../src/03-Advanced/01.FirstWorkflow/Program.cs) | `WorkflowBuilder`, `Executor<TInput, TOutput>`, `WorkflowEvent` |
| [02.SequentialAgents](../src/03-Advanced/02.SequentialAgents/Program.cs) | `AgentWorkflowBuilder`, `TurnToken`, `AgentResponseUpdateEvent` |
| [03.Hosting](../src/03-Advanced/03.Hosting/Program.cs) | `AddChatClientAgent`, `AgentSessionStore`, `AgentSessionStoreKey` |
| [04.ConcurrentAgents](../src/03-Advanced/04.ConcurrentAgents/Program.cs) | `BuildConcurrent`, `WorkflowOutputEvent` |
| [05.Handoff](../src/03-Advanced/05.Handoff/Program.cs) | `CreateHandoffBuilderWith`, `WithHandoffs` |
| [06.GroupChat](../src/03-Advanced/06.GroupChat/Program.cs) | `CreateGroupChatBuilderWith`, `RoundRobinGroupChatManager` |
| [07.HumanApproval](../src/03-Advanced/07.HumanApproval/Program.cs) | `RequestPort`, `RequestInfoEvent`, `SendResponseAsync` |
| [08.Checkpoints](../src/03-Advanced/08.Checkpoints/Program.cs) | `CheckpointManager`, `FileSystemJsonCheckpointStore`, `ResumeStreamingAsync` |
| [01.SupportAssistant](../src/04-Capstone/01.SupportAssistant/Program.cs) | Tools, approval, documents, memory, a saved session and structured output together |
| [01.Database](../src/05-Real-Systems/01.Database/Program.cs) | `SqliteConnection`, `sqlite3_set_authorizer` |
| [02.DataAnalysis](../src/05-Real-Systems/02.DataAnalysis/Program.cs) | `DuckDBConnection`, `read_csv`, `SUMMARIZE` |
| [03.McpServer](../src/05-Real-Systems/03.McpServer/Program.cs) | `AddMcpServer`, `MapMcp`, `McpClient` |
| [04.BackendApi](../src/05-Real-Systems/04.BackendApi/Program.cs) | `AuthenticationHandler`, `AddRateLimiter`, `ServerSentEvents`, `AddOpenApi` |
| [05.ModelProxy](../src/05-Real-Systems/05.ModelProxy/Program.cs) | `HttpClient`, `ResponseHeadersRead` |

## Other files

| File | What it does |
|---|---|
| [ModelClient.cs](../src/Shared/ModelClient.cs) | Connects to the model |
| [LessonTests.cs](../tests/Lessons.Tests/LessonTests.cs) | Runs each lesson and checks its result |
| [FakeModelServer.cs](../tests/Lessons.Tests/FakeModelServer.cs) | Pretends to be a model service |
| [LessonRunner.cs](../tests/Lessons.Tests/LessonRunner.cs) | Starts a copy of a lesson or of a sample answer |
| [AgentNetCore](../apps/AgentNetCore/README.md) | A complete application. Its page shows which part comes from which lesson |
| [AgentNetCoreTests.cs](../apps/Apps.Tests/AgentNetCoreTests.cs) | Runs the server of the application with the fake model |
| [AgentCompany](../apps/AgentCompany/README.md) | A simulated company with one agent for each department |
| [AgentCompanyTests.cs](../apps/Apps.Tests/AgentCompanyTests.cs) | Runs the server of the company with the fake model |
| [answers/](../answers/README.md) | Sample answers, with their own solution file and tests |
| [Directory.Packages.props](../Directory.Packages.props) | Holds all package versions |
| [Directory.Build.props](../Directory.Build.props) | Holds the settings that all projects share |
