using Newtonsoft.Json.Linq;

namespace Alxaal.Strats;

// The strat files come from XIVA, which also sets Splatoon up. Alxaal doesn't: these only let those files compile as they are.
internal abstract record SplatoonWant(string Title);

internal sealed record ScriptValuesWant(string Title, string Script, JObject Values, string Text, string? Note, string Url) : SplatoonWant(Title)
{
	public SplatoonMove[] Moves { get; init; } = [];

	public string[] Hides { get; init; } = [];

	public string? LayoutOff { get; init; }
}

internal sealed record ScriptWant(string Title, string Script, string Config, SplatoonOption[] Options, string Url) : SplatoonWant(Title);

internal sealed record LayoutWant(string Title, string Layout, string Config, string? Off, SplatoonElements? Elements, string Url) : SplatoonWant(Title);

internal readonly record struct SplatoonMove(string Element, JObject Values);

internal readonly record struct SplatoonOption(string Field, string Label, bool On);

internal sealed record SplatoonElements(string Prefix, string Name, bool On);

internal sealed record SplatoonHas
{
	public bool Layout(string name) => false;

	public bool Script(string fullName) => false;
}
