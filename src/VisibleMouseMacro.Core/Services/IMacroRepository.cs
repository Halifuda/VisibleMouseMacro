using VisibleMouseMacro.Core.Models;

namespace VisibleMouseMacro.Core.Services;

public interface IMacroRepository
{
    Task<IReadOnlyList<MouseMacro>> LoadAllAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(MouseMacro macro, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid macroId, CancellationToken cancellationToken = default);

    Task DeleteUnsavedAsync(CancellationToken cancellationToken = default);
}
