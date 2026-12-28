# Glossary

The new words from all lessons, in alphabetical order.

| Word | Meaning |
|---|---|
| Agent | A language model with instructions, and later also tools and memory. |
| API key | A secret text that tells a server which app is calling. |
| Approval | A yes or no from a person before a tool runs. |
| Background agent | An agent that works on a task while the main agent continues. |
| Capstone | A last project in which you use everything you have learned. |
| Checkpoint | A saved copy of the state of a workflow after a step. |
| Column store | A database that keeps the values of each column together, so sums over many rows are fast. |
| Concurrent | At the same time. |
| Context provider | A class that gives the agent extra information or tools before each answer. |
| Coordinator | An agent that asks other agents and writes the final answer. |
| CSV | A text file with one row on each line and commas between the values. |
| Description | A text in the `[Description]` attribute that tells the model what a tool is for. |
| DuckDB | A database for analysis that runs inside your program. |
| Edge | A connection that sends the result of one step to the next. |
| Endpoint | One address of a server, such as `/chat`. |
| Event | A message about something that happened in the workflow. |
| Executor | One step in a workflow. |
| Group chat | A conversation in which several agents take turns and see all messages. |
| Handoff | One agent gives the conversation to another agent, which then answers the user. |
| Harness | A ready-made set of tools and instructions around a model that helps it finish longer tasks. |
| Hosting | Running an agent inside a server that answers requests from other programs. |
| Human in the loop | A person takes part in the workflow at a fixed point. |
| Instructions | A text that tells the agent how to behave. It applies to every question. |
| Language model | A program that has learned from a huge amount of text. It writes an answer one small piece at a time, by choosing what is likely to come next. |
| Manager | The code that decides who speaks next in a group chat and when the chat ends. |
| MCP (Model Context Protocol) | A common language between AI programs and tools. |
| MCP client | A program that uses the tools of an MCP server. |
| MCP server | A program that offers tools to AI programs. |
| Memory | Facts that an agent keeps from one conversation to the next. |
| Middleware | Code that runs before and after a step, and can change or stop it. |
| Mode | The way the agent works at this moment, such as plan or execute. |
| OpenAPI | A description of an API that other programs can read. |
| Prompt | The text you send to the model. |
| Prompt injection | A text that tries to give your agent instructions, for example hidden in an email or a web page. |
| Proposal | A step that an agent wants to take. The program does it only after a person approves it. |
| Proxy | A server that receives a request, checks it and sends it on to another server. |
| RAG (retrieval-augmented generation) | First search your documents, then give the model what you found together with the question. |
| Rate limit | The largest number of requests that an app may send in a certain time. |
| Read-only | Able to read, but not to change anything. |
| Request port | A step in which the workflow waits for an answer from outside. |
| Resume | Continue from a checkpoint. |
| Sequential | One after the other. |
| Server-sent events | A way to send an answer in small pieces over one open connection. |
| Session | The history of one conversation. |
| Session store | The place where a server keeps the conversations between requests. |
| Skill | A folder with instructions for one kind of task, which the agent loads when it needs them. |
| Source | The document that an answer comes from. |
| SQL | The language of databases. |
| SQLite | A database in one file. It needs no server. |
| Streaming | Showing the answer while the model is still writing it. |
| Structured output | An answer with a fixed shape, instead of free text. |
| Token | A small piece of text. Model services count tokens to calculate the price. |
| Tool | A C# method that the agent may call. A model cannot look up live data by itself. |
| Turn token | A signal that tells the agents to start. |
| Workflow | A set of connected steps. An agent decides for itself what to do next, but a workflow follows your plan. |
