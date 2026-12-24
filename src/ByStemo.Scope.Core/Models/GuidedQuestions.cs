namespace ByStemo.Scope.Core.Models;

/// <summary>What an answer brings into the proposal: a catalogue feature, or an included service.</summary>
public sealed record AnswerHint(string Answer, string? Feature = null, string? Constraint = null);

/// <summary>A question for the meeting. Without options the answer is free text.</summary>
public sealed record GuidedQuestion(string Key, string Section, string Text, string[] Options, AnswerHint[] Hints);

/// <summary>The checklist of the first meeting. Keys are stored with the answers: never reuse or rename them.</summary>
public static class GuidedQuestions
{
    public const string ToClarify = "Da chiarire";
    private const string Yes = "Sì";
    private const string No = "No";

    public static IReadOnlyList<GuidedQuestion> For(ProjectType type)
        => Start.Concat(ByType(type)).Concat(Practical).ToList();

    public static IEnumerable<GuidedQuestion> All
        => Start.Concat(Enum.GetValues<ProjectType>().SelectMany(ByType)).Concat(Practical);

    private static readonly GuidedQuestion[] Start =
    {
        Open("goal", "Il progetto", "Qual è il risultato più importante da ottenere?"),
        Open("audience", "Il progetto", "A chi si rivolge?"),
        Ask("replace", "Il progetto", "C'è già un sito o un programma da sostituire?", "Migrazione dei dati esistenti"),
        new("brand", "Il progetto", "Ha già un logo e un'identità visiva?", new[] { Yes, No, ToClarify },
            new[] { new AnswerHint(No, "Identità visiva di base") })
    };

    private static readonly GuidedQuestion[] Practical =
    {
        Pick("texts", "Aspetti pratici", "Chi prepara testi e immagini?", "Il cliente", "Noi", ToClarify),
        new("hosting", "Aspetti pratici", "Dobbiamo occuparci noi dell'hosting?", new[] { Yes, No, ToClarify },
            new[] { new AnswerHint(Yes, Constraint: "hosting") }),
        new("maintenance", "Aspetti pratici", "Vuole assistenza e aggiornamenti dopo la consegna?", new[] { Yes, No, ToClarify },
            new[] { new AnswerHint(Yes, Constraint: "maintenance") }),
        Ask("training", "Aspetti pratici", "Qualcuno del suo team va formato?", "Formazione e manuale d'uso"),
        Open("deadline", "Aspetti pratici", "Entro quando serve? C'è una data da rispettare?"),
        Open("decision", "Aspetti pratici", "Chi prende la decisione finale?")
    };

    private static GuidedQuestion[] ByType(ProjectType type)
    {
        var section = Labels.For(type);
        return type switch
        {
            ProjectType.Vetrina => new[]
            {
                Ask("site-content", section, "Vuole aggiornare da solo testi e immagini?", "CMS (gestione contenuti)"),
                Ask("site-booking", section, "I clienti devono poter prenotare dal sito?", "Prenotazioni e appuntamenti"),
                Ask("site-works", section, "Vuole mostrare lavori o progetti realizzati?", "Portfolio o galleria filtrabile"),
                Ask("site-news", section, "Pubblicherà notizie o articoli?", "Blog"),
                Ask("site-languages", section, "Il sito serve in più lingue?", "Multilingua"),
                new("site-contact", section, "Come preferisce essere contattato?", new[] { "Modulo", "WhatsApp", "Telefono", ToClarify },
                    new[] { new AnswerHint("Modulo", "Form contatto"), new AnswerHint("WhatsApp", "Contatto WhatsApp o chat dal vivo") }),
                Ask("site-local", section, "Lavora soprattutto con clienti della zona?", "SEO locale", "Mappa e sedi"),
                Ask("site-mailing", section, "Vuole inviare novità o offerte via email?", "Iscrizione newsletter"),
                Ask("site-private", section, "Serve una zona riservata ai clienti?", "Area riservata")
            },
            ProjectType.ECommerce => new[]
            {
                new("shop-size", section, "Quanti prodotti venderà?", new[] { "Fino a 50", "Da 50 a 500", "Oltre 500", ToClarify },
                    new[] { new AnswerHint("Oltre 500", "Ricerca e filtri avanzati") }),
                Ask("shop-variants", section, "I prodotti hanno taglie, colori o altre varianti?", "Catalogo prodotti + varianti"),
                Ask("shop-stock", section, "Vende anche in negozio, con lo stesso magazzino?", "Sincronizzazione magazzino"),
                Ask("shop-b2b", section, "Ci sono prezzi diversi per rivenditori o clienti?", "Listini B2B e sconti per cliente"),
                Ask("shop-promo", section, "Userà codici sconto o promozioni?", "Coupon/sconti"),
                Ask("shop-market", section, "Vende già su Amazon o eBay?", "Vendita su Amazon ed eBay"),
                Ask("shop-returns", section, "Vuole gestire resi e rimborsi dal sito?", "Resi e rimborsi"),
                Ask("shop-loyalty", section, "Vuole premiare chi torna a comprare?", "Programma fedeltà"),
                Ask("shop-invoice", section, "Le fatture vanno emesse in automatico?", "Fatturazione elettronica (SDI)")
            },
            ProjectType.Gestionale => new[]
            {
                Open("erp-today", section, "Come gestite oggi questo lavoro?"),
                Pick("erp-users", section, "Quante persone lo useranno?", "Una", "Da 2 a 10", "Oltre 10", ToClarify),
                Ask("erp-roles", section, "Ognuno deve vedere solo le proprie cose?", "Autenticazione + ruoli"),
                Ask("erp-excel", section, "Ci sono dati da recuperare da Excel?", "Import da Excel e CSV"),
                Ask("erp-approval", section, "Qualcosa va approvato da un responsabile?", "Flussi di approvazione"),
                Ask("erp-documents", section, "Dovete archiviare documenti?", "Gestione documenti"),
                Ask("erp-deadlines", section, "Ci sono scadenze da ricordare?", "Calendario e scadenze"),
                Ask("erp-outside", section, "Si userà anche fuori ufficio, dal telefono?", "Uso da smartphone (PWA)"),
                Ask("erp-link", section, "Deve collegarsi a programmi già in uso?", "Integrazione ERP/CRM")
            },
            ProjectType.AppMobile => new[]
            {
                new("app-platform", section, "Per quali telefoni?", new[] { "iPhone", "Android", "Entrambi", ToClarify },
                    new[] { "iPhone", "Android", "Entrambi" }.Select(x => new AnswerHint(x, "Store publishing")).ToArray()),
                Ask("app-account", section, "Gli utenti devono registrarsi?", "Autenticazione"),
                Ask("app-offline", section, "Deve funzionare anche senza internet?", "Offline mode"),
                Ask("app-push", section, "Deve inviare avvisi sul telefono?", "Push notifications"),
                Ask("app-camera", section, "Serve la fotocamera o la lettura di codici?", "Fotocamera e lettura codici"),
                Ask("app-map", section, "Servono mappe o posizione dell'utente?", "Mappe e geolocalizzazione"),
                Ask("app-chat", section, "Gli utenti devono scriversi tra loro o con voi?", "Chat in tempo reale"),
                Ask("app-pay", section, "Si pagherà qualcosa dentro l'app?", "Acquisti in-app")
            },
            ProjectType.IntegrazioneApi => new[]
            {
                Open("api-systems", section, "Quali sistemi vanno collegati?"),
                new("api-docs", section, "Il fornitore mette a disposizione una documentazione?", new[] { Yes, No, ToClarify },
                    new[] { new AnswerHint(No, "Analisi API esistente") }),
                Ask("api-live", section, "I dati devono aggiornarsi subito?", "Webhook in tempo reale"),
                Ask("api-schedule", section, "Basta un aggiornamento a orari fissi?", "Sincronizzazione pianificata"),
                Ask("api-format", section, "I due sistemi usano codici o formati diversi?", "Mappatura e trasformazione dati"),
                Ask("api-critical", section, "Se il collegamento si ferma, il lavoro si blocca?", "Avvisi sui malfunzionamenti", "Coda dei messaggi")
            },
            _ => Array.Empty<GuidedQuestion>()
        };
    }

    private static GuidedQuestion Ask(string key, string section, string text, params string[] features)
        => new(key, section, text, new[] { Yes, No, ToClarify }, features.Select(feature => new AnswerHint(Yes, feature)).ToArray());

    private static GuidedQuestion Pick(string key, string section, string text, params string[] options)
        => new(key, section, text, options, Array.Empty<AnswerHint>());

    private static GuidedQuestion Open(string key, string section, string text)
        => new(key, section, text, Array.Empty<string>(), Array.Empty<AnswerHint>());
}
