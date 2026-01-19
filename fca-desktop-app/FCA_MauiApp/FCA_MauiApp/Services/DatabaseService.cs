namespace FCA_MauiApp.Services;

public class DatabaseService
{
    public static string GetDatabasePath()
    {
        return Path.Combine(FileSystem.AppDataDirectory, "fca_app.db");
    }
}
