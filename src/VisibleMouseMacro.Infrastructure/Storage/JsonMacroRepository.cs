using System.Text.Json;
using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.Infrastructure.Storage;

public sealed class JsonMacroRepository : IMacroRepository
{
    private readonly string _rootDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonMacroRepository(string? rootDirectory = null)
    {
        _rootDirectory = rootDirectory ?? Path.Combine(AppContext.BaseDirectory, "Macros");
        Directory.CreateDirectory(_rootDirectory);

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };
    }

    public async Task<IReadOnlyList<MouseMacro>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        var files = Directory.GetFiles(_rootDirectory, "*.json", SearchOption.TopDirectoryOnly);
        var macros = new List<MouseMacro>();

        foreach (var file in files)
        {
            await using var stream = File.OpenRead(file);
            var macro = await JsonSerializer.DeserializeAsync<MouseMacro>(stream, _jsonOptions, cancellationToken);
            if (macro is null)
            {
                continue;
            }

            macro.IsSaved = true;
            Reindex(macro);
            macros.Add(macro);
        }

        return macros.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task SaveAsync(MouseMacro macro, CancellationToken cancellationToken = default)
    {
        if (macro.Id == Guid.Empty)
        {
            macro.Id = Guid.NewGuid();
        }

        Reindex(macro);
        macro.IsSaved = true;

        var filePath = GetFilePath(macro.Id);

        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, macro, _jsonOptions, cancellationToken);
    }

    public Task DeleteAsync(Guid macroId, CancellationToken cancellationToken = default)
    {
        var filePath = GetFilePath(macroId);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    public async Task DeleteUnsavedAsync(CancellationToken cancellationToken = default)
    {
        var macros = await LoadAllAsync(cancellationToken);
        foreach (var macro in macros.Where(m => !m.IsSaved))
        {
            var filePath = GetFilePath(macro.Id);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }

    private string GetFilePath(Guid macroId)
    {
        return Path.Combine(_rootDirectory, $"{macroId:N}.json");
    }

    private static void Reindex(MouseMacro macro)
    {
        var ordered = macro.Events.OrderBy(e => e.Order).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].Order = i + 1;
            if (ordered[i].DelayAfterMs < 0)
            {
                ordered[i].DelayAfterMs = 0;
            }
        }

        macro.Events = ordered;
    }
}
