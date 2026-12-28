# Study plan

This plan takes you through the lessons in five weeks, with two short sessions a week. Go faster or slower if you like. The order matters more than the speed.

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
4. Do "Try it yourself". This is where you learn the most.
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

## Week 4: longer tasks and workflows

- Do [03.AgentHarness](../src/02-Intermediate/03.AgentHarness/README.md)
- Do [01.FirstWorkflow](../src/03-Advanced/01.FirstWorkflow/README.md)
- Answer: Who switches the agent from plan mode to execute mode in the lesson, and why?
- Answer: When is a workflow a better choice than an agent?

<details>
<summary>Show the answers</summary>

- Your program does, after you accept the plan. This way the agent cannot switch by itself.
- When you know the steps, and their order, in advance.

</details>

## Week 5: several agents, a server and your own project

- Do [02.SequentialAgents](../src/03-Advanced/02.SequentialAgents/README.md)
- Do [03.Hosting](../src/03-Advanced/03.Hosting/README.md)
- Answer: Why use two agents instead of one with longer instructions?
- Answer: Why does the client send a conversation ID with each request?
- Build a small project of your own, with at least one tool and one session

<details>
<summary>Show the answers</summary>

- Each agent has one clear job, so it is easier to understand, test and change. The price is an extra call to the model.
- Each request stands alone. The ID tells the server which conversation to load.

</details>

Ideas for your project:

- A study helper that asks you questions and remembers which ones you got wrong.
- An assistant that searches a list of products in your own C# code.
- A pair of agents in which one writes an email and the other checks its tone.

## Get new lessons

1. Commit your changes on the `my-work` branch.
2. Switch to `main` and choose **Git > Pull**.
3. Switch back to `my-work` and merge `main` into it.

Then compare your `my-progress.md` with the template and add the new steps.

## What comes next

More lessons are planned. See the [learning path](learning-path.md).
