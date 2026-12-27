# I modelli dei documenti

Il modello decide l'aspetto di brief, preventivi e riepiloghi. Si sceglie in **Impostazioni, Modello dei documenti**; la scelta vale dopo "Salva impostazioni".

- **Standard:** neutro, senza marchi. Usa il nome e il logo scritti nel riquadro Azienda.
- **Personalizza:** crea un modello tuo con intestazione, logo, motto, colori, caratteri, riga in fondo, titoli dei documenti, prossimi passi e spazio per la firma.
- **Importa:** un file `.modello`, oppure la carta intestata in PDF (vale la prima pagina), PNG, JPG o SVG.
- **Esporta:** salva il modello in un file, per un altro computer o un collega.
- **By Stemo:** compare solo se il nome dello studio è "By Stemo". Segue il tema del programma.

I modelli stanno in `%APPDATA%\ByStemo\Modelli`, in comune con ByStemo Check. Non fanno parte del backup dei dati: per conservarli usa Esporta. I documenti già creati non cambiano.

## Per chi sviluppa

Un `.modello` è un JSON; le immagini sono in base64. I campi sono in `DocumentModel.cs`, uguale in Scope e in Check a parte il namespace: un campo nuovo va aggiunto in entrambi. In un logo SVG `{accento}` e `{inchiostro}` diventano i colori adatti allo sfondo.
