# AgentCompany

A simulation of Heron Garments, a small clothing factory. Each department is an agent, a coordinator leads them, and the agents ask each other questions. You are the owner.

![The coordinator and six departments, with the proposals that wait for the owner](screenshot.jpg)

On the left you talk to the coordinator. On the right you see who asks whom, what they answer, and what waits for your decision. The factory, the customers, the suppliers and all numbers are made up.

This is the most advanced part of the course. Look at [AgentNetCore](../AgentNetCore/README.md) first if a server with a chat window is new to you.

## New words

- **Coordinator:** the agent that receives your question, asks the departments and writes the final answer.
- **Proposal:** a step that an agent wants to take, such as buying parts. The program carries it out only after you approve it.
- **Trims:** everything in a garment that is not fabric, such as buttons, zippers and labels.
- **Bill of materials:** the list of fabric and trims for one piece, and how much of each it needs.
- **Wastage:** the extra material that you lose, for example between the pieces that you cut out of the fabric.
- **Finished goods:** clothes that are ready to be sold.
- **Simulation:** a program that behaves like something real, so you can try things without harm.

## Run it

You need the [API key](../../docs/setup.md) from the course, and [Node.js](https://nodejs.org/) version 22.12 or newer.

1. Build the user interface. You do this once, and again after each change to it. In PowerShell, from the root of the repository:

   ```
   cd apps/AgentCompany/AgentCompany.Web
   npm install
   npm run build
   ```

2. Start the server. In Visual Studio, right-click `AgentCompany.Server`, choose **Set as Startup Project**, and press **Ctrl+F5**. Or use the command line, from the root of the repository:

   ```
   dotnet run --project apps/AgentCompany/AgentCompany.Server
   ```

3. Open `http://localhost:5091`.

Then try these in this order:

1. "Nordhaven Fashion wants 1200 navy polo shirts by 12 February 2027 with 5% discount: 200 S, 400 M, 400 L, 200 XL. Can we do it, and is it worth it?"
2. "Prepare everything that is needed for this order, so that I can decide."
3. Approve the production before the purchases. The program refuses, because fabric is missing. Approve the purchases and try again.
4. "How much money is in the bank now, and how many sewing hours are free until 12 February?"

An answer takes one to two minutes. Click a line under **Who asked whom** to read the whole question and answer.

One question can lead to dozens of calls to the model, so it costs much more than a question in a lesson. The limits below keep the number under control.

## The departments

| Department | What only this department can look up | What it can propose |
|---|---|---|
| Sales | Prices and orders of customers | A sale |
| Materials | Fabric and trims in stock, and the bill of materials | Nothing |
| Production | Free hours in cutting and sewing | Making pieces |
| Purchasing | Offers of the suppliers | Buying materials |
| Finished Goods | Finished pieces in stock, for each size | Nothing |
| Accounting | Money in the bank, costs and profit | Nothing |

No department can answer the first question alone. Production knows the hours, but it must ask Materials what is missing, and Purchasing when it can arrive.

### What makes clothes special

- **Sizes.** 40 free pieces in size S do not help a customer who wants XL. So every order, stock and plan has a number for each size.
- **Fabric for each size.** Size XL needs 16% more fabric than size M. Buttons and labels are the same for all sizes.
- **Wastage.** A polo shirt needs 1.15 m of fabric in size M, and 5% more for the wastage.
- **Two steps.** A piece needs 3 minutes of cutting and 18 minutes of sewing. In each week, the step with less free time decides how many pieces are possible.

The models do not calculate any of this. [Factory.cs](AgentCompany.Server/Company/Factory.cs) does it, and the tools only pass on the result.

## How it works

```
you --> Coordinator --> Finished Goods
                   +--> Production --> Materials
                   |               +-> Purchasing --> Accounting
                   +--> Sales
```

1. [OfficeService](AgentCompany.Server/Office/OfficeService.cs) takes your question and starts one run. It works on one question at a time.
2. [OfficeRun](AgentCompany.Server/Office/OfficeRun.cs) creates the coordinator. The coordinator has no data, only the tool `AskColleague`.
3. `AskColleague` creates the agent of the department, gives it the question and returns its answer.
4. The department has its own tools **and** `AskColleague`, so it can ask other departments directly.
5. Each question and each answer goes into the [log](AgentCompany.Server/Office/OfficeLog.cs) and to the browser as an event.

In the lesson [Background agents](../../src/02-Intermediate/08.BackgroundAgents/README.md), one agent gives work to others. Here every agent can also ask every other agent.

### Why the agents do not talk for ever

A model does not know when a conversation becomes too long, so the code counts:

| Limit | Value |
|---|---|
| Messages for one question | 20 |
| Agents that wait for each other in a chain | 3 |
| Time for one question | 5 minutes |
| Asking somebody who is waiting for you | Not possible |

When a limit is reached, the agent gets a sentence instead of an answer: "Answer with what you know, and say what is missing."

### Why the agents cannot do damage

- A department has only its own tools. Materials cannot see the money.
- `ProposePurchase`, `ProposeProduction` and `ProposeSale` only write a proposal. There is no tool that approves one.
- The price in a purchase comes from the offer in the database, and not from the model.
- When you approve, [Proposals](AgentCompany.Server/Company/Proposals.cs) checks the money, the materials and the hours again. Fabric that arrives after the start of the work does not count. The world may have changed since the proposal.
- A new proposal replaces an open one for the same thing. So a department can correct a mistake, and nothing is bought twice by accident.

### What still goes wrong

The agents make mistakes, and the log helps you to find them. These happened while this application was built:

- The coordinator invented a rule about the size of a box, which nobody had said. A department believed it, and Purchasing changed its proposal. The departments now have the rule to say so when a colleague claims something that their tools do not show. This makes it rarer, but not impossible.
- Production planned pieces a second time that were already approved, and warned that they would be late. Now it has a tool that shows the approved work.
- Purchasing calculated the fabric for all 1200 pieces, although 110 of them were in stock. The coordinator saw it, but the old proposals were in the way. That is why a new proposal now replaces an old one.

So read the numbers of a proposal before you approve it. If something is wrong, reject it and tell the coordinator why.

### Why not a group chat?

In the lesson [Group chat](../../src/03-Advanced/06.GroupChat/README.md), all agents read everything. With seven agents that is a lot of text, and each agent pays for all of it. Here a department reads only the questions that it gets, like in a real office.

## The files

| File | What it does |
|---|---|
| [Departments.cs](AgentCompany.Server/Company/Departments.cs) | Names, subjects and rules of the departments |
| [DepartmentTools.cs](AgentCompany.Server/Company/DepartmentTools.cs) | The tools of each department |
| [Factory.cs](AgentCompany.Server/Company/Factory.cs) | The bill of materials and the plan for cutting and sewing |
| [CompanyDatabase.cs](AgentCompany.Server/Company/CompanyDatabase.cs) | The made-up data, in SQLite |
| [Program.cs](AgentCompany.Server/Program.cs) | The API for the browser |
| [App.tsx](AgentCompany.Web/src/App.tsx) | Holds the state of the page |
| [Chat.tsx](AgentCompany.Web/src/Chat.tsx) | The chat, with [assistant-ui](https://www.assistant-ui.com/) |
| [Office.tsx](AgentCompany.Web/src/Office.tsx) | The plan of the office, the decisions and the log |

While you change the user interface, start the server, run `npm run dev` in `AgentCompany.Web` and open the address that it prints.

## Try it yourself

1. Give Accounting the rule that 30% profit is needed. Does the answer about the order change?
2. Set `MaximumMessages` to 4 and ask the first question again. What does the coordinator say about the missing facts?
3. Add a department, such as Quality Control or Shipping. You need a line in `Departments.All`, and tools in `DepartmentTools.For`. The page shows the new department by itself.

## Start again

The button **Start again** deletes the questions and decisions, and brings back the first data. The data is in `AgentCompany.Server/bin/Debug/net10.0/data`.

## Before you use something like this for real

- Add a sign-in. This application has none, so it answers only on your own computer.
- Decide who may approve what. Here one person approves everything.
- Replace the tools with calls to your real systems. Start with the tools that only read.
- Test with questions whose answers you know, and count how often the agents are right.
