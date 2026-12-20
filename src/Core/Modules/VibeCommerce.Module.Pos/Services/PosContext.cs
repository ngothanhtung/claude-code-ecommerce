namespace VibeCommerce.Module.Pos.Services;

/// <summary>The paired device a POS request came from, with its register and warehouse.</summary>
public sealed record PosDeviceIdentity(long DeviceId, string DeviceName, long RegisterId, string RegisterCode, string RegisterName, long WarehouseId,
    Models.PosRegisterTemplate Template = Models.PosRegisterTemplate.Retail);

/// <summary>
/// The device of the current POS request (set by the POS host's device middleware before authentication). The register
/// of every POS command comes from here, never from data the client sends.
/// </summary>
public interface IPosContext
{
    /// <summary>Null outside the POS host, or before the middleware accepted the device.</summary>
    PosDeviceIdentity Device { get; }

    void SetDevice(PosDeviceIdentity device);
}

public sealed class PosContext : IPosContext
{
    public PosDeviceIdentity Device { get; private set; }

    public void SetDevice(PosDeviceIdentity device) => Device = device;
}
