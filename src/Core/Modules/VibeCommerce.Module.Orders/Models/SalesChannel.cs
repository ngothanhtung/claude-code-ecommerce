namespace VibeCommerce.Module.Orders.Models;

/// <summary>Where an order was placed.</summary>
public enum SalesChannel
{
    /// <summary>Storefronts (theme shop, headless API) and orders staff create in the back office.</summary>
    Online = 1,

    /// <summary>Sold at a cash register (POS).</summary>
    Pos = 2
}
