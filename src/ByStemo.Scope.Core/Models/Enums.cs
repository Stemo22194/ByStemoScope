namespace ByStemo.Scope.Core.Models;

public enum ProjectType
{
    Vetrina,
    ECommerce,
    Gestionale,
    AppMobile,
    IntegrazioneApi,
    Custom
}

public enum ProjectStatus
{
    Draft,
    Proposed,
    Accepted,
    Rejected,
    InProgress,
    Completed
}

public enum FeaturePriority
{
    Must,
    Should,
    Could,
    Wont
}

public enum FeatureCategory
{
    Frontend,
    Backend,
    Integrazione,
    Design,
    Contenuti,
    Seo,
    Hosting,
    Altro
}

public enum QuoteStatus
{
    Draft,
    Sent,
    Opened,
    Accepted,
    Rejected
}

public enum PaymentMode
{
    Upfront,
    Milestone,
    Installments
}

public enum UserRole
{
    Junior,
    Senior,
    Admin
}