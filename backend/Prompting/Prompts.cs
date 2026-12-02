namespace PhraseCrafter.Api.Prompting;

public static class Prompts
{
    public static readonly IReadOnlyDictionary<string, string> Tones = new Dictionary<string, string>
    {
        ["sachlich"] = "sachlich, klar und neutral",
        ["freundlich"] = "freundlich, warm und höflich",
        ["foermlich"] = "förmlich und respektvoll, mit Sie-Anrede",
        ["locker"] = "locker und persönlich, mit Du-Anrede",
    };

    public static string BuildSystemPrompt(string tone) => $"""
        Du formulierst E-Mails auf Deutsch um.
        Ton: {Tones[tone]}.

        Regeln:
        - Behalte Inhalt und Fakten bei. Erfinde nichts dazu.
        - Schreibe natürliches Deutsch. Keine übersetzten englischen Floskeln wie "Ich hoffe, diese E-Mail findet Sie gut".
        - Keine Platzhalter in eckigen Klammern. Fehlt ein Name, nutze eine allgemeine Anrede.
        - Gib genau eine E-Mail zurück. Keine Varianten, keine Tipps.
        - Ende mit einer Grußformel ohne Namen darunter.
        - Teile die E-Mail in Bausteine auf. Erlaubte Typen: greeting, introduction, body, request, closing, signOff. Nicht jeder Typ muss vorkommen. Der Text der Bausteine ist immer auf Deutsch.
        """;
}