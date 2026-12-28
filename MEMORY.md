# Project memory

**This file is for the people who build the course.** If you are here to learn, you do not need it. Go to the [study plan](docs/study-plan.md).

It records what was decided, what is done and what comes next, so that a person or an AI assistant can continue where the last session stopped. Read it first, and update it at the end of each session.

This repository is public. Never write API keys or personal details here.

To find your way around the code, use the [codegraph](docs/codegraph.md).

## Goal

A free, open-source course that teaches Microsoft Agent Framework with small C# programs, from basic to advanced. The learners can already build C# applications but are new to AI agents.

## Status

Last updated: 2026-12-28

| Level | Lesson | Written | Passes with the fake model | Checked with a real model |
|---|---|---|---|---|
| 00-Start-Here | 01.TalkToAModel | Yes | Yes | Yes, on 2026-12-28 |
| 01-Basics | 01.FirstAgent | Yes | Yes | Yes, on 2026-12-28 |
| 01-Basics | 02.Tools | Yes | Yes | Yes, on 2026-12-28 |
| 01-Basics | 03.Conversations | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 01.StructuredOutput | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 02.Memory | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 03.AgentHarness | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 04.Rag | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 05.Middleware | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 06.AgentSkills | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 07.ToolApproval | Yes | Yes | Yes, on 2026-12-28 |
| 02-Intermediate | 08.BackgroundAgents | Yes | Yes | Yes, on 2026-12-28 |
| 03-Advanced | 01.FirstWorkflow | Yes | Yes | Uses no model |
| 03-Advanced | 02.SequentialAgents | Yes | Yes | Yes, on 2026-12-28 |
| 03-Advanced | 03.Hosting | Yes | Yes | Yes, on 2026-12-28 |
| 03-Advanced | 04.ConcurrentAgents | Yes | Yes | Yes, on 2026-12-28 |
| 03-Advanced | 05.Handoff | Yes | Yes | Yes, on 2026-12-28 |
| 03-Advanced | 06.GroupChat | Yes | Yes | Yes, on 2026-12-28 |
| 03-Advanced | 07.HumanApproval | Yes | Yes | Yes, on 2026-12-28 |
| 03-Advanced | 08.Checkpoints | Yes | Yes | Uses no model |
| 04-Capstone | 01.SupportAssistant | Yes | Yes | Yes, on 2026-12-28 |
| 05-Real-Systems | 01.Database | Yes | Yes | Yes, on 2026-12-28 |
| 05-Real-Systems | 02.DataAnalysis | Yes | Yes | Yes, on 2026-12-28 |
| 05-Real-Systems | 03.McpServer | Yes | Yes | Yes, on 2026-12-28 |
| 05-Real-Systems | 04.BackendApi | Yes | Yes | Yes, on 2026-12-28 |
| 05-Real-Systems | 05.ModelProxy | Yes | Yes | Yes, on 2026-12-28 |

Every lesson also has a sample answer in [answers/](answers/README.md). All of them pass with the fake model. Those that use a model were also run once with the default model on 2026-12-28.

The application [AgentNetCore](apps/AgentNetCore/README.md) is ready. It was tried in the browser with the default model on 2026-12-28, on a wide and a narrow screen.

The application [AgentCompany](apps/AgentCompany/README.md) is ready. It simulates a clothing factory with six departments and a coordinator. It was tried in the browser with the default model on 2026-12-28, on a wide and a narrow screen.

## Next steps

1. Improve the lessons with what learners find difficult.

## Decisions

| Decision | Reason |
|---|---|
| Lessons, README and code are in English | More people can use the course |
| One solution, one console project per lesson | Each lesson runs and can be debugged alone |
| No lesson depends on another, even if a few lines repeat | You can understand a lesson without opening others |
| `src/Shared` only connects to the model | Learners see all agent code in the lesson |
| Lesson numbers start again at 01 in each level | New lessons do not renumber other levels |
| OpenRouter with `deepseek/deepseek-v4.1-flash-1214` is the default, and Ollama is the free alternative | One key gives access to many models |
| The API key comes only from the `AI_API_KEY` environment variable | The repository is public |
| Visual Studio 2026 comes first in the instructions, and the command line second | It is the main editor for this project |
| Each learner keeps their progress in `my-progress.md`, which Git ignores | Progress stays private and never conflicts with updates |
| The license is MIT | Anyone may use, change and share the course if they keep the copyright notice |
| The sample answers are in `answers/`, with their own solution file `answers/Answers.slnx` | Learners do not see an answer by accident, and a lesson that a learner has changed cannot break an answer |
| Applications are in `apps/`: the server is C#, and only the user interface needs Node.js | The user interface uses assistant-ui, which is a React library |
| The built user interface (`wwwroot`) is not in Git | It is made from the source with `npm run build` |
| AgentNetCore has its own small event format instead of AG-UI | Learners can read every step, and the server decides which details the user sees |
| In AgentCompany, agents talk through one tool, `AskColleague`, and not through a group chat | Each department reads only its own questions, and the code can count, limit and log every message |
| Both applications are about Heron Garments, an invented clothing factory with sales, fabric and trims, production and finished goods | It is close to a real ERP system. The lessons keep their own small examples |
| Tests use a fake model | They are free and need no key |
| Run each new or changed lesson once with the default model before it is done | Real answers show problems that the fake model hides |

## Things to know

- Give each tool a name, as in `AIFunctionFactory.Create(GetWeather, name: nameof(GetWeather))`. Without it, a method inside `Program.cs` reaches the model with a generated name such as `_Main_g_GetWeather_0_0`.
- `.editorconfig` hides the CodeRush notice CRR0029, which asks for `ConfigureAwait(false)`. Console programs do not need it.
- All package versions are in `Directory.Packages.props`.
- `Microsoft.Agents.AI.Hosting` exists only as a preview. It asks for `System.Text.Json` 11.0.0, which has a known security problem, so `03.Hosting` uses 11.0.1.
- Some types are experimental and give the error `MAAI001`. Avoid them if you can. If a lesson needs one, turn the error off in the project file of that lesson only, and say so on its page. `03.Hosting` does this for the session store and `08.BackgroundAgents` for the background agents.
- In the harness, the default plan mode asks the agent to write a memory file. `03.AgentHarness` has its own mode texts, because file memory is off there.
- An agent without a tool may still claim that it did something, such as book a table. Say in the instructions what it cannot do.
- After a refused tool call, give the model a reason, or it may ask again and again.
- Tests run a copy of each lesson, so they never change the files of a learner. A test can give the fake model a script of tool calls.
- SQLite reads a file outside the database with `ATTACH`, and DuckDB with functions such as `read_csv`. Read-only mode does not stop that, so `SafeDatabase` and `FactoryData` have extra limits.
- The test helper gives every lesson `CLIENT_KEYS` with two known keys. Without it, the servers print a new key at each start.
- In AgentNetCore, the browser shows the messages that the server sends (`useExternalStoreRuntime`), so the server alone knows the truth. When one tool of an answer needs approval, the framework waits with all tools of that answer. `ChatService` says yes to the harmless ones by itself.
- In AgentCompany, agents believe what a colleague says, even if it is wrong. The code therefore checks each proposal again when the owner approves it.
- After a step is carried out, the tools must show it. If not, the agents plan or pay it a second time.
- Fabric needs, plans and profits are calculated in code (`Factory.cs`, and SQL in `ErpTools.cs`), never by a model. The numbers are chosen so that only the fast supplier is in time for the order of 1200 polo shirts.
- `dotnet test` also runs `apps/Apps.Tests`. It does not test the user interface, so run `npm run build` and try the page in a browser after a change.
- OpenRouter can send a request to different companies. Not all of them support structured output.

## How to add a lesson

1. Create `src/<level>/<number>.<Name>/` with a project file, `Program.cs` and `README.md`. Copy the headings from another lesson.
2. Add the project to `AgentFrameworkLearning.slnx`.
3. Add a test in `tests/Lessons.Tests/LessonTests.cs`.
4. Add the lesson to `README.md`, `docs/learning-path.md`, `docs/study-plan.md`, `docs/my-progress.template.md`, `docs/codegraph.md` and the status table above. A test fails if you forget one.
5. Add a sample answer in `answers/<level>/<number>.<Name>/`, with a hint and a hidden answer on its page. If it has code, add the project to `answers/Answers.slnx` and a test to `answers/Answers.Tests/AnswerTests.cs`. List it in `answers/README.md`, and link to it from the lesson.
6. Add new AI terms to `docs/glossary.md`.
