using ByStemo.Scope.Core.Models;
using static ByStemo.Scope.Core.Models.FeatureCategory;

namespace ByStemo.Scope.Data;

/// <summary>
/// Features added to the catalogue after the first release. They are stored as custom
/// ones, so the user can correct the estimates or remove what is not needed.
/// </summary>
internal static class CatalogExtras
{
    /// <summary>Raise it when adding entries, and give those entries the new number.</summary>
    public const int Version = 1;

    public static IEnumerable<(int Version, Feature Feature)> All()
    {
        foreach (var (type, start, items) in Groups)
            for (var i = 0; i < items.Length; i++)
                yield return (1, new Feature
                {
                    Name = items[i].Name,
                    Description = items[i].Description,
                    Category = items[i].Category,
                    EstimatedDays = items[i].Days,
                    ProjectType = type,
                    SortOrder = start + i,
                    IsCustom = true
                });
    }

    private static readonly (ProjectType? Type, int Start, (string Name, FeatureCategory Category, double Days, string Description)[] Items)[] Groups =
    {
        (ProjectType.Vetrina, 100, new[]
        {
            ("Prenotazioni e appuntamenti", Integrazione, 3.0, "Calendario con disponibilità, conferma e promemoria via email"),
            ("Preventivatore online", Frontend, 3.0, "Percorso guidato che raccoglie le esigenze e propone una stima"),
            ("Portfolio o galleria filtrabile", Frontend, 1.0, "Lavori e immagini organizzati per categoria"),
            ("Calendario eventi", Frontend, 2.0, "Elenco eventi con scheda e aggiunta al calendario"),
            ("Landing page per campagne", Design, 1.0, "Pagina dedicata a una promozione, con modulo e tracciamento"),
            ("Animazioni e micro-interazioni", Design, 1.5, "Movimenti curati, nel rispetto delle preferenze di accessibilità"),
            ("Iscrizione newsletter", Integrazione, 0.5, "Modulo collegato a Brevo, Mailchimp o simili"),
            ("Contatto WhatsApp o chat dal vivo", Integrazione, 0.5, "Pulsante di contatto rapido su tutte le pagine"),
            ("Mappa e sedi", Integrazione, 0.5, "Mappa interattiva con orari e indicazioni"),
            ("Recensioni Google", Integrazione, 0.5, "Recensioni aggiornate mostrate nel sito"),
            ("SEO locale", Seo, 1.0, "Profilo Google Business, dati strutturati e pagine per zona")
        }),
        (ProjectType.ECommerce, 100, new[]
        {
            ("Ricerca e filtri avanzati", Frontend, 2.0, "Ricerca con suggerimenti e filtri per attributi"),
            ("Recupero carrelli abbandonati", Backend, 1.0, "Email automatiche a chi non completa l'acquisto"),
            ("Resi e rimborsi", Backend, 2.0, "Richiesta del cliente e gestione dal pannello"),
            ("Listini B2B e sconti per cliente", Backend, 3.0, "Prezzi riservati, quantità minime e accesso rivenditori"),
            ("Abbonamenti e pagamenti ricorrenti", Integrazione, 3.0, "Rinnovi automatici e gestione da parte del cliente"),
            ("Programma fedeltà", Backend, 3.0, "Punti, livelli e premi"),
            ("Buoni regalo", Backend, 1.5, "Acquisto, invio e utilizzo in cassa"),
            ("Sincronizzazione magazzino", Integrazione, 3.0, "Giacenze allineate con il gestionale"),
            ("Vendita su Amazon ed eBay", Integrazione, 4.0, "Catalogo, giacenze e ordini gestiti in un solo punto"),
            ("Feed Google Shopping e Meta", Integrazione, 1.0, "Catalogo prodotti per le campagne pubblicitarie"),
            ("Vendita in più valute", Backend, 1.5, "Prezzi e pagamenti nella valuta del cliente"),
            ("Fatturazione elettronica (SDI)", Integrazione, 3.0, "Emissione e invio tramite un servizio accreditato")
        }),
        (ProjectType.Gestionale, 100, new[]
        {
            ("Import da Excel e CSV", Backend, 1.5, "Caricamento guidato con controllo degli errori"),
            ("Report personalizzabili", Frontend, 3.0, "Filtri, colonne e viste salvate dall'utente"),
            ("Gestione documenti", Backend, 3.0, "Archivio con cartelle, versioni e permessi"),
            ("Flussi di approvazione", Backend, 3.0, "Richieste con passaggi, responsabili e storico"),
            ("Calendario e scadenze", Frontend, 2.0, "Attività, scadenze e promemoria"),
            ("Fatturazione elettronica (SDI)", Integrazione, 3.0, "Emissione e invio tramite un servizio accreditato"),
            ("Firma digitale dei documenti", Integrazione, 2.0, "Invio in firma e archiviazione tramite un servizio esterno"),
            ("Assistenza e ticket", Backend, 3.0, "Segnalazioni con priorità, assegnazione e stato"),
            ("Gestione multi-azienda", Backend, 4.0, "Dati separati per azienda o sede"),
            ("Ricerca globale", Frontend, 1.0, "Una sola ricerca su tutti gli archivi"),
            ("Uso da smartphone (PWA)", Frontend, 2.0, "Installabile e ottimizzato per l'uso fuori ufficio")
        }),
        (ProjectType.AppMobile, 100, new[]
        {
            ("Percorso di benvenuto", Design, 1.0, "Prime schermate che spiegano l'app e chiedono i permessi"),
            ("Accesso biometrico", Frontend, 1.0, "Impronta o riconoscimento del volto"),
            ("Mappe e geolocalizzazione", Integrazione, 2.0, "Posizione, punti di interesse e indicazioni"),
            ("Fotocamera e lettura codici", Frontend, 1.5, "Foto, QR code e codici a barre"),
            ("Acquisti in-app", Integrazione, 3.0, "Prodotti e abbonamenti tramite App Store e Google Play"),
            ("Chat in tempo reale", Backend, 4.0, "Messaggi tra utenti o con l'assistenza"),
            ("Link diretti alle schermate", Frontend, 1.0, "Apertura dell'app da email, siti e notifiche"),
            ("Tema scuro", Design, 1.0, "Aspetto chiaro o scuro in base al dispositivo"),
            ("Statistiche d'uso e arresti anomali", Integrazione, 1.0, "Dati d'uso e segnalazione automatica degli errori")
        }),
        (ProjectType.IntegrazioneApi, 100, new[]
        {
            ("Autenticazione OAuth 2.0", Backend, 1.0, "Accesso sicuro e rinnovo automatico delle credenziali"),
            ("Mappatura e trasformazione dati", Backend, 2.0, "Conversione dei formati e regole di validazione"),
            ("Webhook in tempo reale", Backend, 1.5, "Ricezione degli eventi con verifica della firma"),
            ("Sincronizzazione pianificata", Backend, 2.0, "Allineamento periodico solo dei dati modificati"),
            ("Coda dei messaggi", Backend, 2.0, "Elaborazione affidabile anche con picchi o servizi fermi"),
            ("Cache e limiti di chiamata", Backend, 1.0, "Meno richieste e rispetto dei limiti del fornitore"),
            ("Pannello di controllo dei flussi", Frontend, 2.0, "Stato, storico e riavvio delle sincronizzazioni"),
            ("Avvisi sui malfunzionamenti", Integrazione, 0.5, "Notifica via email o chat quando un flusso si ferma")
        }),
        (null, 200, new[]
        {
            ("Prototipo navigabile", Design, 2.0, "Schermate cliccabili da approvare prima dello sviluppo"),
            ("Identità visiva di base", Design, 3.0, "Logo, colori, caratteri e linee guida essenziali"),
            ("Cookie banner e consensi", Integrazione, 0.5, "Raccolta e registrazione dei consensi"),
            ("Accessibilità WCAG 2.2 AA", Frontend, 2.0, "Verifica e adeguamento di contrasti, tastiera e lettori di schermo"),
            ("Ottimizzazione delle prestazioni", Frontend, 1.0, "Tempi di caricamento, immagini e Core Web Vitals"),
            ("Accesso con Google, Microsoft o Apple", Integrazione, 1.5, "Ingresso con un account esistente"),
            ("Verifica in due passaggi", Backend, 1.0, "Codice aggiuntivo all'accesso"),
            ("Registro delle attività", Backend, 1.5, "Chi ha fatto cosa e quando"),
            ("Assistente AI", Integrazione, 4.0, "Risposte alle domande degli utenti basate sui contenuti del progetto"),
            ("Migrazione dei dati esistenti", Backend, 2.0, "Trasferimento e verifica di contenuti e archivi"),
            ("Ambiente di prova", Altro, 0.5, "Copia riservata per provare le novità prima della pubblicazione"),
            ("Test automatici", Altro, 2.0, "Controlli ripetibili sulle funzioni principali"),
            ("Backup automatici", Backend, 1.0, "Copie periodiche con prova di ripristino"),
            ("Controllo errori e disponibilità", Integrazione, 0.5, "Avvisi se il servizio si ferma o genera errori"),
            ("Formazione e manuale d'uso", Altro, 1.0, "Sessione con il team e guida scritta")
        })
    };
}
