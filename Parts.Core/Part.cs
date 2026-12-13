namespace Parts.Core;

/// <summary>One row of the bill of materials (BOM).</summary>
public sealed record Part(
    string Id,
    string Name,
    string Assembly,
    string Material,
    string Supplier,
    string Region,
    decimal UnitPrice,
    int Quantity,
    string ShippingCarrier,
    decimal ShippingCost,
    string Currency,
    int LeadTimeDays,
    List<string> ConnectedTo,
    List<string> Tickets);
