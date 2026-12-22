using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using Dapper;
using Microsoft.Data.Sqlite;

namespace ByStemo.Scope.Data;

public class FeatureSeeder
{
    private readonly DatabaseInitializer _db;

    public FeatureSeeder(DatabaseInitializer db) => _db = db;

    public async Task SeedAsync()
    {
        using var conn = _db.CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Features");
        if (count > 0) return;

        var features = new List<Feature>
        {
            // Sito vetrina
            new() { Name = "Design custom (homepage + template)", Category = FeatureCategory.Design, ProjectType = ProjectType.Vetrina, EstimatedDays = 3, IsMandatory = true, SortOrder = 1 },
            new() { Name = "Responsive mobile", Category = FeatureCategory.Frontend, ProjectType = ProjectType.Vetrina, EstimatedDays = 1, IsMandatory = true, SortOrder = 2 },
            new() { Name = "CMS (gestione contenuti)", Category = FeatureCategory.Backend, ProjectType = ProjectType.Vetrina, EstimatedDays = 2, IsMandatory = true, SortOrder = 3 },
            new() { Name = "Form contatto", Category = FeatureCategory.Frontend, ProjectType = ProjectType.Vetrina, EstimatedDays = 0.5, IsMandatory = true, SortOrder = 4 },
            new() { Name = "SEO base (meta, sitemap, robots)", Category = FeatureCategory.Seo, ProjectType = ProjectType.Vetrina, EstimatedDays = 1, IsMandatory = true, SortOrder = 5 },
            new() { Name = "Blog", Category = FeatureCategory.Frontend, ProjectType = ProjectType.Vetrina, EstimatedDays = 2, SortOrder = 6 },
            new() { Name = "Multilingua", Category = FeatureCategory.Frontend, ProjectType = ProjectType.Vetrina, EstimatedDays = 2, SortOrder = 7 },
            new() { Name = "Area riservata", Category = FeatureCategory.Backend, ProjectType = ProjectType.Vetrina, EstimatedDays = 3, SortOrder = 8 },
            new() { Name = "Analytics (GA4)", Category = FeatureCategory.Integrazione, ProjectType = ProjectType.Vetrina, EstimatedDays = 0.5, SortOrder = 9 },

            // E-commerce
            new() { Name = "Catalogo prodotti + varianti", Category = FeatureCategory.Backend, ProjectType = ProjectType.ECommerce, EstimatedDays = 4, IsMandatory = true, SortOrder = 1 },
            new() { Name = "Carrello + checkout", Category = FeatureCategory.Frontend, ProjectType = ProjectType.ECommerce, EstimatedDays = 3, IsMandatory = true, SortOrder = 2 },
            new() { Name = "Pagamento (Stripe/PayPal)", Category = FeatureCategory.Integrazione, ProjectType = ProjectType.ECommerce, EstimatedDays = 2, IsMandatory = true, SortOrder = 3 },
            new() { Name = "Gestione ordini (admin)", Category = FeatureCategory.Backend, ProjectType = ProjectType.ECommerce, EstimatedDays = 3, IsMandatory = true, SortOrder = 4 },
            new() { Name = "Spedizioni", Category = FeatureCategory.Integrazione, ProjectType = ProjectType.ECommerce, EstimatedDays = 2, SortOrder = 5 },
            new() { Name = "Recensioni prodotti", Category = FeatureCategory.Frontend, ProjectType = ProjectType.ECommerce, EstimatedDays = 1, SortOrder = 6 },
            new() { Name = "Wishlist", Category = FeatureCategory.Frontend, ProjectType = ProjectType.ECommerce, EstimatedDays = 1, SortOrder = 7 },
            new() { Name = "Coupon/sconti", Category = FeatureCategory.Backend, ProjectType = ProjectType.ECommerce, EstimatedDays = 1.5, SortOrder = 8 },
            new() { Name = "Multilingua", Category = FeatureCategory.Frontend, ProjectType = ProjectType.ECommerce, EstimatedDays = 2, SortOrder = 9 },

            // Gestionale
            new() { Name = "Autenticazione + ruoli", Category = FeatureCategory.Backend, ProjectType = ProjectType.Gestionale, EstimatedDays = 2, IsMandatory = true, SortOrder = 1 },
            new() { Name = "CRUD entità principali", Category = FeatureCategory.Backend, ProjectType = ProjectType.Gestionale, EstimatedDays = 5, IsMandatory = true, SortOrder = 2 },
            new() { Name = "Dashboard con KPI", Category = FeatureCategory.Frontend, ProjectType = ProjectType.Gestionale, EstimatedDays = 3, IsMandatory = true, SortOrder = 3 },
            new() { Name = "Export (PDF/Excel)", Category = FeatureCategory.Backend, ProjectType = ProjectType.Gestionale, EstimatedDays = 1.5, SortOrder = 4 },
            new() { Name = "Notifiche (email/push)", Category = FeatureCategory.Integrazione, ProjectType = ProjectType.Gestionale, EstimatedDays = 2, SortOrder = 5 },
            new() { Name = "API REST", Category = FeatureCategory.Backend, ProjectType = ProjectType.Gestionale, EstimatedDays = 3, SortOrder = 6 },
            new() { Name = "Integrazione ERP/CRM", Category = FeatureCategory.Integrazione, ProjectType = ProjectType.Gestionale, EstimatedDays = 5, SortOrder = 7 },

            // App mobile
            new() { Name = "Setup progetto + navigation", Category = FeatureCategory.Frontend, ProjectType = ProjectType.AppMobile, EstimatedDays = 3, IsMandatory = true, SortOrder = 1 },
            new() { Name = "Autenticazione", Category = FeatureCategory.Backend, ProjectType = ProjectType.AppMobile, EstimatedDays = 2, IsMandatory = true, SortOrder = 2 },
            new() { Name = "Schermate principali", Category = FeatureCategory.Frontend, ProjectType = ProjectType.AppMobile, EstimatedDays = 5, IsMandatory = true, SortOrder = 3 },
            new() { Name = "Push notifications", Category = FeatureCategory.Integrazione, ProjectType = ProjectType.AppMobile, EstimatedDays = 2, SortOrder = 4 },
            new() { Name = "Offline mode", Category = FeatureCategory.Frontend, ProjectType = ProjectType.AppMobile, EstimatedDays = 3, SortOrder = 5 },
            new() { Name = "Store publishing", Category = FeatureCategory.Altro, ProjectType = ProjectType.AppMobile, EstimatedDays = 2, IsMandatory = true, SortOrder = 6 },

            // Integrazione API
            new() { Name = "Analisi API esistente", Category = FeatureCategory.Altro, ProjectType = ProjectType.IntegrazioneApi, EstimatedDays = 1, IsMandatory = true, SortOrder = 1 },
            new() { Name = "Middleware / adapter", Category = FeatureCategory.Backend, ProjectType = ProjectType.IntegrazioneApi, EstimatedDays = 3, IsMandatory = true, SortOrder = 2 },
            new() { Name = "Gestione errori + retry", Category = FeatureCategory.Backend, ProjectType = ProjectType.IntegrazioneApi, EstimatedDays = 1.5, IsMandatory = true, SortOrder = 3 },
            new() { Name = "Logging + monitoring", Category = FeatureCategory.Backend, ProjectType = ProjectType.IntegrazioneApi, EstimatedDays = 1, SortOrder = 4 },
            new() { Name = "Documentazione", Category = FeatureCategory.Altro, ProjectType = ProjectType.IntegrazioneApi, EstimatedDays = 1, SortOrder = 5 }
        };

        var repo = new FeatureRepository(_db);
        foreach (var f in features)
            await repo.InsertAsync(f);
    }
}