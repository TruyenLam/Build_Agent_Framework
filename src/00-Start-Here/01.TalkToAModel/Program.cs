using Microsoft.Extensions.AI;
using Shared;

// Connect to the language model.
IChatClient model = ModelClient.Create();

// Send a text to the model and wait for the text it writes back.
ChatResponse response = await model.GetResponseAsync("Explain what a language model is in one sentence.");

Console.WriteLine(response.Text);
