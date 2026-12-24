using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.Services;

/// <summary>A send that failed; the message is written for the user.</summary>
public class MailException : Exception
{
    public MailException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Sends email through the user's Mailflare (POST /api/v1/send).</summary>
public class MailService
{
    // A redirect would turn the request into something else: it means the address is wrong.
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(90) };

    private const string Uncertain = "Mailflare non ha confermato l'invio. Controlla la posta inviata prima di riprovare.";

    public static bool IsConfigured(AppSettings s) => ServerAddress(s.MailflareUrl) != null
        && !string.IsNullOrWhiteSpace(s.MailflareKey) && MailboxId(s.MailflareMailbox).Length > 0 && IsEmail(s.MailFrom);

    public static bool IsEmail(string? value) => value != null && Regex.IsMatch(value, @"^[^@\s,;<>]+@[^@\s,;<>]+\.[^@\s,;<>]+$");

    /// <summary>The server's address, or null when it is not usable. The key only travels encrypted.</summary>
    public static string? ServerAddress(string? value)
    {
        value = value?.Trim() ?? string.Empty;
        if (value.Length > 0 && !value.Contains("://"))
            value = "https://" + value;
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
            ? uri.GetLeftPart(UriPartial.Authority)
            : null;
    }

    /// <summary>Accepts the id alone or the link of the mailbox's settings page.</summary>
    public static string MailboxId(string? value)
    {
        value = value?.Trim() ?? string.Empty;
        var link = Regex.Match(value, @"mailboxes/([^/?#\s]+)");
        return link.Success ? link.Groups[1].Value : value;
    }

    public static string Fill(string template, Project project, AppSettings settings)
    {
        var contact = project.Client?.ContactName?.Trim() ?? string.Empty;
        if (contact.Length == 0)
            template = template.Replace(" {contatto}", string.Empty);
        return template
            .Replace("{contatto}", contact)
            .Replace("{azienda}", project.Client?.CompanyName ?? string.Empty)
            .Replace("{progetto}", project.Title)
            .Replace("{scadenza}", DateTime.Today.AddDays(settings.QuoteValidityDays).ToString("dd/MM/yyyy"))
            .Replace("{studio}", settings.CompanyName);
    }

    public async Task SendAsync(AppSettings settings, string to, string subject, string text, string? pdfPath = null)
    {
        if (!IsConfigured(settings))
            throw new MailException("Collega Mailflare in Impostazioni, riquadro Email.");

        var key = settings.MailflareKey!.Trim();
        if (key.Any(ch => ch is <= ' ' or > '~'))
            throw new MailException("La chiave API contiene caratteri non validi. Incollala di nuovo in Impostazioni.");

        var attachments = pdfPath == null
            ? Array.Empty<object>()
            : new object[]
            {
                new { filename = Path.GetFileName(pdfPath), type = "application/pdf", contentBase64 = Convert.ToBase64String(await File.ReadAllBytesAsync(pdfPath)) }
            };

        // A header accepts no line breaks.
        subject = Regex.Replace(subject, @"\s+", " ").Trim();
        using var request = new HttpRequestMessage(HttpMethod.Post, ServerAddress(settings.MailflareUrl) + "/api/v1/send")
        {
            Content = JsonContent.Create(new
            {
                mailboxId = MailboxId(settings.MailflareMailbox),
                from = settings.MailFrom,
                to,
                subject = subject.Length > 500 ? subject[..500] : subject,
                text,
                attachments
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);

        HttpStatusCode status;
        string body;
        try
        {
            using var response = await Http.SendAsync(request);
            status = response.StatusCode;
            body = await response.Content.ReadAsStringAsync();
        }
        catch (HttpRequestException ex) when (ex.HttpRequestError is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or HttpRequestError.SecureConnectionError)
        {
            throw new MailException("Mailflare non è raggiungibile. Controlla la connessione e l'indirizzo in Impostazioni.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            // The request may have arrived: retrying blindly could send it twice.
            throw new MailException(Uncertain, ex);
        }

        var (sent, detail) = Read(body);
        if (status == HttpStatusCode.OK && sent)
            return;
        throw new MailException(Explain((int)status, detail), new HttpRequestException($"Mailflare {(int)status}: {detail}"));
    }

    // Success carries the message's id; anything else means another page answered.
    private static (bool Sent, string? Detail) Read(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind != JsonValueKind.Object)
                return (false, null);
            return (json.RootElement.TryGetProperty("messageId", out _),
                json.RootElement.TryGetProperty("error", out var error) ? error.ToString() : null);
        }
        catch (JsonException)
        {
            return (false, null);
        }
    }

    private static string Explain(int status, string? detail) => status switch
    {
        401 => "Mailflare non accetta la chiave API. Serve una chiave con il permesso \"send\": creane una nuova e inseriscila in Impostazioni.",
        403 when detail?.StartsWith("Sender address") == true => "Il mittente non appartiene alla casella scelta. Controllalo in Impostazioni.",
        403 or 404 when detail != null => "La chiave non può inviare da questa casella. Controlla la casella in Impostazioni.",
        413 => "Il PDF è troppo grande per Mailflare.",
        422 => "Mailflare ha bloccato questo destinatario, perché un invio precedente è stato respinto.",
        400 => "Mailflare non ha accettato i dati dell'email. Controlla mittente e casella in Impostazioni.",
        // Behind Cloudflare a timeout arrives as an answer, while the server may still be sending.
        502 or 503 or 504 or (>= 520 and <= 527) => Uncertain,
        >= 500 when detail != null => $"Mailflare non è riuscito a spedire: {(detail.Length > 160 ? detail[..160] + "…" : detail)}",
        >= 500 => Uncertain,
        _ => "A questo indirizzo non risponde Mailflare. Controllalo in Impostazioni."
    };
}
