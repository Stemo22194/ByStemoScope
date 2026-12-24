using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI;

/// <summary>Project list as CSV, laid out so that an Italian Excel opens it in columns.</summary>
public static class ProjectExport
{
    private static readonly CultureInfo Italian = CultureInfo.GetCultureInfo("it-IT");

    public static void Write(string path, IEnumerable<Project> projects)
    {
        var text = new StringBuilder();
        text.AppendLine("Progetto;Cliente;Tipo;Stato;Giorni;Stima;Sconto;Totale;Pagamento;Creato;Aggiornato");
        foreach (var p in projects)
        {
            var estimate = p.EstimatedCost ?? 0m;
            text.AppendLine(string.Join(";",
                Text(p.Title), Text(p.Client?.CompanyName), Labels.For(p.ProjectType), Labels.For(p.Status),
                p.EstimatedDays?.ToString(Italian), Number(estimate), Number(p.Discount), Number(p.FinalCost ?? estimate),
                Labels.For(p.PaymentMode),
                p.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy", Italian), p.UpdatedAt.ToLocalTime().ToString("dd/MM/yyyy", Italian)));
        }
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string Number(decimal value) => value.ToString("0.00", Italian);

    private static string Text(string? value)
    {
        value ??= string.Empty;
        // Excel would run a name starting with one of these as a formula.
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
