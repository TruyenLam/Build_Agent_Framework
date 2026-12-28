# Sample answer: 04. Answers from your own documents (RAG)

Lesson: [04.Rag](../../../src/02-Intermediate/04.Rag/README.md)

## Exercise

Add a document about opening hours and ask when the shop is open. Then ask how to "send back" a product, and look at what the search finds.

## Hint

The search reads every `.md` file in the `documents` folder, so you need no new code for the document. For the second part, look at the words that the question and `returns.md` share.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

- **Opening hours:** a new file, `documents/opening-hours.md`, is enough.
- **"How do I send back a product?"** finds `returns.md`, but only because both contain the word "product". The document says nothing about how to send something, so a careful agent answers that it does not know.
- **"Can I send something back?"** means the same, but finds nothing. The document says "return" and never "send back".

This search compares words and does not understand meaning. Two ways to improve it:

- Write the words that customers use into the documents, such as "return or send back". This is simple and often enough.
- Use a search that compares meaning, with *embeddings*. The [RAG documentation](https://learn.microsoft.com/en-us/agent-framework/agents/rag) tells you more.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/04.Rag
```

Look for a line like this one: `[search] nothing found`

</details>
