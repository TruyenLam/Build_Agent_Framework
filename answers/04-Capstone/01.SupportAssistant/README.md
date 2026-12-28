# Sample answers: Support assistant

Lesson: [01.SupportAssistant](../../../src/04-Capstone/01.SupportAssistant/README.md)

Exercises 1 to 3 are together in this program. Exercise 4 has [its own page](../02.SupportAssistantOnline/README.md). Each exercise has its own hint and answer, so you can open them one at a time.

## Exercise 1

Add a document about opening hours and ask about it.

**Hint:** you need no new code. Where are the other documents?

<details>
<summary>Show the answer</summary>

Add a file such as [documents/opening-hours.md](documents/opening-hours.md). The search reads all `.md` files in that folder. Use the words that customers use, such as "open", because the search compares words.

</details>

## Exercise 2

Add a tool that changes the delivery address of an order. Decide whether it needs approval.

**Hint:** start from `RefundOrder`. Which orders may still get a new address? What can go wrong if somebody else asks for the change?

<details>
<summary>Show the answer</summary>

`ChangeAddress` is in [OrderTools.cs](OrderTools.cs).

- **It needs approval.** With a wrong address, the package goes to a stranger, and you cannot easily get it back. The employee sees the order number and the new address before saying yes.
- **The rules are in code**, as for a refund: the order must belong to this customer, and it must still be on its way.
- All orders in the lesson have already arrived, so there is a new order, 1003. Its `DaysAgo` is `null`, which means "not arrived yet". A refund now checks that too.
- `GetOrders` shows the new address, so the agent can answer questions about it later.

You may decide differently. For example, a change could be allowed without approval when the customer has just signed in again. What matters is that you can explain your choice.

</details>

## Exercise 3

Save the refunds in a file, so that nobody can get the same refund twice after a restart.

**Hint:** replace the `HashSet` in `OrderTools` with a class that reads and writes a file. What should happen first: write down the refund, or pay the money?

<details>
<summary>Show the answer</summary>

[RefundFile.cs](RefundFile.cs) keeps the order numbers in `data/refunds.json`.

- `TryAdd` checks and saves in one step, inside a lock. Two refunds at the same moment cannot both see "not refunded".
- The refund is written down **before** the money goes out. If the program stops in between, the customer has no money yet, and the shop can repair that by hand. The other way round, the shop could pay twice.
- The program writes a new file and then swaps it with the old one. If the power goes out while writing, the old file is still complete.

A file is enough for one program on one computer. A real shop uses a database, where a rule such as "each order number only once" does the same job for many servers.

</details>

## Run it

```
dotnet run --project answers/04-Capstone/01.SupportAssistant
```

Try this conversation. Type `y` when a line starts with `[shop]`.

```
When are you open on Saturday?
Please send the sleeping bag to Lake Road 7 in Hamburg instead.
I want a refund for the tent.
exit
```

Then start the program again and ask for the refund of the tent once more.
