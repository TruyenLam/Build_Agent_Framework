# Sample answer: 06. Agent Skills

Lesson: [06.AgentSkills](../../../src/02-Intermediate/06.AgentSkills/README.md)

## Exercise

Write a second skill, for example for a meeting invitation. Ask for an invitation and check which skill the agent opens.

## Hint

A skill is a folder in `skills` with a file `SKILL.md`. Copy the first skill and change the name, the description and the steps. The name must be the same as the name of the folder.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

The new skill is one file, [skills/meeting-invitation/SKILL.md](skills/meeting-invitation/SKILL.md). The code only asks a different question.

- The agent sees the names and descriptions of both skills, and opens only the one that fits. The line that starts with `[skill]` shows which one.
- The description says **what** the skill does and **when** to use it. If the agent opens the wrong skill, improve the description first.
- This skill is short, so it needs no extra file such as `references/style.md`.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/06.AgentSkills
```

Look for a line like this one: `[skill] load_skill: meeting-invitation`

</details>
