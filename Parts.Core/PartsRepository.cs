using System.Text.Json;

namespace Parts.Core;

/// <summary>
/// Read-only repository over parts.json. Swap this class for an EF Core / SQLite
/// implementation later (stretch goal) without touching the MCP tools or the API.
/// </summary>
public sealed class PartsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly IReadOnlyList<Part> _parts;

    public PartsRepository(string jsonPath)
    {
        if (!File.Exists(jsonPath))
            throw new FileNotFoundException($"Parts data file not found: {jsonPath}", jsonPath);

        _parts = JsonSerializer.Deserialize<List<Part>>(File.ReadAllText(jsonPath), JsonOptions)
                 ?? throw new InvalidDataException("parts.json is empty or invalid.");
    }

    public IReadOnlyList<Part> GetAll() => _parts;

    public Part? GetById(string id) =>
        _parts.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<Part> Search(string query) =>
        _parts.Where(p =>
                p.Id.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Assembly.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Material.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Supplier.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

    public IReadOnlyList<Part> GetByAssembly(string assembly) =>
        _parts.Where(p => p.Assembly.Contains(assembly, StringComparison.OrdinalIgnoreCase)).ToList();

    public IReadOnlyList<string> GetAssemblies() =>
        _parts.Select(p => p.Assembly).Distinct().OrderBy(a => a).ToList();
}
