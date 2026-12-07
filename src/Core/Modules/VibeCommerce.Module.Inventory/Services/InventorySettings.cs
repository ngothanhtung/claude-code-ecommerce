using System.Collections.Generic;
using Microsoft.Extensions.Configuration;

namespace VibeCommerce.Module.Inventory.Services;

/// <summary>Inventory settings (app settings "Inventory.*", edited in the back office).</summary>
public sealed class InventorySettings
{
    public const string Prefix = "Inventory.";

    /// <summary>Stock documents and counts must be approved by someone other than the person who created them.</summary>
    public bool RequireSeparateApprover { get; set; }

    /// <summary>Address of the daily inventory alert (low stock, ledger mismatches, orders short of stock); empty = no email.</summary>
    public string AlertEmail { get; set; }

    public static InventorySettings Read(IConfiguration configuration) => new()
    {
        RequireSeparateApprover = configuration.GetValue(Prefix + nameof(RequireSeparateApprover), false),
        AlertEmail = configuration[Prefix + nameof(AlertEmail)] ?? ""
    };

    public IReadOnlyDictionary<string, string> ToAppSettings() => new Dictionary<string, string>
    {
        [Prefix + nameof(RequireSeparateApprover)] = RequireSeparateApprover ? "true" : "false",
        [Prefix + nameof(AlertEmail)] = AlertEmail?.Trim() ?? ""
    };
}
