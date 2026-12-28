# 04. Answers from your own documents (RAG)

Level: Intermediate

## Goal

Let an agent answer questions about texts that the model has never seen.

## New words

- **RAG (retrieval-augmented generation):** first search your documents, then give the model what you found together with the question.
- **Source:** the document that an answer comes from.

## Run it

In Visual Studio, right-click `04.Rag` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/04.Rag
```

Read [Program.cs](Program.cs) next to this page.

## How it works

The folder `documents` holds three short texts about a shop that does not exist.

1. You ask a question.
2. `TextSearchProvider` calls `SearchAsync`, your own search method. The line that starts with `[search]` shows what it found.
3. The framework adds the text of those documents to the question.
4. The model writes an answer and names the document.

The second question finds nothing, so the agent should say that it does not know. The instructions ask for that. Without them, a model often makes up an answer.

The search in this lesson only counts shared words. It does not know that "send back" means "return". Larger programs often use a **vector search**, which compares the meaning of texts. You can replace `SearchAsync` without changing the agent.

The model reads everything the search finds. Search only in documents that the user may see, and be careful with documents that other people can change, because a text can contain hidden instructions.

## Try it yourself

Add a document about opening hours and ask when the shop is open. Then ask how to "send back" a product, and look at what the search finds.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/04.Rag/README.md).

## Next

Next lesson: [Intermediate, 05. Middleware](../../02-Intermediate/05.Middleware/README.md)

To read more: [RAG](https://learn.microsoft.com/en-us/agent-framework/agents/rag)
