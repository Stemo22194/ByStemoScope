using Microsoft.Data.Sqlite;

namespace ByStemo.Scope.Data;

public class DatabaseInitializer
{
    private readonly string _connectionString;

    public DatabaseInitializer(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }

    public void Initialize()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        var sql = @"
CREATE TABLE IF NOT EXISTS Clients (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CompanyName TEXT NOT NULL,
    ContactName TEXT,
    Email TEXT,
    Phone TEXT,
    Sector TEXT,
    WebsiteUrl TEXT,
    Notes TEXT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
);
CREATE TABLE IF NOT EXISTS Projects (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId INTEGER NOT NULL REFERENCES Clients(Id),
    Title TEXT NOT NULL,
    ProjectType TEXT NOT NULL,
    Status TEXT NOT NULL DEFAULT 'draft',
    BudgetIndicative REAL,
    EstimatedDays INTEGER,
    EstimatedCost REAL,
    FinalCost REAL,
    Discount REAL DEFAULT 0,
    PaymentMode TEXT,
    Notes TEXT,
    TranscriptPath TEXT,
    AudioPath TEXT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
);
CREATE TABLE IF NOT EXISTS Features (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Description TEXT,
    Category TEXT NOT NULL,
    ProjectType TEXT,
    EstimatedDays REAL NOT NULL DEFAULT 1,
    BasePrice REAL,
    IsMandatory INTEGER DEFAULT 0,
    SortOrder INTEGER DEFAULT 0,
    IsActive INTEGER DEFAULT 1,
    ProjectId INTEGER REFERENCES Projects(Id) ON DELETE CASCADE,
    IsCustom INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS ProjectFeatures (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    FeatureId INTEGER NOT NULL REFERENCES Features(Id),
    Priority TEXT NOT NULL DEFAULT 'should',
    CustomDays REAL,
    CustomPrice REAL,
    Notes TEXT,
    UNIQUE(ProjectId, FeatureId)
);
CREATE TABLE IF NOT EXISTS ProjectConstraints (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    ConstraintKey TEXT NOT NULL,
    IsIncluded INTEGER DEFAULT 0,
    Notes TEXT,
    UNIQUE(ProjectId, ConstraintKey)
);
CREATE TABLE IF NOT EXISTS ProjectPages (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    Name TEXT NOT NULL,
    Notes TEXT,
    ToClarify INTEGER NOT NULL DEFAULT 0,
    FeatureIds TEXT NOT NULL DEFAULT '[]',
    SortOrder INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS ProjectNotes (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    Text TEXT NOT NULL,
    Kind TEXT NOT NULL,
    CreatedAt TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS ProjectAnswers (
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    QuestionKey TEXT NOT NULL,
    Answer TEXT NOT NULL,
    PRIMARY KEY (ProjectId, QuestionKey)
);
CREATE TABLE IF NOT EXISTS Scenarios (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    Name TEXT NOT NULL,
    FeatureIds TEXT NOT NULL,
    EstimatedDays INTEGER,
    EstimatedCost REAL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))
);
CREATE TABLE IF NOT EXISTS Quotes (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    Version INTEGER NOT NULL DEFAULT 1,
    TotalDays INTEGER,
    TotalCost REAL,
    Discount REAL DEFAULT 0,
    FinalCost REAL,
    Status TEXT NOT NULL DEFAULT 'draft',
    PdfPath TEXT,
    SentAt TEXT,
    OpenedAt TEXT,
    RespondedAt TEXT,
    Notes TEXT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))
);
CREATE TABLE IF NOT EXISTS SentimentLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    SegmentIndex INTEGER NOT NULL,
    Text TEXT NOT NULL,
    Score REAL NOT NULL,
    Timestamp TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Settings (
    Key TEXT PRIMARY KEY,
    Value TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
);
CREATE INDEX IF NOT EXISTS idx_projects_client ON Projects(ClientId);
CREATE INDEX IF NOT EXISTS idx_projectfeatures_project ON ProjectFeatures(ProjectId);
CREATE INDEX IF NOT EXISTS idx_projectpages_project ON ProjectPages(ProjectId);
CREATE INDEX IF NOT EXISTS idx_projectnotes_project ON ProjectNotes(ProjectId);
CREATE INDEX IF NOT EXISTS idx_quotes_project ON Quotes(ProjectId);
CREATE INDEX IF NOT EXISTS idx_sentiment_project ON SentimentLogs(ProjectId);
";

        using var cmd = new SqliteCommand(sql, conn);
        cmd.ExecuteNonQuery();

        AddMissingColumns(conn);
    }

    // Databases created by earlier versions lack these columns.
    private static void AddMissingColumns(SqliteConnection conn)
    {
        HashSet<string> ColumnsOf(string table)
        {
            var names = new HashSet<string>();
            using var info = new SqliteCommand($"SELECT name FROM pragma_table_info('{table}')", conn);
            using var reader = info.ExecuteReader();
            while (reader.Read())
                names.Add(reader.GetString(0));
            return names;
        }

        var columns = ColumnsOf("Features");

        var missing = new List<string>();
        if (!columns.Contains("ProjectId"))
            missing.Add("ALTER TABLE Features ADD COLUMN ProjectId INTEGER REFERENCES Projects(Id) ON DELETE CASCADE;");
        if (!columns.Contains("IsCustom"))
            missing.Add("ALTER TABLE Features ADD COLUMN IsCustom INTEGER NOT NULL DEFAULT 0;");
        // Until then every stored document was a brief.
        if (!ColumnsOf("Quotes").Contains("Kind"))
            missing.Add("ALTER TABLE Quotes ADD COLUMN Kind TEXT NOT NULL DEFAULT 'Brief';");
        if (!ColumnsOf("Quotes").Contains("SentTo"))
            missing.Add("ALTER TABLE Quotes ADD COLUMN SentTo TEXT;");
        if (missing.Count == 0)
            return;

        // Keep a copy of the database as it was before changing its structure.
        var backup = Path.ChangeExtension(conn.DataSource, null) + $".backup-{DateTime.Now:yyyyMMdd-HHmmss}.db";
        using (var copy = new SqliteConnection($"Data Source={backup};Pooling=False"))
        {
            copy.Open();
            conn.BackupDatabase(copy);
        }

        using var transaction = conn.BeginTransaction();
        using var alter = new SqliteCommand(string.Join(Environment.NewLine, missing), conn, transaction);
        alter.ExecuteNonQuery();
        transaction.Commit();
    }

    public SqliteConnection CreateConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }
}