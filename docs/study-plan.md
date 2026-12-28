# Study plan

This plan takes you through the lessons in sixteen weeks, with two short sessions a week. Go faster or slower if you like. The order matters more than the speed.

## Before you start

Make your own progress file, so that you always know where to continue:

1. Copy [my-progress.template.md](my-progress.template.md) to the main folder of the repository.
2. Rename the copy to `my-progress.md`.
3. When you finish a step, change `[ ]` to `[x]` and save the file. The first empty box shows where to continue.

In a terminal, you can make the copy with one command:

```
cp docs/my-progress.template.md my-progress.md
```

Git ignores `my-progress.md`, so it stays on your computer and nobody else sees it.

The exercises ask you to change the lesson code. Make a branch for that, so that your changes do not get in the way of updates. In Visual Studio, choose **Git > New Branch** and call it `my-work`.

## How to study a lesson

1. Read the Goal and New words on the lesson page.
2. Run the lesson before you read the code.
3. Read `Program.cs`. Then set a breakpoint and press **F5** to follow it step by step.
4. Do "Try it yourself". This is where you learn the most. If you are stuck, use the hint in the [sample answers](../answers/README.md), and compare your own answer afterwards.
5. Answer the questions below without looking at the lesson.

## Week 1: models and agents

- Finish the [setup](setup.md)
- Do [01.TalkToAModel](../src/00-Start-Here/01.TalkToAModel/README.md)
- Do [01.FirstAgent](../src/01-Basics/01.FirstAgent/README.md)
- Answer: Why can the same question give two different answers?
- Answer: What does an agent have that a plain model call does not?

<details>
<summary>Show the answers</summary>

- The model chooses among likely next words, so the wording can change each time.
- An agent has instructions that apply to every question. It can also have tools and a session.

</details>

## Week 2: tools and conversations

- Do [02.Tools](../src/01-Basics/02.Tools/README.md)
- Do [03.Conversations](../src/01-Basics/03.Conversations/README.md)
- Answer: Who runs the tool, the model or your program?
- Answer: What happens if you ask a second question without the session?

<details>
<summary>Show the answers</summary>

- Your program runs it. The model only asks for the call and chooses the values.
- The agent does not know about the first question.

</details>

## Week 3: data and memory

- Do [01.StructuredOutput](../src/02-Intermediate/01.StructuredOutput/README.md)
- Do [02.Memory](../src/02-Intermediate/02.Memory/README.md)
- Answer: Does structured output guarantee that the values are correct?
- Answer: What is the difference between a session and memory?

<details>
<summary>Show the answers</summary>

- No. It gives the answer a fixed shape, but the values can still be wrong.
- A session holds the messages of one conversation. Memory holds facts that the agent can use in every conversation.

</details>

## Week 4: longer tasks and your own documents

- Do [03.AgentHarness](../src/02-Intermediate/03.AgentHarness/README.md)
- Do [04.Rag](../src/02-Intermediate/04.Rag/README.md)
- Answer: Who switches the agent from plan mode to execute mode in the lesson, and why?
- Answer: How does the model know the rules of a shop that does not exist?

<details>
<summary>Show the answers</summary>

- Your program does, after you accept the plan. This way the agent cannot switch by itself.
- Your program searches the documents and sends the text it finds together with the question.

</details>

## Week 5: checks and skills

- Do [05.Middleware](../src/02-Intermediate/05.Middleware/README.md)
- Do [06.AgentSkills](../src/02-Intermediate/06.AgentSkills/README.md)
- Answer: Why is a rule in middleware stronger than a rule in the instructions?
- Answer: What does the agent know about a skill before it opens it?

<details>
<summary>Show the answers</summary>

- Middleware is normal code, so it always runs. A model can ignore its instructions.
- Only the name and the description.

</details>

## Week 6: safety and helpers

- Do [07.ToolApproval](../src/02-Intermediate/07.ToolApproval/README.md)
- Do [08.BackgroundAgents](../src/02-Intermediate/08.BackgroundAgents/README.md)
- Answer: Which tools should ask for approval?
- Answer: What does a background agent know about your conversation?

<details>
<summary>Show the answers</summary>

- Tools that send, pay, change or delete something, especially when you cannot undo it.
- Only the text that the main agent sends it.

</details>

## Week 7: workflows

- Do [01.FirstWorkflow](../src/03-Advanced/01.FirstWorkflow/README.md)
- Do [02.SequentialAgents](../src/03-Advanced/02.SequentialAgents/README.md)
- Answer: When is a workflow a better choice than an agent?
- Answer: Why use two agents instead of one with longer instructions?

<details>
<summary>Show the answers</summary>

- When you know the steps, and their order, in advance.
- Each agent has one clear job, so it is easier to understand, test and change. The price is an extra call to the model.

</details>

## Week 8: a server and agents side by side

- Do [03.Hosting](../src/03-Advanced/03.Hosting/README.md)
- Do [04.ConcurrentAgents](../src/03-Advanced/04.ConcurrentAgents/README.md)
- Answer: What must you add before you put the agent online?
- Answer: When can agents work at the same time?

<details>
<summary>Show the answers</summary>

- Sign-in, a link between each conversation and its user, and a limit on the number of requests.
- When no agent needs the answer of another agent.

</details>

## Week 9: agents that work together

- Do [05.Handoff](../src/03-Advanced/05.Handoff/README.md)
- Do [06.GroupChat](../src/03-Advanced/06.GroupChat/README.md)
- Answer: Who answers the user after a handoff?
- Answer: Why does a group chat need a maximum number of turns?

<details>
<summary>Show the answers</summary>

- The agent that received the conversation, not the first agent.
- The agents may never agree, and every turn costs time and money.

</details>

## Week 10: people and restarts

- Do [07.HumanApproval](../src/03-Advanced/07.HumanApproval/README.md)
- Do [08.Checkpoints](../src/03-Advanced/08.Checkpoints/README.md)
- Answer: Where does a workflow wait for a person?
- Answer: What happens to a step that was not finished when the program stopped?

<details>
<summary>Show the answers</summary>

- At a request port. It continues when your program sends the response.
- It runs again from its beginning, so it must be safe to repeat.

</details>

## Week 11: a complete program

- Do [01.SupportAssistant](../src/04-Capstone/01.SupportAssistant/README.md)
- Answer: Why does the refund tool check the rules, when an employee also approves the refund?

<details>
<summary>Show the answer</summary>

- The model can choose a wrong order, and a person can say yes too quickly. A rule in code always applies.

</details>

## Week 12: databases

- Do [01.Database](../src/05-Real-Systems/01.Database/README.md)
- Do [02.DataAnalysis](../src/05-Real-Systems/02.DataAnalysis/README.md)
- Answer: Why is "never delete anything" in the instructions not enough?
- Answer: When do you choose DuckDB instead of SQLite?

<details>
<summary>Show the answers</summary>

- A model can ignore its instructions. A database that is open only for reading cannot be changed.
- For questions about many rows at once. SQLite is better for many small reads and changes.

</details>

## Week 13: tools and agents for other programs

- Do [03.McpServer](../src/05-Real-Systems/03.McpServer/README.md)
- Do [04.BackendApi](../src/05-Real-Systems/04.BackendApi/README.md)
- Answer: What does an MCP server offer, and what does a backend API offer?
- Answer: Why must the server find the name of the app itself?

<details>
<summary>Show the answers</summary>

- An MCP server offers tools to AI programs. A backend API offers your agent to any program.
- An app could send a wrong name and then read the conversations of another app.

</details>

## Week 14: one place for the key

- Do [05.ModelProxy](../src/05-Real-Systems/05.ModelProxy/README.md)
- Answer: What do you win when only the proxy knows the real key?

<details>
<summary>Show the answer</summary>

- The key is in one place, and you can stop or limit each app without changing the key.

</details>

## Week 15: a complete application

- Run [AgentNetCore](../apps/AgentNetCore/README.md) and try the questions on its page
- Choose one row of the table "Every part comes from a lesson", and compare the code with the lesson
- Answer: The model asks to issue fabric. Which two checks come before the fabric leaves the stock?

<details>
<summary>Show the answer</summary>

- The user must say yes, and then the code checks the order, the stock, the bill of materials and the role of the user.

</details>

## Week 16: a company of agents

- Run [AgentCompany](../apps/AgentCompany/README.md) and try the four steps on its page
- Open the messages under "Who asked whom", and find a question that one department asked another
- Do one exercise of "Try it yourself"
- Answer: Why does the code count the messages, and not the model?

<details>
<summary>Show the answer</summary>

- A model does not know when a conversation is too long, and it can forget a rule. The code always stops at the limit.

</details>

## Your own project

Build a small project of your own, with at least one tool and one session. Some ideas:

- A study helper that asks you questions and remembers which ones you got wrong.
- An assistant that searches a list of products in your own C# code.
- A pair of agents in which one writes an email and the other checks its tone.

## Get new lessons

1. Commit your changes on the `my-work` branch.
2. Switch to `main` and choose **Git > Pull**.
3. Switch back to `my-work` and merge `main` into it.

Then compare your `my-progress.md` with the template and add the new steps.

## What comes next

The [learning path](learning-path.md) lists all lessons. To go further, read the [documentation of Microsoft Agent Framework](https://learn.microsoft.com/en-us/agent-framework/).
