# Study plan

This plan takes you through the lessons in four weeks, with two short sessions a week. Go faster or slower if you like. The order matters more than the speed.

To mark a step as done, change `[ ]` to `[x]` in your own copy of this file and save it. The first empty box shows where to continue.

## How to study a lesson

1. Read the Goal and New words on the lesson page.
2. Run the lesson before you read the code.
3. Read `Program.cs`. Then set a breakpoint and press **F5** to follow it step by step.
4. Do "Try it yourself". This is where you learn the most.
5. Answer the questions below without looking at the lesson.

## Week 1: models and agents

- [ ] Finish the [setup](setup.md)
- [ ] Do [01.TalkToAModel](../src/00-Start-Here/01.TalkToAModel/README.md)
- [ ] Do [01.FirstAgent](../src/01-Basics/01.FirstAgent/README.md)
- [ ] Answer: Why can the same question give two different answers?
- [ ] Answer: What does an agent have that a plain model call does not?

<details>
<summary>Show the answers</summary>

- The model chooses among likely next words, so the wording can change each time.
- An agent has instructions that apply to every question. It can also have tools and a session.

</details>

## Week 2: tools and conversations

- [ ] Do [02.Tools](../src/01-Basics/02.Tools/README.md)
- [ ] Do [03.Conversations](../src/01-Basics/03.Conversations/README.md)
- [ ] Answer: Who runs the tool, the model or your program?
- [ ] Answer: What happens if you ask a second question without the session?

<details>
<summary>Show the answers</summary>

- Your program runs it. The model only asks for the call and chooses the values.
- The agent does not know about the first question.

</details>

## Week 3: data and workflows

- [ ] Do [01.StructuredOutput](../src/02-Intermediate/01.StructuredOutput/README.md)
- [ ] Do [01.FirstWorkflow](../src/03-Advanced/01.FirstWorkflow/README.md)
- [ ] Answer: Does structured output guarantee that the values are correct?
- [ ] Answer: When is a workflow a better choice than an agent?

<details>
<summary>Show the answers</summary>

- No. It gives the answer a fixed shape, but the values can still be wrong.
- When you know the steps, and their order, in advance.

</details>

## Week 4: several agents and your own project

- [ ] Do [02.SequentialAgents](../src/03-Advanced/02.SequentialAgents/README.md)
- [ ] Answer: Why use two agents instead of one with longer instructions?
- [ ] Build a small project of your own, with at least one tool and one session

<details>
<summary>Show the answer</summary>

- Each agent has one clear job, so it is easier to understand, test and change. The price is an extra call to the model.

</details>

Ideas for your project:

- A study helper that asks you questions and remembers which ones you got wrong.
- An assistant that searches a list of products in your own C# code.
- A pair of agents in which one writes an email and the other checks its tone.

## What comes next

More lessons are planned. See the [learning path](learning-path.md).
