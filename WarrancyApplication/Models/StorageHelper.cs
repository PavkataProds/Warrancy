using System.Text.Json;
using WarrancyApplication.Models.Types;

public static class StorageHelper
{
    private static readonly string fileName = "warranties.json";
    private static string FilePath =>
        Path.Combine(FileSystem.AppDataDirectory, fileName);

    public static async Task SaveAsync(List<Warranty> warranties)
    {
        var json = JsonSerializer.Serialize(warranties);
        await File.WriteAllTextAsync(FilePath, json);
    }

    public static async Task<List<Warranty>> LoadAsync()
    {
        if (!File.Exists(FilePath))
            return new List<Warranty>();

        var json = await File.ReadAllTextAsync(FilePath);
        return JsonSerializer.Deserialize<List<Warranty>>(json) ?? new List<Warranty>();
    }
}
