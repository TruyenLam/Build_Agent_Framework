using System.ComponentModel;

namespace SupportAssistant;

[Description("A report about one support conversation.")]
internal sealed record Report(
    [property: Description("The subject in at most six words.")] string Subject,
    [property: Description("What the customer wanted and what happened, in at most two sentences.")] string Summary,
    [property: Description("True if the customer got what they needed.")] bool Solved);
