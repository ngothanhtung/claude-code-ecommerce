namespace VibeCommerce.Module.Pos.Models;

/// <summary>The kind of selling a register does; the app picks its screen from it.</summary>
public enum PosRegisterTemplate
{
    /// <summary>Shop counter: scan, pay, next customer.</summary>
    Retail = 1,

    /// <summary>Restaurant / café: tables, orders kept open until paid, kitchen tickets, service charge.</summary>
    Restaurant = 2
}
