# Build Agent Framework

Learn [Microsoft Agent Framework](https://learn.microsoft.com/en-us/agent-framework/) by running small C# programs, from a first agent to complete applications.

This free, open-source course is for C# developers who are new to AI agents. You do not need any experience with AI. Each lesson is a console project with one new idea. This is a community project and is not affiliated with Microsoft.

## Choose your path

| You want to | Start with |
|---|---|
| Learn the framework | The quick start below, then the [study plan](docs/study-plan.md) |
| Help build the course | [MEMORY.md](MEMORY.md), then the [codegraph](docs/codegraph.md) |

## Quick start

You need [Visual Studio 2026](https://visualstudio.microsoft.com/) and an API key from [OpenRouter](https://openrouter.ai/), an online service that gives access to many AI models. OpenRouter charges for each request. To use a free model on your own computer instead, see [Ollama](docs/setup.md#use-ollama-for-free).

1. Create an API key and save it in the environment variable `AI_API_KEY`. The [setup guide](docs/setup.md) shows each step.
2. In Visual Studio, choose **Clone a repository** and enter `https://github.com/TruyenLam/Build_Agent_Framework.git`.
3. Open `AgentFrameworkLearning.slnx`.
4. In Solution Explorer, right-click `01.TalkToAModel`, choose **Set as Startup Project**, and press **Ctrl+F5**.

No Visual Studio? The lessons also run from the command line with the .NET 10 SDK. See [Setup](docs/setup.md#without-visual-studio).

To use OpenAI, Azure OpenAI or another service, or to solve a problem, see [Setup](docs/setup.md#use-another-service).

## Start here

| Lesson | What you learn |
|---|---|
| [01. Talk to a model](src/00-Start-Here/01.TalkToAModel/README.md) | Understand what a language model does and call one |

## Basics: one agent

| Lesson | What you learn |
|---|---|
| [01. First agent](src/01-Basics/01.FirstAgent/README.md) | Create an agent and stream its answer |
| [02. Tools](src/01-Basics/02.Tools/README.md) | Let an agent call your C# code |
| [03. Conversations](src/01-Basics/03.Conversations/README.md) | Remember earlier messages |

## Intermediate: more capable agents

| Lesson | What you learn |
|---|---|
| [01. Structured output](src/02-Intermediate/01.StructuredOutput/README.md) | Get data back instead of text |
| [02. Memory](src/02-Intermediate/02.Memory/README.md) | Remember facts in every conversation |
| [03. Agent harness](src/02-Intermediate/03.AgentHarness/README.md) | Let an agent plan a bigger task and carry it out |
| [04. Answers from your own documents (RAG)](src/02-Intermediate/04.Rag/README.md) | Answer questions about texts the model has never seen |
| [05. Middleware](src/02-Intermediate/05.Middleware/README.md) | Add your own checks around an agent |
| [06. Agent Skills](src/02-Intermediate/06.AgentSkills/README.md) | Give an agent instructions that it loads when it needs them |
| [07. Tool approval](src/02-Intermediate/07.ToolApproval/README.md) | Ask a person before a tool runs |
| [08. Background agents](src/02-Intermediate/08.BackgroundAgents/README.md) | Let an agent give work to other agents |

## Advanced: workflows and several agents

| Lesson | What you learn |
|---|---|
| [01. First workflow](src/03-Advanced/01.FirstWorkflow/README.md) | Connect steps in a fixed order |
| [02. Sequential agents](src/03-Advanced/02.SequentialAgents/README.md) | Make two agents work together |
| [03. Hosting](src/03-Advanced/03.Hosting/README.md) | Put an agent behind a web address |
| [04. Concurrent agents](src/03-Advanced/04.ConcurrentAgents/README.md) | Ask several agents at the same time |
| [05. Handoff](src/03-Advanced/05.Handoff/README.md) | Let an agent pass a question to a colleague |
| [06. Group chat](src/03-Advanced/06.GroupChat/README.md) | Let agents discuss a text until it is good |
| [07. Human approval in a workflow](src/03-Advanced/07.HumanApproval/README.md) | Wait for a person in the middle of a workflow |
| [08. Checkpoints](src/03-Advanced/08.Checkpoints/README.md) | Continue a workflow after a stop |

## Capstone: a complete program

| Lesson | What you learn |
|---|---|
| [01. Support assistant](src/04-Capstone/01.SupportAssistant/README.md) | Combine tools, memory, documents, approval and two agents |

## Real systems: data and other programs

| Lesson | What you learn |
|---|---|
| [01. Database](src/05-Real-Systems/01.Database/README.md) | Let an agent answer questions from SQLite, safely |
| [02. Data analysis](src/05-Real-Systems/02.DataAnalysis/README.md) | Find the reason for a change in a large table with DuckDB |
| [03. MCP server](src/05-Real-Systems/03.McpServer/README.md) | Offer your tools to every AI program |
| [04. Backend API](src/05-Real-Systems/04.BackendApi/README.md) | Offer your agent to websites, apps and other platforms |
| [05. Model proxy](src/05-Real-Systems/05.ModelProxy/README.md) | Keep the API key in one place and limit its use |

## Applications: everything together

| Application | What it shows |
|---|---|
| [AgentNetCore](apps/AgentNetCore/README.md) | An ERP assistant for a clothing factory, with a server in C# and a chat window in the browser |
| [AgentCompany](apps/AgentCompany/README.md) | A simulated clothing factory: each department is an agent, a coordinator leads them, and they ask each other |

To study step by step and keep track of where you are, follow the [study plan](docs/study-plan.md).

For AI terms you do not know, see the [glossary](docs/glossary.md).

## How the repository is organised

- `src/` holds the lessons, grouped by level. No lesson depends on another.
- `src/Shared/` only connects the lessons to a model. All other code stays in the lesson, where you can see it.
- `apps/` holds complete applications. Their user interfaces are written in TypeScript and need Node.js. The lessons do not.
- `answers/` holds [hints and sample answers](answers/README.md) for the exercises. Try each exercise first.
- `tests/` runs every lesson against a fake model, so Test Explorer and `dotnet test` need no API key.
- `docs/` holds the setup guide, the study plan, the learning path, the glossary and the [codegraph](docs/codegraph.md), a map of the code.
- [MEMORY.md](MEMORY.md) records the decisions, the status and the next steps for the people who build this course.

Every lesson page uses the same headings: Goal, New words, Run it, How it works, Try it yourself, Next.

## License

This course is free to use, change and share under the [MIT License](LICENSE). Keep the copyright notice when you share it.
