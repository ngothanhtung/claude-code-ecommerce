using System.Threading;
using System.Threading.Tasks;

namespace VibeCommerce.Module.Core.Services;

/// <summary>Renders an HTML document (a template's output) to PDF.</summary>
public interface IPdfConverter
{
    Task<byte[]> ConvertAsync(string html, CancellationToken cancellationToken = default);
}
