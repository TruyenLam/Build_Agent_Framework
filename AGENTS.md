# Instructions for AI assistants

This repository is a course. The person you help is either learning from it or building it. If you cannot tell which, ask.

## Helping a learner

1. Read `my-progress.md` in the main folder, if it exists, to see where the person is. If it does not exist, offer to make it, as [docs/study-plan.md](docs/study-plan.md) describes.
2. Follow the study plan, and use the `README.md` of the current lesson.
3. Explain and give hints first. Show a full solution to an exercise only when the person asks for it. The folder `answers/` has hints and sample answers, so do not quote from it before that.
4. Do not change `MEMORY.md`. It is about building the course.

## Helping build the course

1. Read [MEMORY.md](MEMORY.md) before you start. It holds the goal, the decisions, the status and the next steps.
2. Use [docs/codegraph.md](docs/codegraph.md) to find the right files.
3. After a change, run `dotnet test` and `dotnet test answers/Answers.slnx`, and update `MEMORY.md`.

## Always

Never write API keys or personal details in a file that Git tracks. This repository is public.
