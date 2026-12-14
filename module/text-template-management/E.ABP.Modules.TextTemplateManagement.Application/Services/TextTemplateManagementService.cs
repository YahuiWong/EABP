using System.Text.Json;
using System.Text.RegularExpressions;
using E.ABP.Modules.TextTemplateManagement.Application.Contracts.Dtos;
using E.ABP.Modules.TextTemplateManagement.Application.Contracts.IServices;
using E.ABP.Modules.TextTemplateManagement.Domain.Models;
using E.ABP.Modules.TextTemplateManagement.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.TextTemplateManagement.Application.Services;

public class TextTemplateManagementService : ApplicationService, ITextTemplateManagementService
{
    private const int MaxLayoutDepth = 8;

    private readonly ITextTemplateDefinitionStore _definitionStore;
    private readonly ITextTemplateContentStore _contentStore;

    public TextTemplateManagementService(
        ITextTemplateDefinitionStore definitionStore,
        ITextTemplateContentStore contentStore)
    {
        _definitionStore = definitionStore;
        _contentStore = contentStore;
    }

    [HttpGet]
    [Route("text-template-management/definitions")]
    public async Task<IReadOnlyList<TextTemplateDefinitionDto>> GetDefinitionsAsync([FromQuery] TextTemplateDefinitionQueryInput input)
    {
        var items = await _definitionStore.GetListAsync(input.Keyword);
        return items.Select(MapDefinition).ToList();
    }

    [HttpGet]
    [Route("text-template-management/definitions/{id}")]
    public async Task<TextTemplateDefinitionDto?> GetDefinitionAsync(Guid id)
    {
        var entity = await _definitionStore.FindByIdAsync(id);
        return entity is null ? null : MapDefinition(entity);
    }

    [HttpPost]
    [Route("text-template-management/definitions/upsert")]
    public async Task<TextTemplateDefinitionDto> UpsertDefinitionAsync([FromBody] UpsertTextTemplateDefinitionInput input)
    {
        ValidateDefinitionInput(input);

        var normalizedName = input.Name.Trim();
        var normalizedLayout = NormalizeOptional(input.Layout);
        if (!string.IsNullOrWhiteSpace(normalizedLayout))
        {
            if (normalizedName.Equals(normalizedLayout, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("Template layout cannot reference itself.");
            }

            var layoutDefinition = await _definitionStore.FindByNameAsync(normalizedLayout);
            if (layoutDefinition is null)
            {
                throw new UserFriendlyException($"Layout template not found: {normalizedLayout}");
            }

            if (!layoutDefinition.IsLayout)
            {
                throw new UserFriendlyException($"Template `{normalizedLayout}` is not a layout template.");
            }
        }

        var existingByName = await _definitionStore.FindByNameAsync(normalizedName);
        if (existingByName is not null && (!input.Id.HasValue || existingByName.Id != input.Id.Value))
        {
            throw new UserFriendlyException($"Template definition already exists: {input.Name}");
        }

        var entity = existingByName ?? new TextTemplateDefinition
        {
            Id = input.Id ?? Guid.NewGuid(),
            Name = normalizedName,
            CreationTime = DateTime.UtcNow
        };

        entity.DisplayName = input.DisplayName.Trim();
        entity.Description = NormalizeOptional(input.Description);
        entity.IsLayout = input.IsLayout;
        entity.Layout = normalizedLayout;
        entity.AllowedVariablesJson = SerializeStringList(input.AllowedVariables);
        entity.DefaultCultureName = string.IsNullOrWhiteSpace(input.DefaultCultureName) ? "zh-Hans" : input.DefaultCultureName.Trim();
        entity.LastModificationTime = DateTime.UtcNow;

        await _definitionStore.UpsertAsync(entity);
        return MapDefinition(entity);
    }

    [HttpDelete]
    [Route("text-template-management/definitions/{id}")]
    public async Task<bool> DeleteDefinitionAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new UserFriendlyException("Definition id cannot be empty.");
        }

        var definition = await _definitionStore.FindByIdAsync(id);
        if (definition is null)
        {
            return true;
        }

        await _definitionStore.DeleteAsync(id);
        await _contentStore.DeleteByTemplateAsync(definition.Name);
        return true;
    }

    [HttpGet]
    [Route("text-template-management/contents")]
    public async Task<IReadOnlyList<TextTemplateContentDto>> GetContentsAsync([FromQuery] TextTemplateContentQueryInput input)
    {
        var items = await _contentStore.GetListAsync(input.TemplateName);
        return items.Select(MapContent).ToList();
    }

    [HttpGet]
    [Route("text-template-management/contents/{id}")]
    public async Task<TextTemplateContentDto?> GetContentAsync(Guid id)
    {
        var entity = await _contentStore.FindByIdAsync(id);
        return entity is null ? null : MapContent(entity);
    }

    [HttpPost]
    [Route("text-template-management/contents/upsert")]
    public async Task<TextTemplateContentDto> UpsertContentAsync([FromBody] UpsertTextTemplateContentInput input)
    {
        ValidateContentInput(input);

        var definition = await _definitionStore.FindByNameAsync(input.TemplateName.Trim());
        if (definition is null)
        {
            throw new UserFriendlyException($"Template definition not found: {input.TemplateName}");
        }

        var existing = await _contentStore.FindByTemplateAndCultureAsync(input.TemplateName.Trim(), input.CultureName.Trim());
        var entity = existing ?? new TextTemplateContent
        {
            Id = input.Id ?? Guid.NewGuid(),
            TemplateName = input.TemplateName.Trim(),
            CultureName = input.CultureName.Trim(),
            CreationTime = DateTime.UtcNow
        };

        entity.Content = input.Content;
        entity.IsInlineLocalized = input.IsInlineLocalized;
        entity.LastModificationTime = DateTime.UtcNow;

        await _contentStore.UpsertAsync(entity);
        return MapContent(entity);
    }

    [HttpDelete]
    [Route("text-template-management/contents/{id}")]
    public async Task<bool> DeleteContentAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new UserFriendlyException("Content id cannot be empty.");
        }

        await _contentStore.DeleteAsync(id);
        return true;
    }

    [HttpPost]
    [Route("text-template-management/render")]
    public async Task<RenderedTextTemplateDto> RenderAsync([FromBody] RenderTextTemplateInput input)
    {
        if (string.IsNullOrWhiteSpace(input.TemplateName))
        {
            throw new UserFriendlyException("TemplateName cannot be empty.");
        }

        var definition = await _definitionStore.FindByNameAsync(input.TemplateName.Trim());
        if (definition is null)
        {
            throw new UserFriendlyException($"Template definition not found: {input.TemplateName}");
        }

        var requestedCulture = string.IsNullOrWhiteSpace(input.CultureName)
            ? definition.DefaultCultureName
            : input.CultureName.Trim();

        var model = input.Model is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(input.Model, StringComparer.OrdinalIgnoreCase);

        var resolved = await RenderDefinitionWithLayoutAsync(
            definition,
            requestedCulture,
            model,
            new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            0);

        return new RenderedTextTemplateDto
        {
            TemplateName = definition.Name,
            CultureName = resolved.CultureName,
            Content = resolved.Content,
            IsFallback = resolved.IsFallback
        };
    }

    private async Task<RenderResolution> RenderDefinitionWithLayoutAsync(
        TextTemplateDefinition definition,
        string requestedCulture,
        Dictionary<string, string> model,
        HashSet<string> visitingTemplates,
        int depth)
    {
        if (depth > MaxLayoutDepth)
        {
            throw new UserFriendlyException($"Template layout depth exceeds {MaxLayoutDepth}.");
        }

        if (!visitingTemplates.Add(definition.Name))
        {
            throw new UserFriendlyException($"Template layout cycle detected at `{definition.Name}`.");
        }

        try
        {
            var (body, cultureName, isFallback) = await RenderTemplateBodyAsync(definition, requestedCulture, model);
            if (string.IsNullOrWhiteSpace(definition.Layout))
            {
                return new RenderResolution(body, cultureName, isFallback);
            }

            var layoutDefinition = await _definitionStore.FindByNameAsync(definition.Layout.Trim());
            if (layoutDefinition is null)
            {
                throw new UserFriendlyException($"Layout template not found: {definition.Layout}");
            }

            if (!layoutDefinition.IsLayout)
            {
                throw new UserFriendlyException($"Template `{definition.Layout}` is not a layout template.");
            }

            var parentModel = new Dictionary<string, string>(model, StringComparer.OrdinalIgnoreCase)
            {
                ["content"] = body
            };

            var parentResolved = await RenderDefinitionWithLayoutAsync(
                layoutDefinition,
                requestedCulture,
                parentModel,
                visitingTemplates,
                depth + 1);

            return new RenderResolution(parentResolved.Content, parentResolved.CultureName, isFallback || parentResolved.IsFallback);
        }
        finally
        {
            visitingTemplates.Remove(definition.Name);
        }
    }

    private async Task<(string Body, string CultureName, bool IsFallback)> RenderTemplateBodyAsync(
        TextTemplateDefinition definition,
        string requestedCulture,
        Dictionary<string, string> model)
    {
        var content = await _contentStore.FindByTemplateAndCultureAsync(definition.Name, requestedCulture);
        var isFallback = false;

        if (content is null && !requestedCulture.Equals(definition.DefaultCultureName, StringComparison.OrdinalIgnoreCase))
        {
            content = await _contentStore.FindByTemplateAndCultureAsync(definition.Name, definition.DefaultCultureName);
            isFallback = content is not null;
        }

        if (content is null)
        {
            throw new UserFriendlyException($"Template content not found: {definition.Name}");
        }

        ValidateModelKeys(definition, model);
        var rendered = ApplyModel(content.Content, model);
        return (rendered, content.CultureName, isFallback);
    }

    private static void ValidateModelKeys(TextTemplateDefinition definition, Dictionary<string, string> model)
    {
        var allowedVariables = DeserializeStringList(definition.AllowedVariablesJson);
        if (allowedVariables.Count == 0)
        {
            return;
        }

        var allowedSet = new HashSet<string>(allowedVariables, StringComparer.OrdinalIgnoreCase);
        foreach (var key in model.Keys)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            if (key.Equals("content", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!allowedSet.Contains(key.Trim()))
            {
                throw new UserFriendlyException($"Template variable `{key}` is not allowed in `{definition.Name}`.");
            }
        }
    }

    private static string ApplyModel(string source, Dictionary<string, string>? model)
    {
        if (model is null || model.Count == 0)
        {
            return source;
        }

        var rendered = source;
        foreach (var pair in model)
        {
            var key = pair.Key?.Trim();
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            var replacement = pair.Value ?? string.Empty;
            rendered = Regex.Replace(
                rendered,
                $"\\{{\\{{\\s*{Regex.Escape(key)}\\s*\\}}\\}}",
                replacement,
                RegexOptions.CultureInvariant);
        }

        return rendered;
    }

    private static void ValidateDefinitionInput(UpsertTextTemplateDefinitionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new UserFriendlyException("Template name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.DisplayName))
        {
            throw new UserFriendlyException("Template display name cannot be empty.");
        }
    }

    private static void ValidateContentInput(UpsertTextTemplateContentInput input)
    {
        if (string.IsNullOrWhiteSpace(input.TemplateName))
        {
            throw new UserFriendlyException("TemplateName cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.CultureName))
        {
            throw new UserFriendlyException("CultureName cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Content))
        {
            throw new UserFriendlyException("Template content cannot be empty.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string? SerializeStringList(List<string>? values)
    {
        var normalized = values?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalized is null || normalized.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(normalized);
    }

    private static List<string> DeserializeStringList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static TextTemplateDefinitionDto MapDefinition(TextTemplateDefinition entity)
    {
        return new TextTemplateDefinitionDto
        {
            Id = entity.Id,
            Name = entity.Name,
            DisplayName = entity.DisplayName,
            Description = entity.Description,
            IsLayout = entity.IsLayout,
            Layout = entity.Layout,
            AllowedVariables = DeserializeStringList(entity.AllowedVariablesJson),
            DefaultCultureName = entity.DefaultCultureName,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static TextTemplateContentDto MapContent(TextTemplateContent entity)
    {
        return new TextTemplateContentDto
        {
            Id = entity.Id,
            TemplateName = entity.TemplateName,
            CultureName = entity.CultureName,
            Content = entity.Content,
            IsInlineLocalized = entity.IsInlineLocalized,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private sealed record RenderResolution(string Content, string CultureName, bool IsFallback);
}
