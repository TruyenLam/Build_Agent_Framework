# 06. Agent Skills

Level: Intermediate

## Goal

Give an agent instructions for a special task, which it loads only when it needs them.

## New words

- **Skill:** a folder with instructions for one kind of task. The file `SKILL.md` holds the instructions, and other files can hold details.

## Run it

In Visual Studio, right-click `06.AgentSkills` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/06.AgentSkills
```

Read [Program.cs](Program.cs) next to this page.

## How it works

1. At first, the agent sees only the name and the description of each skill.
2. Your question matches the description, so the model calls `load_skill` to read [SKILL.md](skills/thank-you-note/SKILL.md).
3. The skill refers to [style.md](skills/thank-you-note/references/style.md), so the model calls `read_skill_resource`.
4. The model writes the note by those rules.

The lines that start with `[skill]` show steps 2 and 3. If they are missing, the model did not open the skill. A clear description helps, because it is all the model sees when it decides.

You could put all the rules in the instructions of the agent, but then you pay for that text with every question. With skills, an agent can know many tasks and read only what it needs. You can also change a skill without changing C# code.

The `name` in `SKILL.md` must be the same as the name of its folder.

By default, the agent needs approval to open a skill. This lesson turns that off for reading, because the files are our own. Only use skills from people you trust: a skill is a set of instructions that your agent will follow. The next lesson is about approval.

## Try it yourself

Write a second skill, for example for a meeting invitation. Ask for an invitation and check which skill the agent opens.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/06.AgentSkills/README.md).

## Next

Next lesson: [Intermediate, 07. Tool approval](../../02-Intermediate/07.ToolApproval/README.md)

To read more: [Agent Skills](https://learn.microsoft.com/en-us/agent-framework/agents/skills)
