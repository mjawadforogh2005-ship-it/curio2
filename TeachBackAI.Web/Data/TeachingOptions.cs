namespace TeachBackAI.Web.Data;

public static class TeachingOptions
{
    public const string DefaultPersona = "Classmate";
    public const string DefaultLanguage = "en";

    public static readonly IReadOnlyDictionary<string, string> Personas = new Dictionary<string, string>
    {
        ["Curious kid"] = "Ask simple why questions like an eight-year-old. Use everyday examples and avoid jargon.",
        [DefaultPersona] = "Speak as a friendly peer. Ask natural follow-ups and request concrete examples.",
        ["Skeptical interviewer"] = "Politely press for precision, edge cases and what happens when an assumption fails."
    };

    public static readonly IReadOnlyDictionary<string, string> Languages = new Dictionary<string, string>
    {
        ["en"] = "English", ["ru"] = "Русский", ["kk"] = "Қазақша"
    };

    public static string Persona(string? value) => value != null && Personas.ContainsKey(value) ? value : DefaultPersona;
    public static string Language(string? value) => value != null && Languages.ContainsKey(value) ? value : DefaultLanguage;
}
