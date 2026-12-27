using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ByStemo.Scope.Core.Models;

// Scope and Check read the same model files. This file is the same in both programs, except for the namespace:
// a field added in one must be added in the other, or that program would lose it when it saves a model.

public enum CoverStyle
{
    /// <summary>On the paper, with a line of the accent colour.</summary>
    Semplice,
    /// <summary>On a full band of the text colour.</summary>
    Fascia,
    /// <summary>The user's own page lies under every sheet.</summary>
    CartaIntestata,
    /// <summary>The band with the diagonals of By Stemo.</summary>
    Bande
}

public class ModelException : Exception
{
    public ModelException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>How the documents look, and the words that do not change from one client to another.</summary>
public class DocumentModel
{
    public const string StandardId = "standard", ByStemoId = "bystemo", Extension = ".modello";
    private const int MaxPicture = 8_000_000;

    /// <summary>The file name, or the name of a model that comes with the program.</summary>
    [JsonIgnore] public string Id { get; set; } = "";
    [JsonIgnore] public bool BuiltIn => Id is StandardId or ByStemoId;

    public string Name { get; set; } = "";
    public CoverStyle Cover { get; set; }

    /// <summary>All three colours, or none: without them the model follows the palette chosen in the program.</summary>
    public string? Ink { get; set; }
    public string? Paper { get; set; }
    public string? Accent { get; set; }
    [JsonIgnore] public bool FollowsPalette => Ink == null;

    public string TitleFont { get; set; } = "Manrope";
    public string TextFont { get; set; } = "Inter";

    /// <summary>PNG, JPG or SVG. In an SVG {accento} and {inchiostro} become the colours that suit the background. Without it the logo of the studio is used.</summary>
    public byte[]? Logo { get; set; }
    public bool LogoWithName { get; set; }
    public string Motto { get; set; } = "";
    public string Footer { get; set; } = "";

    /// <summary>The page under the text, and how much of it to leave free, in millimetres.</summary>
    public byte[]? Letterhead { get; set; }
    public int TopMargin { get; set; } = 40;
    public int BottomMargin { get; set; } = 28;

    // Only in the documents of Scope
    public string BriefTitle { get; set; } = "Brief di progetto";
    public string QuoteTitle { get; set; } = "Preventivo";
    public string RecapTitle { get; set; } = "Riepilogo dell'incontro";
    public List<string> NextSteps { get; set; } = new()
    {
        "Conferma del preventivo da parte del cliente",
        "Definizione dettagliata dei requisiti",
        "Avvio della fase di progettazione",
        "Sviluppo e consegna nei tempi concordati"
    };
    public bool Signature { get; set; } = true;

    public static DocumentModel Standard() => new() { Id = StandardId, Name = "Standard", Ink = "#1F2430", Paper = "#FFFFFF", Accent = "#3E6286" };

    /// <summary>The identity of By Stemo. It is a trade mark, not a style: the programs offer it only to that studio.</summary>
    public static DocumentModel ByStemo() => new()
    {
        Id = ByStemoId, Name = "By Stemo", Cover = CoverStyle.Bande, LogoWithName = true, Motto = "La tecnologia, resa utile.",
        Logo = Encoding.UTF8.GetBytes("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 140 125"><g fill-rule="evenodd">
            <path d="M49 53L67 73L91 74L97 78L96 87L79 109L99 109L121 81L121 68L116 61L110 58L85 53Z M30 32L38 42L47 38L58 38L68 40L112 40L99 23L92 19L43 19L39 20Z" fill="{accento}"/>
            <path d="M22 43L13 56L12 63L14 69L51 108L69 109L76 100L61 89L26 51Z" fill="{inchiostro}"/></g></svg>
            """)
    };

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, Converters = { new JsonStringEnumConverter() }
    };

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static DocumentModel Parse(string json)
    {
        DocumentModel? model;
        try { model = JsonSerializer.Deserialize<DocumentModel>(json, Json); }
        catch (JsonException ex) { throw new ModelException("Il file non è un modello di documento valido.", ex); }
        // Any other JSON would be read as a model without a name.
        if (model == null || string.IsNullOrWhiteSpace(model.Name)) throw new ModelException("Il file non è un modello di documento valido.");
        if (model.Problem() is { } problem) throw new ModelException(problem);
        return model;
    }

    public DocumentModel Copy()
    {
        var copy = JsonSerializer.Deserialize<DocumentModel>(ToJson(), Json)!;
        copy.Id = Id;
        return copy;
    }

    /// <summary>Tidies up the values and says what prevents the model from being used, if anything.</summary>
    public string? Problem()
    {
        static string Clean(string? text, string empty = "") => string.IsNullOrWhiteSpace(text) ? empty : text.Trim();
        (Name, Motto, Footer) = (Clean(Name), Clean(Motto), Clean(Footer));
        (TitleFont, TextFont) = (Clean(TitleFont, "Manrope"), Clean(TextFont, "Inter"));
        (BriefTitle, QuoteTitle, RecapTitle) = (Clean(BriefTitle, "Brief di progetto"), Clean(QuoteTitle, "Preventivo"), Clean(RecapTitle, "Riepilogo dell'incontro"));
        NextSteps = (NextSteps ?? new()).Select(step => Clean(step)).Where(step => step != "").ToList();
        (TopMargin, BottomMargin) = (Math.Clamp(TopMargin, 10, 110), Math.Clamp(BottomMargin, 10, 80));

        if (Name == "") return "Scrivi il nome del modello.";
        if (!Enum.IsDefined(Cover)) return "Il tipo di intestazione non è valido.";
        if (new[] { Ink, Paper, Accent }.Any(color => color != null))
        {
            if (new[] { Ink, Paper, Accent }.Any(color => color == null || !Regex.IsMatch(color, @"\A#[0-9A-Fa-f]{6}\z")))
                return "I colori si scrivono con # e sei cifre, per esempio #1F2430.";
            // The cards are white: the text must be readable there too.
            if (DocumentLook.Contrast(Ink!, "#FFFFFF") < 4.5 || DocumentLook.Contrast(Ink!, Paper!) < 4.5)
                return "Il testo non si leggerebbe bene: scegli un colore del testo più scuro o uno sfondo più chiaro.";
        }
        foreach (var picture in new[] { Logo, Letterhead })
            if (picture != null && PictureProblem(picture) is { } problem) return problem;
        if (Cover == CoverStyle.CartaIntestata && Letterhead == null) return "Scegli l'immagine o il PDF della carta intestata.";
        return null;
    }

    public static string? PictureProblem(byte[] picture)
    {
        if (picture.Length > MaxPicture) return "L'immagine supera gli 8 MB: usane una più leggera.";
        var known = picture.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) || picture.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }) || IsSvg(picture);
        return known ? null : "L'immagine deve essere PNG, JPG o SVG.";
    }

    public static bool IsSvg(byte[] picture) => Encoding.UTF8.GetString(picture, 0, Math.Min(picture.Length, 2000)).Contains("<svg", StringComparison.OrdinalIgnoreCase);
}

/// <summary>The colours of a document, with those that stay readable on each background.</summary>
public sealed record DocumentLook(string Primary, string Paper, string Accent, string AccentSoft, string Secondary, string Muted, string Border)
{
    public const string White = "#FFFFFF";
    public string OnPrimaryMuted { get; init; } = "#C9CBD1";
    public string OnAccent { get; init; } = White;
    /// <summary>The accent for small text on the dark band and on the paper.</summary>
    public string AccentOnPrimary { get; init; } = White;
    public string AccentOnPaper { get; init; } = White;
    /// <summary>What is fine, next to the red and the amber.</summary>
    public string Good { get; init; } = White;

    public static DocumentLook For(DocumentModel model, string palette)
    {
        var look = model.FollowsPalette
            ? palette switch
            {
                "dynamic" => new DocumentLook("#151515", "#F5F5F2", "#B8D96B", "#F1F6E3", "#858585", "#55564F", "#DADAD2"),
                "signature" => new DocumentLook("#171D2A", "#F2F0EA", "#C58B63", "#F6EAE1", "#858D9C", "#5B6170", "#DDD7CA"),
                _ => new DocumentLook("#17191E", "#F4F4F1", "#4778E8", "#E9EEFD", "#858A96", "#5E6270", "#DCDCD6")
            }
            : new DocumentLook(model.Ink!, model.Paper!, model.Accent!, Mix(model.Accent!, White, .13), Mix(model.Ink!, White, .52), Mix(model.Ink!, White, .72), Mix(model.Ink!, model.Paper!, .14));
        return look with
        {
            OnAccent = Contrast(White, look.Accent) >= 4 ? White : look.Primary,
            AccentOnPrimary = Contrast(look.Accent, look.Primary) >= 3.5 ? look.Accent : White,
            AccentOnPaper = Contrast(look.Accent, look.Paper) >= 4 ? look.Accent : look.Primary,
            Good = Warm(look.Accent) ? look.Secondary : look.Accent
        };
    }

    public static string Mix(string a, string b, double share)
    {
        var (x, y) = (Parts(a), Parts(b));
        return "#" + string.Concat(x.Zip(y, (p, q) => ((int)Math.Round(p * share + q * (1 - share))).ToString("X2")));
    }

    public static double Contrast(string a, string b)
    {
        static double Light(string color)
        {
            var p = Parts(color).Select(v => v / 255d).Select(v => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4)).ToArray();
            return .2126 * p[0] + .7152 * p[1] + .0722 * p[2];
        }
        var (x, y) = (Light(a), Light(b));
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }

    // Red, orange and copper would be taken for a problem.
    private static bool Warm(string color)
    {
        var p = Parts(color);
        return p[0] > p[1] * 1.2 && p[0] > p[2] * 1.2;
    }

    private static int[] Parts(string color) => new[] { 1, 3, 5 }.Select(i => Convert.ToInt32(color.Substring(i, 2), 16)).ToArray();
}

/// <summary>The models that come with the program and those of the user, one file each.</summary>
public class ModelLibrary
{
    private readonly string _folder;
    private readonly Action<string, Exception> _log;

    public ModelLibrary(string folder, Action<string, Exception>? log = null) => (_folder, _log) = (folder, log ?? ((_, _) => { }));

    /// <summary>The model for settings written before models existed: who had the name By Stemo keeps those documents.</summary>
    public static string FirstChoice(string? company) => IsByStemo(company) ? DocumentModel.ByStemoId : DocumentModel.StandardId;

    private static bool IsByStemo(string? company) => "By Stemo".Equals(company?.Trim(), StringComparison.OrdinalIgnoreCase);

    public List<DocumentModel> List(string? company, string? selected)
    {
        var models = new List<DocumentModel> { DocumentModel.Standard() };
        if (IsByStemo(company) || selected == DocumentModel.ByStemoId) models.Add(DocumentModel.ByStemo());
        try
        {
            if (Directory.Exists(_folder))
                models.AddRange(Directory.GetFiles(_folder, "*" + DocumentModel.Extension).Select(Path.GetFileName).Select(id => Read(id!)).OfType<DocumentModel>()
                    .OrderBy(model => model.Name, StringComparer.CurrentCultureIgnoreCase));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _log("Modelli non leggibili", ex); }
        return models;
    }

    /// <summary>Never falls back on By Stemo: a model that is gone becomes the neutral one.</summary>
    public DocumentModel Get(string? id) => id switch
    {
        DocumentModel.ByStemoId => DocumentModel.ByStemo(),
        null or "" or DocumentModel.StandardId => DocumentModel.Standard(),
        _ => Read(id) ?? DocumentModel.Standard()
    };

    private DocumentModel? Read(string id)
    {
        try
        {
            var model = DocumentModel.Parse(File.ReadAllText(PathOf(id)));
            model.Id = id;
            return model;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ModelException) { _log($"Modello {id} non leggibile", ex); return null; }
    }

    // The id comes from the settings: only the name counts, never a path.
    private string PathOf(string id) => Path.Combine(_folder, Path.GetFileName(id));

    /// <summary>Writes the model, giving a file to a new one.</summary>
    public void Save(DocumentModel model)
    {
        if (model.Problem() is { } problem) throw new ModelException(problem);
        Guard(() =>
        {
            Directory.CreateDirectory(_folder);
            if (model.Id == "" || model.BuiltIn)
            {
                var name = string.Concat(model.Name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '-' : ch)).Trim(' ', '.');
                if (name.Length > 60) name = name[..60].TrimEnd(' ', '.');
                if (name == "") name = "Modello";
                model.Id = name + DocumentModel.Extension;
                for (var i = 2; File.Exists(PathOf(model.Id)); i++) model.Id = $"{name} {i}{DocumentModel.Extension}";
            }
            Write(model, PathOf(model.Id));
        }, "Non è stato possibile salvare il modello.");
    }

    public DocumentModel Import(string file)
    {
        DocumentModel? model = null;
        Guard(() =>
        {
            if (new FileInfo(file).Length > 30_000_000) throw new ModelException("Il file è troppo grande per essere un modello.");
            model = DocumentModel.Parse(File.ReadAllText(file));
        }, "Non è stato possibile leggere il file.");
        return model!;
    }

    public void Export(DocumentModel model, string file) => Guard(() => Write(model, file), "Non è stato possibile salvare il file.");

    public void Delete(DocumentModel model)
    {
        if (!model.BuiltIn && model.Id != "") Guard(() => File.Delete(PathOf(model.Id)), "Non è stato possibile eliminare il modello.");
    }

    // Written aside first, so an interruption cannot leave half a file.
    private static void Write(DocumentModel model, string file)
    {
        File.WriteAllText(file + ".tmp", model.ToJson());
        File.Move(file + ".tmp", file, overwrite: true);
    }

    private static void Guard(Action action, string message)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { throw new ModelException(message, ex); }
    }
}
