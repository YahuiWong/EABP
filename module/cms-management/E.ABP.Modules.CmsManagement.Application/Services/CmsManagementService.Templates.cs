using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Domain.Shared.Caches;
using E.ABP.Modules.CmsManagement.Domain.Shared.Cms;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.CmsManagement.Application.Services;

public partial class CmsManagementService
{
    private static readonly IReadOnlyDictionary<string, string[]> DatasetAllowedFields = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        [CmsDatasetSourceTypes.Page] = ["id", "title", "slug", "categoryId", "categoryName", "excerpt", "status", "isPublished", "publishedTime", "creationTime"],
        [CmsDatasetSourceTypes.BlogPost] = ["id", "blogId", "blogName", "title", "slug", "categoryId", "categoryName", "excerpt", "status", "isPublished", "publishedTime", "creationTime"],
        [CmsDatasetSourceTypes.Category] = ["id", "parentId", "name", "slug", "entityType", "sort", "isEnabled", "creationTime"],
        [CmsDatasetSourceTypes.Tag] = ["id", "name", "slug", "creationTime"],
        [CmsDatasetSourceTypes.Media] = ["id", "fileName", "blobName", "mimeType", "size", "creationTime"]
    };

    [HttpGet]
    [Route("cms-management/templates")]
    public async Task<PagedResultDto<CmsTemplateDto>> GetTemplateListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsTemplate>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Name.Contains(input.Keyword!) || x.Key.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsTemplateDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/templates/{id}")]
    public async Task<CmsTemplateDto?> GetTemplateAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsTemplate>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/templates")]
    public async Task<CmsTemplateDto> CreateTemplateAsync(CmsTemplateUpsertInput input)
    {
        await ValidateTemplateAsync(null, input);

        var entity = new CmsTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            Name = RequireText(input.Name, "模板名称"),
            Key = NormalizeTemplateKey(input.Key),
            TemplateType = NormalizeTemplateType(input.TemplateType),
            Engine = NormalizeEngine(input.Engine),
            Content = RequireText(input.Content, "模板内容"),
            Description = NormalizeNullable(input.Description),
            LayoutKey = NormalizeOptionalTemplateKey(input.LayoutKey),
            CacheSeconds = NormalizeCacheSeconds(input.CacheSeconds),
            IsEnabled = input.IsEnabled,
            IsDefault = input.IsDefault,
            SampleModelJson = NormalizeNullable(input.SampleModelJson),
            DatasetKeysJson = SerializeStringList(input.DatasetKeys),
            AllowedVariablesJson = SerializeStringList(input.AllowedVariables),
            CreationTime = DateTime.UtcNow
        };

        await ResetDefaultTemplateAsync(entity.TemplateType, entity.Id, entity.IsDefault);
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        await InvalidateTemplateCacheAsync(entity.Key);
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/templates/{id}")]
    public async Task<CmsTemplateDto> UpdateTemplateAsync(Guid id, CmsTemplateUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsTemplate>(id);
        var originalKey = entity.Key;
        await ValidateTemplateAsync(id, input);

        entity.Name = RequireText(input.Name, "模板名称");
        entity.Key = NormalizeTemplateKey(input.Key);
        entity.TemplateType = NormalizeTemplateType(input.TemplateType);
        entity.Engine = NormalizeEngine(input.Engine);
        entity.Content = RequireText(input.Content, "模板内容");
        entity.Description = NormalizeNullable(input.Description);
        entity.LayoutKey = NormalizeOptionalTemplateKey(input.LayoutKey);
        entity.CacheSeconds = NormalizeCacheSeconds(input.CacheSeconds);
        entity.IsEnabled = input.IsEnabled;
        entity.IsDefault = input.IsDefault;
        entity.SampleModelJson = NormalizeNullable(input.SampleModelJson);
        entity.DatasetKeysJson = SerializeStringList(input.DatasetKeys);
        entity.AllowedVariablesJson = SerializeStringList(input.AllowedVariables);
        entity.LastModificationTime = DateTime.UtcNow;

        await ResetDefaultTemplateAsync(entity.TemplateType, entity.Id, entity.IsDefault);
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        await InvalidateTemplateCacheAsync(originalKey);
        if (!string.Equals(originalKey, entity.Key, StringComparison.OrdinalIgnoreCase))
        {
            await InvalidateTemplateCacheAsync(entity.Key);
        }

        return MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/templates/{id}/render")]
    public async Task<CmsTemplateRenderResultDto> RenderTemplateAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsTemplate>(id);
        return await RenderTemplateWithModelAsync(entity, null);
    }

    [HttpDelete]
    [Route("cms-management/templates/{id}")]
    public async Task DeleteTemplateAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsTemplate>(id);
        var usedByChildren = await CurrentTenantQuery<CmsTemplate>().AnyAsync(x => x.LayoutKey == entity.Key && x.Id != id);
        if (usedByChildren)
        {
            throw new UserFriendlyException("当前模板仍被其他模板作为布局使用，无法删除。");
        }

        await DeleteEntityAsync<CmsTemplate>(id);
        await InvalidateTemplateCacheAsync(entity.Key);
    }

    [HttpGet]
    [Route("cms-management/datasets")]
    public async Task<PagedResultDto<CmsDatasetDto>> GetDatasetListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsDataset>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Name.Contains(input.Keyword!) || x.Key.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsDatasetDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/datasets/{id}")]
    public async Task<CmsDatasetDto?> GetDatasetAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsDataset>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/datasets")]
    public async Task<CmsDatasetDto> CreateDatasetAsync(CmsDatasetUpsertInput input)
    {
        await ValidateDatasetAsync(null, input);

        var entity = new CmsDataset
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            Name = RequireText(input.Name, "数据集名称"),
            Key = NormalizeDatasetKey(input.Key),
            SourceType = NormalizeDatasetSourceType(input.SourceType),
            Description = NormalizeNullable(input.Description),
            MaxResultCount = NormalizeDatasetMaxResultCount(input.MaxResultCount),
            IsEnabled = input.IsEnabled,
            FiltersJson = NormalizeOptionalJson(input.FiltersJson),
            FieldsJson = SerializeStringList(input.Fields),
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/datasets/{id}")]
    public async Task<CmsDatasetDto> UpdateDatasetAsync(Guid id, CmsDatasetUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsDataset>(id);
        await ValidateDatasetAsync(id, input);

        entity.Name = RequireText(input.Name, "数据集名称");
        entity.Key = NormalizeDatasetKey(input.Key);
        entity.SourceType = NormalizeDatasetSourceType(input.SourceType);
        entity.Description = NormalizeNullable(input.Description);
        entity.MaxResultCount = NormalizeDatasetMaxResultCount(input.MaxResultCount);
        entity.IsEnabled = input.IsEnabled;
        entity.FiltersJson = NormalizeOptionalJson(input.FiltersJson);
        entity.FieldsJson = SerializeStringList(input.Fields);
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/datasets/{id}/preview")]
    public async Task<CmsDatasetPreviewResultDto> PreviewDatasetAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsDataset>(id);
        return await ExecuteDatasetAsync(entity);
    }

    [HttpDelete]
    [Route("cms-management/datasets/{id}")]
    public async Task DeleteDatasetAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsDataset>(id);
        var referenced = await CurrentTenantQuery<CmsTemplate>().AnyAsync(x =>
            x.DatasetKeysJson != null && x.DatasetKeysJson.Contains(entity.Key));
        if (referenced)
        {
            throw new UserFriendlyException("当前数据集仍被模板引用，无法删除。");
        }

        await DeleteEntityAsync<CmsDataset>(id);
    }

    private async Task ValidateTemplateAsync(Guid? id, CmsTemplateUpsertInput input)
    {
        var normalizedName = RequireText(input.Name, "模板名称");
        var normalizedKey = NormalizeTemplateKey(input.Key);
        var normalizedType = NormalizeTemplateType(input.TemplateType);
        var normalizedLayoutKey = NormalizeOptionalTemplateKey(input.LayoutKey);
        var datasetKeys = NormalizeStringList(input.DatasetKeys);
        var allowedVariables = NormalizeStringList(input.AllowedVariables);

        var templateNameQuery = CurrentTenantQuery<CmsTemplate>().Where(x => x.Name == normalizedName);
        if (id.HasValue)
        {
            templateNameQuery = templateNameQuery.Where(x => x.Id != id.Value);
        }

        var duplicatedName = await templateNameQuery.AnyAsync();
        if (duplicatedName)
        {
            throw new UserFriendlyException("模板名称已存在。");
        }

        var templateKeyQuery = CurrentTenantQuery<CmsTemplate>().Where(x => x.Key == normalizedKey);
        if (id.HasValue)
        {
            templateKeyQuery = templateKeyQuery.Where(x => x.Id != id.Value);
        }

        var duplicatedKey = await templateKeyQuery.AnyAsync();
        if (duplicatedKey)
        {
            throw new UserFriendlyException("模板 Key 已存在。");
        }

        if (!string.IsNullOrWhiteSpace(normalizedLayoutKey))
        {
            if (string.Equals(normalizedLayoutKey, normalizedKey, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("模板不能将自己设置为布局模板。");
            }

            var layout = await FindTemplateByKeyAsync(normalizedLayoutKey);
            if (layout is null)
            {
                throw new UserFriendlyException("布局模板不存在。");
            }

            if (!string.Equals(layout.TemplateType, CmsTemplateTypes.Layout, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("布局引用必须指向 layout 类型模板。");
            }
        }

        foreach (var datasetKey in datasetKeys)
        {
            if (await FindDatasetByKeyAsync(datasetKey) is null)
            {
                throw new UserFriendlyException($"模板绑定的数据集不存在: {datasetKey}");
            }
        }

        if (!string.IsNullOrWhiteSpace(input.SampleModelJson))
        {
            _ = FlattenJsonDocument(input.SampleModelJson!);
        }

        _ = allowedVariables;
        _ = normalizedType;
        _ = NormalizeEngine(input.Engine);
        _ = NormalizeCacheSeconds(input.CacheSeconds);
        _ = RequireText(input.Content, "模板内容");
    }

    private async Task ValidateDatasetAsync(Guid? id, CmsDatasetUpsertInput input)
    {
        var normalizedName = RequireText(input.Name, "数据集名称");
        var normalizedKey = NormalizeDatasetKey(input.Key);
        var normalizedSourceType = NormalizeDatasetSourceType(input.SourceType);
        var normalizedFields = NormalizeFields(normalizedSourceType, input.Fields);
        _ = NormalizeDatasetMaxResultCount(input.MaxResultCount);

        var datasetNameQuery = CurrentTenantQuery<CmsDataset>().Where(x => x.Name == normalizedName);
        if (id.HasValue)
        {
            datasetNameQuery = datasetNameQuery.Where(x => x.Id != id.Value);
        }

        var duplicatedName = await datasetNameQuery.AnyAsync();
        if (duplicatedName)
        {
            throw new UserFriendlyException("数据集名称已存在。");
        }

        var datasetKeyQuery = CurrentTenantQuery<CmsDataset>().Where(x => x.Key == normalizedKey);
        if (id.HasValue)
        {
            datasetKeyQuery = datasetKeyQuery.Where(x => x.Id != id.Value);
        }

        var duplicatedKey = await datasetKeyQuery.AnyAsync();
        if (duplicatedKey)
        {
            throw new UserFriendlyException("数据集 Key 已存在。");
        }

        if (!string.IsNullOrWhiteSpace(input.FiltersJson))
        {
            _ = ParseJsonObject(input.FiltersJson!);
        }

        _ = normalizedFields;
    }

    private async Task ResetDefaultTemplateAsync(string templateType, Guid currentId, bool isDefault)
    {
        if (!isDefault)
        {
            return;
        }

        var items = await CurrentTenantQuery<CmsTemplate>()
            .Where(x => x.TemplateType == templateType && x.Id != currentId && x.IsDefault)
            .ToListAsync();
        if (items.Count == 0)
        {
            return;
        }

        foreach (var item in items)
        {
            item.IsDefault = false;
            item.LastModificationTime = DateTime.UtcNow;
        }

        await _dbContext.SqlSugarClient.Updateable(items).ExecuteCommandAsync();
    }

    private async Task<CmsTemplate?> FindTemplateByKeyAsync(string key)
    {
        return await CurrentTenantQuery<CmsTemplate>().FirstAsync(x => x.Key == key);
    }

    private async Task<CmsDataset?> FindDatasetByKeyAsync(string key)
    {
        return await CurrentTenantQuery<CmsDataset>().FirstAsync(x => x.Key == key);
    }

    private async Task InvalidateTemplateCacheAsync(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        await _templateCache.RemoveAsync(new CmsTemplateCacheKey(_currentTenant.Id, key.Trim()));
    }

    private async Task<(CmsTemplateCacheItem Item, bool CacheHit)> ResolveTemplateCacheItemAsync(CmsTemplate entity)
    {
        var cacheKey = new CmsTemplateCacheKey(_currentTenant.Id, entity.Key);
        if (entity.CacheSeconds > 0)
        {
            var cached = await _templateCache.GetAsync(cacheKey);
            if (cached is not null)
            {
                return (cached, true);
            }
        }

        var item = MapToCacheItem(entity);
        if (entity.CacheSeconds > 0)
        {
            await _templateCache.SetAsync(
                cacheKey,
                item,
                new DistributedCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromSeconds(Math.Max(30, entity.CacheSeconds))
                });
        }

        return (item, false);
    }

    private async Task<CmsTemplateRenderResultDto> RenderTemplateWithModelAsync(CmsTemplate entity, IReadOnlyDictionary<string, string>? runtimeModel)
    {
        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedCache = false;
        var content = await RenderTemplateInternalAsync(
            entity,
            runtimeModel is null ? null : new Dictionary<string, string>(runtimeModel, StringComparer.OrdinalIgnoreCase),
            visiting,
            cacheHit => usedCache |= cacheHit);

        return new CmsTemplateRenderResultDto
        {
            TemplateKey = entity.Key,
            Content = content,
            UsedCache = usedCache,
            DatasetKeys = DeserializeStringList(entity.DatasetKeysJson)
        };
    }

    private async Task<string> RenderTemplateInternalAsync(
        CmsTemplate entity,
        Dictionary<string, string>? parentModel,
        HashSet<string> visiting,
        Action<bool> cacheObserver)
    {
        var (cacheItem, cacheHit) = await ResolveTemplateCacheItemAsync(entity);
        cacheObserver(cacheHit);

        if (!visiting.Add(cacheItem.Key))
        {
            throw new UserFriendlyException($"模板布局循环引用: {cacheItem.Key}");
        }

        try
        {
            var mergedModel = new Dictionary<string, string>(ResolveTemplateModel(cacheItem), StringComparer.OrdinalIgnoreCase);
            if (parentModel is not null)
            {
                foreach (var pair in parentModel)
                {
                    mergedModel[pair.Key] = pair.Value;
                }
            }


            foreach (var datasetKey in cacheItem.DatasetKeys)
            {
                var dataset = await FindDatasetByKeyAsync(datasetKey);
                if (dataset is null)
                {
                    continue;
                }

                var preview = await ExecuteDatasetAsync(dataset);
                mergedModel[$"datasets.{datasetKey}.count"] = preview.TotalCount.ToString();
                mergedModel[$"datasets.{datasetKey}.json"] = JsonSerializer.Serialize(preview.Items);
                if (preview.Items.Count > 0)
                {
                    foreach (var pair in preview.Items[0])
                    {
                        mergedModel[$"datasets.{datasetKey}.first.{pair.Key}"] = pair.Value ?? string.Empty;
                    }
                }
            }

            var body = ApplyTemplateModel(cacheItem.Content, mergedModel);
            if (string.IsNullOrWhiteSpace(cacheItem.LayoutKey))
            {
                return body;
            }

            var layout = await FindTemplateByKeyAsync(cacheItem.LayoutKey!);
            if (layout is null)
            {
                throw new UserFriendlyException($"布局模板不存在: {cacheItem.LayoutKey}");
            }

            mergedModel["content"] = body;
            return await RenderTemplateInternalAsync(layout, mergedModel, visiting, cacheObserver);
        }
        finally
        {
            visiting.Remove(cacheItem.Key);
        }
    }

    private async Task<CmsDatasetPreviewResultDto> ExecuteDatasetAsync(CmsDataset entity)
    {
        var sourceType = NormalizeDatasetSourceType(entity.SourceType);
        var filters = ParseJsonObject(entity.FiltersJson);
        var fields = NormalizeFields(sourceType, DeserializeStringList(entity.FieldsJson));
        var limit = NormalizeDatasetMaxResultCount(entity.MaxResultCount);

        return sourceType switch
        {
            CmsDatasetSourceTypes.Page => await BuildPageDatasetAsync(entity.Key, filters, fields, limit),
            CmsDatasetSourceTypes.BlogPost => await BuildBlogPostDatasetAsync(entity.Key, filters, fields, limit),
            CmsDatasetSourceTypes.Category => BuildSimpleDatasetAsync(entity.Key, sourceType, await BuildCategoryItemsAsync(filters, limit), fields),
            CmsDatasetSourceTypes.Tag => BuildSimpleDatasetAsync(entity.Key, sourceType, await BuildTagItemsAsync(filters, limit), fields),
            CmsDatasetSourceTypes.Media => BuildSimpleDatasetAsync(entity.Key, sourceType, await BuildMediaItemsAsync(filters, limit), fields),
            _ => throw new UserFriendlyException("不支持的数据集来源类型。")
        };
    }

    private async Task<CmsDatasetPreviewResultDto> BuildPageDatasetAsync(
        string datasetKey,
        IReadOnlyDictionary<string, string> filters,
        IReadOnlyCollection<string> fields,
        int limit)
    {
        var query = CurrentTenantQuery<CmsPage>()
            .WhereIF(filters.TryGetValue("keyword", out var keyword), x => x.Title.Contains(keyword) || x.Slug.Contains(keyword));

        if (filters.TryGetValue("status", out var statusText) && int.TryParse(statusText, out var statusValue))
        {
            query = query.Where(x => x.Status == (Domain.Shared.Enums.CmsPublishStatus)statusValue);
        }

        if (filters.TryGetValue("categoryId", out var categoryIdText) && Guid.TryParse(categoryIdText, out var categoryId))
        {
            query = query.Where(x => x.CategoryId == categoryId);
        }

        if (filters.TryGetValue("isPublished", out var isPublishedText) && bool.TryParse(isPublishedText, out var isPublished))
        {
            query = query.Where(x => x.IsPublished == isPublished);
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.CreationTime).Take(limit).ToListAsync();
        var rows = await BuildPageDtosAsync(items);
        return BuildDatasetResult(datasetKey, CmsDatasetSourceTypes.Page, total, rows, fields);
    }

    private async Task<CmsDatasetPreviewResultDto> BuildBlogPostDatasetAsync(
        string datasetKey,
        IReadOnlyDictionary<string, string> filters,
        IReadOnlyCollection<string> fields,
        int limit)
    {
        var query = CurrentTenantQuery<CmsBlogPost>()
            .WhereIF(filters.TryGetValue("keyword", out var keyword), x => x.Title.Contains(keyword) || x.Slug.Contains(keyword));

        if (filters.TryGetValue("status", out var statusText) && int.TryParse(statusText, out var statusValue))
        {
            query = query.Where(x => x.Status == (Domain.Shared.Enums.CmsPublishStatus)statusValue);
        }

        if (filters.TryGetValue("categoryId", out var categoryIdText) && Guid.TryParse(categoryIdText, out var categoryId))
        {
            query = query.Where(x => x.CategoryId == categoryId);
        }

        if (filters.TryGetValue("blogId", out var blogIdText) && Guid.TryParse(blogIdText, out var blogId))
        {
            query = query.Where(x => x.BlogId == blogId);
        }

        if (filters.TryGetValue("isPublished", out var isPublishedText) && bool.TryParse(isPublishedText, out var isPublished))
        {
            query = query.Where(x => x.IsPublished == isPublished);
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.CreationTime).Take(limit).ToListAsync();
        var rows = await BuildBlogPostDtosAsync(items);
        return BuildDatasetResult(datasetKey, CmsDatasetSourceTypes.BlogPost, total, rows, fields);
    }

    private async Task<IReadOnlyList<CmsCategoryDto>> BuildCategoryItemsAsync(IReadOnlyDictionary<string, string> filters, int limit)
    {
        var query = CurrentTenantQuery<CmsCategory>()
            .WhereIF(filters.TryGetValue("keyword", out var keyword), x => x.Name.Contains(keyword) || x.Slug.Contains(keyword))
            .WhereIF(filters.TryGetValue("entityType", out var entityType), x => x.EntityType == entityType);

        if (filters.TryGetValue("isEnabled", out var isEnabledText) && bool.TryParse(isEnabledText, out var isEnabled))
        {
            query = query.Where(x => x.IsEnabled == isEnabled);
        }

        var items = await query.OrderBy(x => x.Sort).Take(limit).ToListAsync();
        return items.Select(MapToDto).ToList();
    }

    private async Task<IReadOnlyList<CmsTagDto>> BuildTagItemsAsync(IReadOnlyDictionary<string, string> filters, int limit)
    {
        var query = CurrentTenantQuery<CmsTag>()
            .WhereIF(filters.TryGetValue("keyword", out var keyword), x => x.Name.Contains(keyword) || x.Slug.Contains(keyword));

        var items = await query.OrderByDescending(x => x.CreationTime).Take(limit).ToListAsync();
        return items.Select(MapToDto).ToList();
    }

    private async Task<IReadOnlyList<CmsMediaDescriptorDto>> BuildMediaItemsAsync(IReadOnlyDictionary<string, string> filters, int limit)
    {
        var query = CurrentTenantQuery<CmsMediaDescriptor>()
            .WhereIF(filters.TryGetValue("keyword", out var keyword), x => x.FileName.Contains(keyword) || x.BlobName.Contains(keyword));

        var items = await query.OrderByDescending(x => x.CreationTime).Take(limit).ToListAsync();
        return items.Select(MapToDto).ToList();
    }

    private static CmsDatasetPreviewResultDto BuildSimpleDatasetAsync<T>(string datasetKey, string sourceType, IReadOnlyList<T> rows, IReadOnlyCollection<string> fields)
    {
        return BuildDatasetResult(datasetKey, sourceType, rows.Count, rows, fields);
    }

    private static CmsDatasetPreviewResultDto BuildDatasetResult<T>(string datasetKey, string sourceType, int total, IReadOnlyList<T> rows, IReadOnlyCollection<string> fields)
    {
        var normalizedFields = fields.ToList();
        return new CmsDatasetPreviewResultDto
        {
            DatasetKey = datasetKey,
            SourceType = sourceType,
            TotalCount = total,
            Columns = normalizedFields,
            Items = rows.Select(row => normalizedFields.ToDictionary(field => field, field => ConvertPropertyToString(row, field), StringComparer.OrdinalIgnoreCase)).ToList()
        };
    }

    private static string? ConvertPropertyToString<T>(T row, string propertyName)
    {
        var property = typeof(T).GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .FirstOrDefault(x => x.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase));
        if (property is null)
        {
            return null;
        }

        var value = property.GetValue(row);
        return value switch
        {
            null => null,
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd HH:mm:ss"),
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("yyyy-MM-dd HH:mm:ss"),
            IEnumerable<Guid> guidList => string.Join(',', guidList),
            _ => value.ToString()
        };
    }

    private static IReadOnlyDictionary<string, string> ResolveTemplateModel(CmsTemplateCacheItem template)
    {
        return string.IsNullOrWhiteSpace(template.SampleModelJson)
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : FlattenJsonDocument(template.SampleModelJson!);
    }

    private static string ApplyTemplateModel(string content, IReadOnlyDictionary<string, string> model)
    {
        var rendered = content;
        foreach (var pair in model)
        {
            rendered = Regex.Replace(
                rendered,
                $"\\{{\\{{\\s*{Regex.Escape(pair.Key)}\\s*\\}}\\}}",
                pair.Value ?? string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        return rendered;
    }

    private static IReadOnlyDictionary<string, string> FlattenJsonDocument(string json)
    {
        using var document = JsonDocument.Parse(json);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        FlattenJsonElement(document.RootElement, string.Empty, result);
        return result;
    }

    private static void FlattenJsonElement(JsonElement element, string prefix, IDictionary<string, string> result)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    var childPrefix = string.IsNullOrWhiteSpace(prefix) ? property.Name : $"{prefix}.{property.Name}";
                    FlattenJsonElement(property.Value, childPrefix, result);
                }
                break;
            case JsonValueKind.Array:
                result[prefix] = element.GetRawText();
                break;
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                result[prefix] = string.Empty;
                break;
            case JsonValueKind.String:
                result[prefix] = element.GetString() ?? string.Empty;
                break;
            default:
                result[prefix] = element.ToString();
                break;
        }
    }

    private static IReadOnlyDictionary<string, string> ParseJsonObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new UserFriendlyException("JSON 过滤配置必须是对象。 ");
        }

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            result[property.Name] = property.Value.ValueKind == JsonValueKind.String
                ? property.Value.GetString() ?? string.Empty
                : property.Value.ToString();
        }

        return result;
    }

    private static string NormalizeTemplateType(string value)
    {
        var normalized = RequireText(value, "模板类型").ToLowerInvariant();
        if (!CmsTemplateTypes.All.Contains(normalized, StringComparer.Ordinal))
        {
            throw new UserFriendlyException("不支持的模板类型。");
        }

        return normalized;
    }

    private static string NormalizeEngine(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "simple-html" : value.Trim().ToLowerInvariant();
    }

    private static string NormalizeTemplateKey(string value)
    {
        return RequireText(value, "模板 Key");
    }

    private static string? NormalizeOptionalTemplateKey(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static int NormalizeCacheSeconds(int value)
    {
        return value <= 0 ? 300 : Math.Min(value, 86400);
    }

    private static string NormalizeDatasetSourceType(string value)
    {
        var normalized = RequireText(value, "数据集来源").ToLowerInvariant();
        if (!CmsDatasetSourceTypes.All.Contains(normalized, StringComparer.Ordinal))
        {
            throw new UserFriendlyException("不支持的数据集来源类型。");
        }

        return normalized;
    }

    private static string NormalizeDatasetKey(string value)
    {
        return RequireText(value, "数据集 Key");
    }

    private static int NormalizeDatasetMaxResultCount(int value)
    {
        return value <= 0 ? 20 : Math.Min(value, 200);
    }

    private static string? NormalizeOptionalJson(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        using var document = JsonDocument.Parse(value);
        return document.RootElement.GetRawText();
    }

    private static List<string> NormalizeFields(string sourceType, IEnumerable<string>? fields)
    {
        var allowed = DatasetAllowedFields[sourceType];
        var normalized = NormalizeStringList(fields);
        if (normalized.Count == 0)
        {
            return allowed.ToList();
        }

        var allowedSet = new HashSet<string>(allowed, StringComparer.OrdinalIgnoreCase);
        foreach (var field in normalized)
        {
            if (!allowedSet.Contains(field))
            {
                throw new UserFriendlyException($"数据集字段不受支持: {field}");
            }
        }

        return normalized;
    }

    private static List<string> NormalizeStringList(IEnumerable<string>? values)
    {
        return values?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()
            ?? [];
    }

    private static string? SerializeStringList(IEnumerable<string>? values)
    {
        var normalized = NormalizeStringList(values);
        return normalized.Count == 0 ? null : JsonSerializer.Serialize(normalized);
    }

    private static List<string> DeserializeStringList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<string>>(json) ?? [];
    }

    private static CmsTemplateDto MapToDto(CmsTemplate entity)
    {
        return new CmsTemplateDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Key = entity.Key,
            TemplateType = entity.TemplateType,
            Engine = entity.Engine,
            Content = entity.Content,
            Description = entity.Description,
            LayoutKey = entity.LayoutKey,
            CacheSeconds = entity.CacheSeconds,
            IsEnabled = entity.IsEnabled,
            IsDefault = entity.IsDefault,
            SampleModelJson = entity.SampleModelJson,
            DatasetKeys = DeserializeStringList(entity.DatasetKeysJson),
            AllowedVariables = DeserializeStringList(entity.AllowedVariablesJson),
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static CmsDatasetDto MapToDto(CmsDataset entity)
    {
        return new CmsDatasetDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Key = entity.Key,
            SourceType = entity.SourceType,
            Description = entity.Description,
            MaxResultCount = entity.MaxResultCount,
            IsEnabled = entity.IsEnabled,
            FiltersJson = entity.FiltersJson,
            Fields = DeserializeStringList(entity.FieldsJson),
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static CmsTemplateCacheItem MapToCacheItem(CmsTemplate entity)
    {
        return new CmsTemplateCacheItem
        {
            Id = entity.Id,
            Name = entity.Name,
            Key = entity.Key,
            TemplateType = entity.TemplateType,
            Engine = entity.Engine,
            Content = entity.Content,
            Description = entity.Description,
            LayoutKey = entity.LayoutKey,
            CacheSeconds = entity.CacheSeconds,
            IsEnabled = entity.IsEnabled,
            IsDefault = entity.IsDefault,
            SampleModelJson = entity.SampleModelJson,
            DatasetKeys = DeserializeStringList(entity.DatasetKeysJson),
            AllowedVariables = DeserializeStringList(entity.AllowedVariablesJson),
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }
}
