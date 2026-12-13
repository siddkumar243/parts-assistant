using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Parts.Core;

namespace PartsMcpServer.Tools;

/// <summary>
/// The tools the AI can call. IMPORTANT: the [Description] texts are the ONLY thing the
/// model sees about each tool - they are effectively a prompt. Write them carefully.
///
/// Design rules used here:
///  1. All tools are read-only (ReadOnly = true).
///  2. Return SMALL JSON (the model's context window is limited).
///  3. Return a helpful message instead of throwing when something is not found,
///     so the model can recover (e.g. try search_parts) instead of failing.
/// </summary>
[McpServerToolType]
public sealed class PartsTools(PartsRepository repo)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    [McpServerTool(Name = "search_parts", ReadOnly = true)]
    [Description("Searches the bill of materials by text. Matches part id, name, assembly, material or supplier (case-insensitive). " +
                 "Use this first when the user mentions a part by name or asks for parts from a supplier or material.")]
    public string SearchParts(
        [Description("Text to search for, e.g. 'bolt', 'ProtoLabs', 'aluminium', 'rotating head'.")] string query,
        [Description("Maximum results to return (1-25, default 10).")] int maxResults = 10)
    {
        maxResults = Math.Clamp(maxResults, 1, 25);
        var hits = repo.Search(query);
        return JsonSerializer.Serialize(new
        {
            totalMatches = hits.Count,
            results = hits.Take(maxResults).Select(p => new { p.Id, p.Name, p.Assembly, p.Supplier })
        }, Json);
    }

    [McpServerTool(Name = "get_part", ReadOnly = true)]
    [Description("Returns full details of ONE part: material, supplier, region, unit price, quantity, shipping, lead time, " +
                 "connected parts and linked tickets. Use when the user asks about a specific part.")]
    public string GetPart(
        [Description("Part id such as 'M004'. Use search_parts if you only know the name.")] string partId)
    {
        var part = repo.GetById(partId);
        return part is null
            ? $"No part with id '{partId}'. Call search_parts to find the correct id."
            : JsonSerializer.Serialize(part, Json);
    }

    [McpServerTool(Name = "get_price", ReadOnly = true)]
    [Description("Calculates the cost of a part: unit price x quantity + shipping. " +
                 "If quantity is omitted, the quantity stored in the BOM is used. Use for any price / cost / total question.")]
    public string GetPrice(
        [Description("Part id such as 'M004'.")] string partId,
        [Description("Optional quantity to price. Defaults to the BOM quantity.")] int? quantity = null)
    {
        var part = repo.GetById(partId);
        if (part is null) return $"No part with id '{partId}'. Call search_parts to find the correct id.";

        var qty = quantity ?? part.Quantity;
        if (qty <= 0) return "Quantity must be greater than zero.";

        // Do the arithmetic in code, not in the LLM - models are unreliable at math.
        var subtotal = part.UnitPrice * qty;
        return JsonSerializer.Serialize(new
        {
            part.Id,
            part.Name,
            part.Supplier,
            part.Currency,
            unitPrice = part.UnitPrice,
            quantity = qty,
            subtotal,
            shipping = new { part.ShippingCarrier, cost = part.ShippingCost },
            total = subtotal + part.ShippingCost
        }, Json);
    }

    [McpServerTool(Name = "list_assembly", ReadOnly = true)]
    [Description("Lists all parts that belong to an assembly, with a total BOM cost (without shipping). " +
                 "Call with an empty string to list the names of all assemblies.")]
    public string ListAssembly(
        [Description("Assembly name or part of it, e.g. 'Rotating head assembly', 'Drive'. Empty = list assembly names.")] string assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
            return JsonSerializer.Serialize(new { assemblies = repo.GetAssemblies() }, Json);

        var parts = repo.GetByAssembly(assemblyName);
        if (parts.Count == 0)
            return $"No assembly matching '{assemblyName}'. Available: {string.Join(", ", repo.GetAssemblies())}";

        return JsonSerializer.Serialize(new
        {
            assembly = parts[0].Assembly,
            partCount = parts.Count,
            totalPartsCost = parts.Sum(p => p.UnitPrice * p.Quantity),
            parts = parts.Select(p => new { p.Id, p.Name, p.Quantity, p.UnitPrice })
        }, Json);
    }

    [McpServerTool(Name = "get_connected_parts", ReadOnly = true)]
    [Description("Returns the parts that are physically connected to a given part (neighbours in the assembly).")]
    public string GetConnectedParts(
        [Description("Part id such as 'M004'.")] string partId)
    {
        var part = repo.GetById(partId);
        if (part is null) return $"No part with id '{partId}'. Call search_parts to find the correct id.";

        var connected = part.ConnectedTo
            .Select(repo.GetById)
            .Where(p => p is not null)
            .Select(p => new { p!.Id, p.Name, p.Assembly });

        return JsonSerializer.Serialize(new { part = part.Name, connected }, Json);
    }
}
