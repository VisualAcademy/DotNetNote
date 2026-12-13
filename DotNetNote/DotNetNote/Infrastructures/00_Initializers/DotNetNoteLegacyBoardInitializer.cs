using System.Text.RegularExpressions;

namespace Azunt.Web.Infrastructures.Initializers;

/// <summary>Ensures the original MVC board schema for local development only.</summary>
internal static class DotNetNoteLegacyBoardInitializer
{
    private static readonly (string Name, string Script)[] Procedures =
    {
        ("WriteNote", "DNN_WriteNote"),
        ("ListNotes", "DNN_ListNotes"),
        ("ViewNote", "DNN_ViewNote"),
        ("ModifyNote", "DNN_ModifyNote"),
        ("ReplyNote", "DNN_ReplyNote"),
        ("DeleteNote", "DNN_DeleteNote"),
        ("GetCountNotes", "DNN_GetCountNotes"),
        ("SearchNoteCount", "DNN_SearchNoteCount"),
        ("SearchNotes", "DNN_SearchNotes"),
        ("AnswersList", "NotesList"),
        ("NotesSearchList", "NotesSearchList")
    };

    internal static void Initialize(IServiceProvider services)
    {
        var config = services.GetRequiredService<IConfiguration>();
        var environment = services.GetRequiredService<IHostEnvironment>();
        if (!environment.IsDevelopment() ||
            !config.GetValue<bool>("Database:InitializeOnStartup"))
            return;

        var connectionString = config.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        var cs = new SqlConnectionStringBuilder(connectionString);
        if (!cs.DataSource.StartsWith(@"(localdb)\", StringComparison.OrdinalIgnoreCase))
            return;

        // Do not create legacy objects in a database configured to share dbo.Notes.
        if (!string.Equals(config["Azunt:NoteManagement:TableName"],
            "BlazorNotes", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Set Azunt:NoteManagement:TableName to BlazorNotes before initializing the legacy board.");

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        EnsureObject(connection, transaction, "Notes", "U", "Notes");
        EnsureObject(connection, transaction, "NoteComments", "U", "NoteComments");

        // Existing tables are never dropped, renamed, or altered. Check the legacy
        // columns before adding procedures; a conflicting older schema needs review.
        Execute(connection, transaction, """
            SELECT TOP (0) Id, Name, Email, Title, Content, Password, Encoding,
                PostDate, PostIp, ModifyDate, ModifyIp, Homepage, Category,
                ReadCount, CommentCount, FileName, FileSize, DownCount,
                Ref, Step, RefOrder, AnswerNum, ParentNum
            FROM dbo.Notes;
            SELECT TOP (0) Id, BoardId, Name, Opinion, PostDate, Password
            FROM dbo.NoteComments;
            """);

        foreach (var (name, script) in Procedures)
            EnsureObject(connection, transaction, name, "P", script);

        transaction.Commit();
        services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(DotNetNoteLegacyBoardInitializer))
            .LogInformation("LocalDB legacy board schema checked. Existing rows and objects were preserved.");
    }

    private static void EnsureObject(SqlConnection connection, SqlTransaction transaction,
        string name, string type, string script)
    {
        using var check = new SqlCommand("SELECT OBJECT_ID(@name, @type);", connection, transaction);
        check.Parameters.AddWithValue("@name", "dbo." + name);
        check.Parameters.AddWithValue("@type", type);
        if (check.ExecuteScalar() is not DBNull and not null)
            return;

        var resourceName = $"DotNetNote.LegacyBoard.{script}.sql";
        using var stream = typeof(DotNetNoteLegacyBoardInitializer).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing SQL resource: {resourceName}");
        using var reader = new StreamReader(stream);
        foreach (var batch in Regex.Split(reader.ReadToEnd(), @"^\s*GO\s*$",
            RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(batch))
                Execute(connection, transaction, batch);
        }
    }

    private static void Execute(SqlConnection connection, SqlTransaction transaction, string sql)
    {
        using var command = new SqlCommand(sql, connection, transaction);
        command.ExecuteNonQuery();
    }
}
