# ByStemo Scope

Accompagna la consulenza con il cliente: raccoglie funzionalità, note e decisioni, stima tempi e costi e crea i documenti. Primo programma della suite By Stemo.

## Uso

1. **Scegli o crea il cliente** e apri una nuova consulenza.
2. **Aggiungi funzionalità, pagine e note** mentre parlate. Giorni e prezzo si aggiornano da soli.
3. **Crea il documento:** brief, preventivo o riepilogo in PDF. Il preventivo si può inviare per email con Mailflare.

All'inizio apri Impostazioni: nome e logo dello studio, tariffa e modello dei documenti. I modelli sono spiegati in [docs/modelli.md](docs/modelli.md).

## Struttura

| Cartella | Contenuto |
|---|---|
| `src/ByStemo.Scope.Core` | Clienti, progetti, impostazioni e modelli dei documenti |
| `src/ByStemo.Scope.Data` | Archivio SQLite e catalogo delle funzionalità |
| `src/ByStemo.Scope.Services` | Stime, PDF ed email |
| `src/ByStemo.Scope.UI` | L'applicazione WPF, .NET 8 |
| `tests` | Test di modelli e documenti |
| `installer` | Script di Inno Setup |

## Compilare

```powershell
dotnet test tests/ByStemo.Scope.Tests
powershell -ExecutionPolicy Bypass -File installer/build-installer.ps1
```

I dati stanno in `%APPDATA%\ByStemo\Scope`. La variabile `BYSTEMO_SCOPE_DATA` sposta tutto in un'altra cartella, per le prove.

## Aggiornamenti

All'apertura Scope chiede a GitHub se c'è una versione più recente e, se c'è, la propone in una barra in alto. Non invia dati sui clienti o sul lavoro. Senza internet non mostra nulla.

L'avviso compare quando su GitHub c'è una release con:

- un tag più alto della versione installata, per esempio `v1.3`, uguale a `<Version>` nel progetto UI e a `MyAppVersion` nello script dell'installer;
- l'installer `ByStemo.Scope-Setup-….exe` allegato;
- "pre-release" non selezionato, dalla 1.0 in poi. Prima della 1.0 valgono anche le pre-release.

## Licenza

Copyright 2026 By Stemo. Il codice è distribuito con licenza [Apache 2.0](LICENSE): si può usare, modificare e vendere, conservando licenza e crediti. Nome, logo e motto By Stemo sono esclusi: le regole sono in [MARCHIO.md](MARCHIO.md). Componenti di altri autori e relative licenze sono in [NOTICE](NOTICE) e nella cartella [licenze](licenze).

### QuestPDF non è open source

I PDF sono creati con [QuestPDF](https://www.questpdf.com/license/), che ha una licenza propria. È gratuita per privati e aziende sotto 1 milione di dollari di ricavi annui e per i progetti open source con licenza riconosciuta; restano esclusi, tra gli altri, enti pubblici e società quotate. Chi riusa il codice deve verificare la propria situazione: vale il testo in [licenze/QuestPDF.md](licenze/QuestPDF.md).
