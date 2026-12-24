using System.Globalization;
using System.Text;

namespace ByStemo.Scope.Core.Models;

/// <summary>Finds catalogue entries from the words a client would use.</summary>
public static class ClientWords
{
    // Beginnings of words, without accents: "prenot" covers prenotare, prenotazione, prenotarsi...
    private static readonly Dictionary<string, string[]> Stems = new()
    {
        ["Design custom (homepage + template)"] = new[] { "grafic", "aspetto", "layout" },
        ["Responsive mobile"] = new[] { "telefon", "cellular", "smartphone", "tablet" },
        ["CMS (gestione contenuti)"] = new[] { "aggiornare", "modificare", "testi", "wordpress" },
        ["Form contatto"] = new[] { "modulo", "email", "richiest", "scriver" },
        ["SEO base (meta, sitemap, robots)"] = new[] { "google", "motor", "posizionament", "indicizz" },
        ["Blog"] = new[] { "articol", "notizi", "news" },
        ["Multilingua"] = new[] { "lingu", "ingles", "tedesc", "frances", "spagnol", "tradu", "stranier" },
        ["Area riservata"] = new[] { "login", "privat", "registra", "password" },
        ["Analytics (GA4)"] = new[] { "statistic", "visit", "google" },
        ["Prenotazioni e appuntamenti"] = new[] { "prenot", "appuntament", "agenda", "disponibil" },
        ["Preventivatore online"] = new[] { "preventiv", "calcolator", "configurator" },
        ["Portfolio o galleria filtrabile"] = new[] { "foto", "immagin", "lavori", "progetti", "video" },
        ["Calendario eventi"] = new[] { "event", "serat", "programma" },
        ["Landing page per campagne"] = new[] { "pubblicit", "campagn", "ads", "promozion" },
        ["Animazioni e micro-interazioni"] = new[] { "animat", "effett", "moviment" },
        ["Iscrizione newsletter"] = new[] { "iscriv", "mailing", "email" },
        ["Contatto WhatsApp o chat dal vivo"] = new[] { "messagg", "whats", "chattare" },
        ["Mappa e sedi"] = new[] { "indicazion", "negozi", "maps", "raggiung", "indirizz" },
        ["Recensioni Google"] = new[] { "opinion", "recens", "stell" },
        ["SEO locale"] = new[] { "zona", "vicin", "google" },
        ["Catalogo prodotti + varianti"] = new[] { "ecommerce", "negozi", "vend", "shop", "taglie", "color", "articol" },
        ["Carrello + checkout"] = new[] { "ecommerce", "acquist", "compr", "cassa" },
        ["Pagamento (Stripe/PayPal)"] = new[] { "pag", "carta", "bonific", "satispay" },
        ["Gestione ordini (admin)"] = new[] { "ordin" },
        ["Spedizioni"] = new[] { "spedi", "conseg", "corrier", "tracking" },
        ["Recensioni prodotti"] = new[] { "opinion", "recens", "stell", "vot" },
        ["Wishlist"] = new[] { "preferit", "desider" },
        ["Coupon/sconti"] = new[] { "scont", "promozion", "offert", "codice" },
        ["Ricerca e filtri avanzati"] = new[] { "cerca", "filtr", "trovar" },
        ["Recupero carrelli abbandonati"] = new[] { "abbandon", "recuper" },
        ["Resi e rimborsi"] = new[] { "reso", "restitu", "rimbors", "cambi" },
        ["Listini B2B e sconti per cliente"] = new[] { "rivenditor", "ingross", "azienda", "aziende", "listin" },
        ["Abbonamenti e pagamenti ricorrenti"] = new[] { "abbon", "mensil", "ricorrent", "rinnov" },
        ["Programma fedeltà"] = new[] { "punti", "premi", "tessera", "fedel" },
        ["Buoni regalo"] = new[] { "gift", "regal" },
        ["Sincronizzazione magazzino"] = new[] { "giacenz", "scort", "disponibil", "inventari" },
        ["Vendita su Amazon ed eBay"] = new[] { "marketplace" },
        ["Feed Google Shopping e Meta"] = new[] { "facebook", "instagram", "pubblicit" },
        ["Vendita in più valute"] = new[] { "dollar", "ester", "valut", "sterlin" },
        ["Fatturazione elettronica (SDI)"] = new[] { "fattur" },
        ["Autenticazione + ruoli"] = new[] { "login", "utent", "permess", "password", "acced" },
        ["CRUD entità principali"] = new[] { "anagrafic", "clienti", "archivi", "schede" },
        ["Dashboard con KPI"] = new[] { "grafici", "panoramic", "andament", "statistic" },
        ["Export (PDF/Excel)"] = new[] { "esport", "stamp", "scaric" },
        ["Notifiche (email/push)"] = new[] { "avvis", "notific", "promemori", "ricord" },
        ["API REST"] = new[] { "colleg" },
        ["Integrazione ERP/CRM"] = new[] { "colleg", "gestional", "contabilit" },
        ["Import da Excel e CSV"] = new[] { "import", "caric", "fogli" },
        ["Report personalizzabili"] = new[] { "resocont", "riepilog", "statistic" },
        ["Gestione documenti"] = new[] { "allegat", "contratt", "archivi", "file" },
        ["Flussi di approvazione"] = new[] { "approv", "autorizz", "conferm" },
        ["Calendario e scadenze"] = new[] { "agenda", "scad", "promemori", "turn" },
        ["Firma digitale dei documenti"] = new[] { "firm" },
        ["Assistenza e ticket"] = new[] { "segnalazion", "problem", "supporto" },
        ["Gestione multi-azienda"] = new[] { "filial", "sedi", "aziende" },
        ["Ricerca globale"] = new[] { "cerca", "trovar" },
        ["Uso da smartphone (PWA)"] = new[] { "telefon", "cellular", "tablet" },
        ["Autenticazione"] = new[] { "login", "registra", "password", "acced", "account" },
        ["Push notifications"] = new[] { "avvis", "notific", "promemori" },
        ["Offline mode"] = new[] { "internet", "connession" },
        ["Store publishing"] = new[] { "pubblicare", "android", "iphone", "apple", "google", "scaric" },
        ["Percorso di benvenuto"] = new[] { "tutorial", "spiegazion", "guida" },
        ["Accesso biometrico"] = new[] { "impront", "volto", "viso", "faccia" },
        ["Mappe e geolocalizzazione"] = new[] { "mappa", "posizion", "gps", "vicin" },
        ["Fotocamera e lettura codici"] = new[] { "foto", "barre", "qr", "scansion" },
        ["Acquisti in-app"] = new[] { "compr", "pag", "premium" },
        ["Chat in tempo reale"] = new[] { "messagg", "chattare" },
        ["Tema scuro"] = new[] { "dark", "notturn" },
        ["Prototipo navigabile"] = new[] { "anteprim", "bozz", "prova" },
        ["Identità visiva di base"] = new[] { "logo", "color", "marchio", "brand" },
        ["Cookie banner e consensi"] = new[] { "privacy", "gdpr" },
        ["Accessibilità WCAG 2.2 AA"] = new[] { "disabil", "ipovedent" },
        ["Ottimizzazione delle prestazioni"] = new[] { "veloc", "lent", "rapid" },
        ["Accesso con Google, Microsoft o Apple"] = new[] { "login", "facebook" },
        ["Verifica in due passaggi"] = new[] { "sicurezz", "otp", "2fa" },
        ["Registro delle attività"] = new[] { "storic", "log" },
        ["Assistente AI"] = new[] { "intelligenz", "artificial", "chatgpt", "chatbot" },
        ["Migrazione dei dati esistenti"] = new[] { "trasfer", "spostare", "vecchi" },
        ["Backup automatici"] = new[] { "copia", "copie", "salvatagg" },
        ["Formazione e manuale d'uso"] = new[] { "corso", "impar", "insegn", "istruzion" }
    };

    private static readonly HashSet<string> Fillers = new(
        ("il lo la gli le un uno una di da in con su per tra fra ed che del dello della dei degli delle al allo alla ai agli alle " +
         "nel nella nei nelle dal dalla sul sulla vuole vogliono vorrei vorrebbe vorrebbero serve servono avere fare mettere anche poi").Split(' '));

    /// <summary>Lower case, without accents, only the words that carry meaning.</summary>
    public static string[] Split(string text)
        => Words(text).Where(word => word.Length > 1 && !Fillers.Contains(word)).ToArray();

    /// <summary>How well one word recalls an entry: 0 is not at all, 3 is part of its name.</summary>
    public static int Score(string word, string name)
    {
        var nameWords = Words(name).ToList();
        if (nameWords.Contains(word)) return 3;
        if (word.Length < 3) return Stems.GetValueOrDefault(name)?.Contains(word) == true ? 2 : 0;
        if (nameWords.Any(other => other.StartsWith(word))) return 3;
        if (Stems.GetValueOrDefault(name)?.Any(stem => word.StartsWith(stem) || stem.StartsWith(word)) == true) return 2;

        // Other endings of the same word: recensire, recensioni.
        return nameWords.Any(other => SharedStart(word, other) >= Math.Max(5, word.Length - 2)) ? 1 : 0;
    }

    /// <summary>Entries with their own words, to check them against the catalogue.</summary>
    public static IEnumerable<string> KnownNames => Stems.Keys;

    private static IEnumerable<string> Words(string text)
    {
        var plain = new string(text.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        return plain.Replace("e-commerce", "ecommerce")
            .Split(plain.Where(c => !char.IsLetterOrDigit(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries);
    }

    private static int SharedStart(string a, string b)
        => a.Zip(b).TakeWhile(pair => pair.First == pair.Second).Count();
}
