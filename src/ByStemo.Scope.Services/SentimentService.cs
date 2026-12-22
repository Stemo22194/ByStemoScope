using ByStemo.Scope.Core.Interfaces;

namespace ByStemo.Scope.Services;

public class SentimentService : ISentimentService
{
    private static readonly Dictionary<string, double> Lexicon = new(StringComparer.OrdinalIgnoreCase)
    {
        // Positive
        { "ottimo", 2 }, { "perfetto", 3 }, { "eccellente", 3 }, { "buono", 2 },
        { "bello", 1.5 }, { "interessante", 1.5 }, { "utile", 1.5 }, { "great", 2 },
        { "fantastico", 3 }, { "contento", 2 }, { "soddisfatto", 2.5 }, { "piace", 2 },
        { "piaciuto", 2 }, { "concordo", 1.5 }, { "d'accordo", 1.5 }, { "esatto", 1.5 },
        { "chiaro", 1 }, { "veloce", 1.5 }, { "semplice", 1.5 }, { "facile", 1.5 },
        { "accessibile", 1.5 }, { "economico", 1 }, { "conveniente", 1.5 },
        // Negative
        { "problema", -1.5 }, { "difficile", -1.5 }, { "complicato", -1.5 },
        { "costoso", -2 }, { "caro", -1.5 }, { "troppo", -1 }, { "lento", -1.5 },
        { "sbagliato", -2 }, { "errore", -2 }, { "no", -1 }, { "non", -0.5 },
        { "impossibile", -2.5 }, { "preoccupato", -1.5 }, { "dubbio", -1 },
        { "perplesso", -1.5 }, { "confuso", -1.5 }, { "deluso", -2 },
        { "insoddisfatto", -2.5 }, { "costi", -1 }, { "budget", -0.5 },
        { "ritardo", -1.5 }, { "lunghi", -1 }, { "lungo", -1 },
        // Phrases (multi-word handled separately)
        { "troppo caro", -3 }, { "troppo costoso", -3 }, { "non va bene", -2.5 },
        { "non mi piace", -2.5 }, { "non sono d'accordo", -2 }, { "non funziona", -2.5 },
        { "va bene", 2 }, { "mi piace", 2 }, { "perfetto così", 3 },
        { "molto bene", 2.5 }, { "ottima idea", 2.5 }, { "buona idea", 2 }
    };

    private static readonly HashSet<string> Negations = new(StringComparer.OrdinalIgnoreCase)
    {
        "non", "no", "mai", "niente", "nessuno", "senza"
    };

    public double Analyze(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;

        var lower = text.ToLowerInvariant();
        var words = lower.Split(new[] { ' ', ',', '.', '!', '?', ';', ':', '\n', '\r' },
            StringSplitOptions.RemoveEmptyEntries);

        double score = 0;
        int count = 0;

        // Check multi-word phrases first
        foreach (var phrase in Lexicon.Keys.Where(k => k.Contains(' ')))
        {
            if (lower.Contains(phrase))
            {
                score += Lexicon[phrase];
                count++;
            }
        }

        // Single words
        for (int i = 0; i < words.Length; i++)
        {
            var word = words[i];
            if (Lexicon.TryGetValue(word, out var weight))
            {
                // Check for negation in previous word
                bool negated = i > 0 && Negations.Contains(words[i - 1]);
                score += negated ? -weight : weight;
                count++;
            }
        }

        if (count == 0) return 0;
        // Normalize to -1..1
        var normalized = score / (count + 1);
        return Math.Clamp(normalized, -1.0, 1.0);
    }

    public string GetColor(double score)
    {
        if (score > 0.3) return "#22C55E";   // green
        if (score < -0.3) return "#EF4444";  // red
        return "#EAB308";                     // yellow
    }
}