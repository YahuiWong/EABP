using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;
using E.ABP.Modules.CmsManagement.Application.Services;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Domain.Shared.Caches;
using E.ABP.Modules.CmsManagement.Domain.Shared.Cms;
using E.ABP.Modules.CmsManagement.Domain.Shared.Enums;
using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Shouldly;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.CmsManagement.Application.Test;

public class CmsManagementServiceTests
{
    [Fact]
    public async Task CreatePageAsync_Should_Sync_Category_Status_And_Relations()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        var category = await fixture.InsertCategoryAsync(CmsContentTypes.Page, "docs");
        var tag = await fixture.InsertTagAsync("news");
        var media = await fixture.InsertMediaAsync("hero.png");

        var page = await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Welcome",
            Slug = "welcome",
            CategoryId = category.Id,
            Content = "<p>Hello CMS</p>",
            Excerpt = "excerpt",
            CoverImageUrl = "https://cdn.example.com/hero.png",
            Status = CmsPublishStatus.Published,
            TagIds = [tag.Id],
            MediaIds = [media.Id]
        });

        page.Status.ShouldBe(CmsPublishStatus.Published);
        page.IsPublished.ShouldBeTrue();
        page.PublishedTime.ShouldNotBeNull();
        page.CategoryId.ShouldBe(category.Id);
        page.CategoryName.ShouldBe(category.Name);
        page.TagIds.ShouldBe([tag.Id]);
        page.MediaIds.ShouldBe([media.Id]);

        var storedPage = await fixture.Db.SqlSugarClient.Queryable<CmsPage>().SingleAsync(x => x.Id == page.Id);
        storedPage.ContentJson.ShouldContain("Hello CMS");

        var tagRefs = await fixture.Db.SqlSugarClient.Queryable<CmsContentTagRef>().Where(x => x.ContentId == page.Id).ToListAsync();
        tagRefs.Count.ShouldBe(1);
        tagRefs[0].TagId.ShouldBe(tag.Id);
    }

    [Fact]
    public async Task UpdatePageAsync_Should_Replace_Relations_And_Keep_Archive_Status()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        var category = await fixture.InsertCategoryAsync(CmsContentTypes.Page, "docs");
        var tagA = await fixture.InsertTagAsync("tag-a");
        var tagB = await fixture.InsertTagAsync("tag-b");
        var mediaA = await fixture.InsertMediaAsync("a.png");
        var mediaB = await fixture.InsertMediaAsync("b.png");

        var created = await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Guide",
            Slug = "guide",
            CategoryId = category.Id,
            Content = "<p>draft</p>",
            TagIds = [tagA.Id],
            MediaIds = [mediaA.Id]
        });

        var updated = await service.UpdatePageAsync(created.Id, new CmsPageUpsertInput
        {
            Title = "Guide Updated",
            Slug = "guide",
            CategoryId = category.Id,
            Content = "<p>archived</p>",
            Status = CmsPublishStatus.Archived,
            TagIds = [tagB.Id],
            MediaIds = [mediaB.Id]
        });

        updated.Status.ShouldBe(CmsPublishStatus.Archived);
        updated.IsPublished.ShouldBeFalse();
        updated.TagIds.ShouldBe([tagB.Id]);
        updated.MediaIds.ShouldBe([mediaB.Id]);

        var tagRefs = await fixture.Db.SqlSugarClient.Queryable<CmsContentTagRef>().Where(x => x.ContentId == created.Id).ToListAsync();
        tagRefs.Count.ShouldBe(1);
        tagRefs[0].TagId.ShouldBe(tagB.Id);

        var mediaRefs = await fixture.Db.SqlSugarClient.Queryable<CmsContentMediaRef>().Where(x => x.ContentId == created.Id).ToListAsync();
        mediaRefs.Count.ShouldBe(1);
        mediaRefs[0].MediaId.ShouldBe(mediaB.Id);
    }

    [Fact]
    public async Task Publish_And_Unpublish_Should_Toggle_Page_State()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();

        var created = await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Flow",
            Slug = "flow",
            Content = "<p>draft</p>"
        });

        created.Status.ShouldBe(CmsPublishStatus.Draft);
        created.IsPublished.ShouldBeFalse();

        var published = await service.PublishPageAsync(created.Id);
        published.Status.ShouldBe(CmsPublishStatus.Published);
        published.IsPublished.ShouldBeTrue();
        published.PublishedTime.ShouldNotBeNull();

        var unpublished = await service.UnpublishPageAsync(created.Id);
        unpublished.Status.ShouldBe(CmsPublishStatus.Draft);
        unpublished.IsPublished.ShouldBeFalse();
        unpublished.PublishedTime.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteCategoryAsync_Should_Reject_When_Category_In_Use()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        var category = await fixture.InsertCategoryAsync(CmsContentTypes.Page, "docs");

        await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Bound Page",
            Slug = "bound-page",
            CategoryId = category.Id,
            Content = "<p>content</p>"
        });

        var act = () => service.DeleteCategoryAsync(category.Id);
        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task CreateBlogPostAsync_Should_Expose_Blog_And_Category_Metadata()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        var blog = await fixture.InsertBlogAsync("main-blog");
        var category = await fixture.InsertCategoryAsync(CmsContentTypes.BlogPost, "post-cat");

        var post = await service.CreateBlogPostAsync(new CmsBlogPostUpsertInput
        {
            BlogId = blog.Id,
            CategoryId = category.Id,
            Title = "Post",
            Slug = "post",
            Content = "<p>Body</p>",
            IsPublished = true
        });

        post.BlogId.ShouldBe(blog.Id);
        post.BlogName.ShouldBe(blog.Name);
        post.CategoryName.ShouldBe(category.Name);
        post.Status.ShouldBe(CmsPublishStatus.Published);
    }

    [Fact]
    public async Task PreviewDatasetAsync_Should_Filter_Page_Fields()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Dataset Home",
            Slug = "dataset-home",
            Content = "<p>page</p>",
            Status = CmsPublishStatus.Published
        });

        var dataset = await service.CreateDatasetAsync(new CmsDatasetUpsertInput
        {
            Name = "Home Pages",
            Key = "homePages",
            SourceType = CmsDatasetSourceTypes.Page,
            MaxResultCount = 5,
            Fields = ["title", "status"],
            FiltersJson = "{\"keyword\":\"Dataset Home\",\"status\":1}",
            IsEnabled = true
        });

        var preview = await service.PreviewDatasetAsync(dataset.Id);

        preview.DatasetKey.ShouldBe("homePages");
        preview.Columns.ShouldBe(["title", "status"]);
        preview.TotalCount.ShouldBe(1);
        preview.Items.Count.ShouldBe(1);
        preview.Items[0]["title"].ShouldBe("Dataset Home");
        preview.Items[0]["status"].ShouldBe("Published");
    }

    [Fact]
    public async Task RenderTemplateAsync_Should_Use_Sample_Model_And_Dataset_Bindings_With_Cache()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Bound Page",
            Slug = "bound-template-page",
            Content = "<p>page</p>",
            Status = CmsPublishStatus.Published
        });
        var dataset = await service.CreateDatasetAsync(new CmsDatasetUpsertInput
        {
            Name = "Page Counter",
            Key = "pageCounter",
            SourceType = CmsDatasetSourceTypes.Page,
            Fields = ["title"],
            FiltersJson = "{\"keyword\":\"Bound Page\"}"
        });

        var template = await service.CreateTemplateAsync(new CmsTemplateUpsertInput
        {
            Name = "Landing Template",
            Key = "landing-template",
            TemplateType = CmsTemplateTypes.Page,
            Content = "<section>{{ title }}</section><p>{{ datasets.pageCounter.count }}</p><span>{{ datasets.pageCounter.first.title }}</span>",
            SampleModelJson = "{\"title\":\"Hello Template\"}",
            DatasetKeys = [dataset.Key],
            CacheSeconds = 600,
            IsEnabled = true
        });

        var first = await service.RenderTemplateAsync(template.Id);
        var second = await service.RenderTemplateAsync(template.Id);

        first.Content.ShouldContain("Hello Template");
        first.Content.ShouldContain("1");
        first.Content.ShouldContain("Bound Page");
        first.UsedCache.ShouldBeFalse();
        second.UsedCache.ShouldBeTrue();

        var cached = await fixture.TemplateCache.GetAsync(new CmsTemplateCacheKey(fixture.TenantId, template.Key));
        cached.ShouldNotBeNull();
        cached!.Key.ShouldBe(template.Key);
    }

[Fact]
public async Task RenderPublishedPageBySlugAsync_Should_Use_Default_Template_And_Runtime_Model()
{
    using var fixture = new CmsManagementFixture();
    var service = fixture.CreateService();
    await service.CreateTemplateAsync(new CmsTemplateUpsertInput
    {
        Name = "Default Public Template",
        Key = "default-public-template",
        TemplateType = CmsTemplateTypes.Page,
        Content = "<main><h1>{{ title }}</h1><div>{{ content }}</div><span>{{ routePath }}</span></main>",
        CacheSeconds = 300,
        IsEnabled = true,
        IsDefault = true
    });
    await service.CreatePageAsync(new CmsPageUpsertInput
    {
        Title = "Rendered Home",
        Slug = "rendered-home",
        Content = "<p>public body</p>",
        Status = CmsPublishStatus.Published
    });

    var rendered = await service.RenderPublishedPageBySlugAsync("rendered-home");

    rendered.ShouldNotBeNull();
    rendered!.TemplateKey.ShouldBe("default-public-template");
    rendered.Title.ShouldBe("Rendered Home");
    rendered.RoutePath.ShouldBe("/rendered-home");
    rendered.HtmlContent.ShouldContain("Rendered Home");
    rendered.HtmlContent.ShouldContain("<p>public body</p>");
    rendered.HtmlContent.ShouldContain("/rendered-home");
}

[Fact]
public async Task GetPublishedRoutesAsync_Should_Return_Page_And_Blog_Post_Routes()
{
    using var fixture = new CmsManagementFixture();
    var service = fixture.CreateService();
    var blog = await fixture.InsertBlogAsync("engineering");
    await service.CreatePageAsync(new CmsPageUpsertInput
    {
        Title = "Home",
        Slug = "home",
        Content = "<p>home</p>",
        Status = CmsPublishStatus.Published
    });
    await service.CreateBlogPostAsync(new CmsBlogPostUpsertInput
    {
        BlogId = blog.Id,
        Title = "Release Post",
        Slug = "release-post",
        Content = "<p>post</p>",
        Status = CmsPublishStatus.Published
    });

    var routes = await service.GetPublishedRoutesAsync();

    routes.ShouldContain(x => x.RoutePath == "/home" && x.EntityType == CmsContentTypes.Page);
    routes.ShouldContain(x => x.RoutePath == "/blog/release-post" && x.EntityType == CmsContentTypes.BlogPost);
}

    [Fact]
    public async Task SubmitSiteCommentAsync_Should_Create_Member_And_Pending_Comment()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Interactive Home",
            Slug = "interactive-home",
            Content = "<p>interactive</p>",
            Status = CmsPublishStatus.Published
        });

        var comment = await service.SubmitSiteCommentAsync(new CmsSiteCommentCreateInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "interactive-home",
            DisplayName = "Alice",
            Email = "Alice@Example.com",
            Content = "Great page"
        });

        comment.MemberId.ShouldNotBeNull();
        comment.Author.ShouldBe("Alice");
        comment.Email.ShouldBe("alice@example.com");
        comment.IsApproved.ShouldBeFalse();

        var member = await fixture.Db.SqlSugarClient.Queryable<CmsMember>()
            .SingleAsync(x => x.Id == comment.MemberId);
        member.ShouldNotBeNull();
        member.Email.ShouldBe("alice@example.com");

        var storedComment = await fixture.Db.SqlSugarClient.Queryable<CmsComment>()
            .SingleAsync(x => x.Id == comment.Id);
        storedComment.MemberId.ShouldBe(member.Id);
        storedComment.Email.ShouldBe("alice@example.com");
        storedComment.IsApproved.ShouldBeFalse();
    }

    [Fact]
    public async Task Approve_And_Reject_CommentAsync_Should_Update_Approval_State()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Moderation Home",
            Slug = "moderation-home",
            Content = "<p>moderation</p>",
            Status = CmsPublishStatus.Published
        });

        var created = await service.SubmitSiteCommentAsync(new CmsSiteCommentCreateInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "moderation-home",
            DisplayName = "Moderator",
            Email = "moderator@example.com",
            Content = "Pending comment"
        });

        created.IsApproved.ShouldBeFalse();

        var approved = await service.ApproveCommentAsync(created.Id);
        approved.IsApproved.ShouldBeTrue();

        var rejected = await service.RejectCommentAsync(created.Id);
        rejected.IsApproved.ShouldBeFalse();
    }

    [Fact]
    public async Task SubmitSiteRatingAsync_Should_Upsert_By_Member_And_Target()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Rating Home",
            Slug = "rating-home",
            Content = "<p>ratings</p>",
            Status = CmsPublishStatus.Published
        });

        var first = await service.SubmitSiteRatingAsync(new CmsSiteRatingUpsertInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "rating-home",
            DisplayName = "Bob",
            Email = "bob@example.com",
            Score = 4
        });

        var second = await service.SubmitSiteRatingAsync(new CmsSiteRatingUpsertInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "rating-home",
            DisplayName = "Bob Updated",
            Email = "bob@example.com",
            Score = 5
        });

        second.Id.ShouldBe(first.Id);
        second.Score.ShouldBe(5);

        var ratings = await fixture.Db.SqlSugarClient.Queryable<CmsRating>().ToListAsync();
        ratings.Count.ShouldBe(1);
        ratings[0].Score.ShouldBe(5);

        var member = await fixture.Db.SqlSugarClient.Queryable<CmsMember>()
            .SingleAsync(x => x.Id == ratings[0].MemberId);
        member.DisplayName.ShouldBe("Bob Updated");
    }

    [Fact]
    public async Task GetSiteInteractionSummaryAsync_Should_Return_Approved_Comments_And_Rating_Average()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        var createdPage = await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Summary Home",
            Slug = "summary-home",
            Content = "<p>summary</p>",
            Status = CmsPublishStatus.Published
        });

        var firstComment = await service.SubmitSiteCommentAsync(new CmsSiteCommentCreateInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "summary-home",
            DisplayName = "Alice",
            Email = "alice.summary@example.com",
            Content = "First approved"
        });
        var secondComment = await service.SubmitSiteCommentAsync(new CmsSiteCommentCreateInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "summary-home",
            DisplayName = "Bob",
            Email = "bob.summary@example.com",
            Content = "Second approved"
        });
        await service.ApproveCommentAsync(firstComment.Id);
        await service.ApproveCommentAsync(secondComment.Id);
        await fixture.Db.SqlSugarClient.Insertable(new CmsComment
        {
            Id = Guid.NewGuid(),
            TenantId = fixture.TenantId,
            EntityType = CmsContentTypes.Page,
            EntityId = createdPage.Id,
            Author = "Hidden",
            Email = "hidden@example.com",
            Content = "Should be filtered",
            IsApproved = false,
            CreationTime = DateTime.UtcNow
        }).ExecuteCommandAsync();

        await service.SubmitSiteRatingAsync(new CmsSiteRatingUpsertInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "summary-home",
            DisplayName = "Alice",
            Email = "alice.summary@example.com",
            Score = 5
        });
        await service.SubmitSiteRatingAsync(new CmsSiteRatingUpsertInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "summary-home",
            DisplayName = "Bob",
            Email = "bob.summary@example.com",
            Score = 3
        });

        var summary = await service.GetSiteInteractionSummaryAsync(CmsContentTypes.Page, "summary-home");

        summary.CommentCount.ShouldBe(2);
        summary.Comments.Count.ShouldBe(2);
        summary.Comments.ShouldAllBe(x => x.DisplayName != "Hidden");
        summary.Rating.TotalCount.ShouldBe(2);
        summary.Rating.AverageScore.ShouldBe(4.0d);
    }


    [Fact]
    public async Task CreateMemberAsync_Should_Normalize_Email_And_Return_Listed_Result()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();

        var created = await service.CreateMemberAsync(new CmsMemberUpsertInput
        {
            DisplayName = "Member A",
            Email = "MemberA@Example.com",
            IsActive = true
        });

        created.Email.ShouldBe("membera@example.com");
        created.IsActive.ShouldBeTrue();

        var listed = await service.GetMemberListAsync(new CmsQueryInput
        {
            Keyword = "membera@example.com",
            SkipCount = 1,
            MaxResultCount = 10
        });

        listed.TotalCount.ShouldBe(1);
        listed.Items[0].Id.ShouldBe(created.Id);
    }

    [Fact]
    public async Task CreateMemberAsync_Should_Reject_Duplicate_Email()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        await service.CreateMemberAsync(new CmsMemberUpsertInput
        {
            DisplayName = "Member A",
            Email = "duplicate@example.com",
            IsActive = true
        });

        await Should.ThrowAsync<UserFriendlyException>(async () => await service.CreateMemberAsync(new CmsMemberUpsertInput
        {
            DisplayName = "Member B",
            Email = "Duplicate@Example.com",
            IsActive = true
        }));
    }

    [Fact]
    public async Task Disabled_Member_Should_Be_Blocked_From_Site_Interactions()
    {
        using var fixture = new CmsManagementFixture();
        var service = fixture.CreateService();
        await service.CreatePageAsync(new CmsPageUpsertInput
        {
            Title = "Blocked Home",
            Slug = "blocked-home",
            Content = "<p>blocked</p>",
            Status = CmsPublishStatus.Published
        });

        var member = await service.CreateMemberAsync(new CmsMemberUpsertInput
        {
            DisplayName = "Blocked User",
            Email = "blocked@example.com",
            IsActive = false
        });

        member.IsActive.ShouldBeFalse();

        await Should.ThrowAsync<UserFriendlyException>(async () => await service.IdentifySiteMemberAsync(new CmsSiteMemberIdentifyInput
        {
            DisplayName = "Blocked User",
            Email = "blocked@example.com"
        }));

        await Should.ThrowAsync<UserFriendlyException>(async () => await service.SubmitSiteCommentAsync(new CmsSiteCommentCreateInput
        {
            EntityType = CmsContentTypes.Page,
            Slug = "blocked-home",
            DisplayName = "Blocked User",
            Email = "blocked@example.com",
            Content = "should fail"
        }));
    }

    private sealed class CmsManagementFixture : IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-cms-{Guid.NewGuid():N}.db");

        public Guid TenantId { get; } = Guid.NewGuid();

        public ISqlSugarDbContext Db { get; }

        public IDistributedCache<CmsTemplateCacheItem, CmsTemplateCacheKey> TemplateCache { get; }

        public CmsManagementFixture()
        {
            Db = new SqliteTestDbContext(_dbPath);
            Db.SqlSugarClient.DbMaintenance.CreateDatabase();
            Db.SqlSugarClient.CodeFirst.InitTables(
                typeof(CmsCategory),
                typeof(CmsPage),
                typeof(CmsBlog),
                typeof(CmsBlogPost),
                typeof(CmsContentTagRef),
                typeof(CmsContentMediaRef),
                typeof(CmsTemplate),
                typeof(CmsDataset),
                typeof(CmsMenuItem),
                typeof(CmsMember),
                typeof(CmsComment),
                typeof(CmsRating),
                typeof(CmsTag),
                typeof(CmsMediaDescriptor));

            var cacheStore = new Dictionary<string, CmsTemplateCacheItem>(StringComparer.OrdinalIgnoreCase);
            TemplateCache = Substitute.For<IDistributedCache<CmsTemplateCacheItem, CmsTemplateCacheKey>>();
            TemplateCache.GetAsync(Arg.Any<CmsTemplateCacheKey>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var key = call.ArgAt<CmsTemplateCacheKey>(0).ToString();
                    return Task.FromResult(cacheStore.TryGetValue(key, out var value) ? value : null);
                });
            TemplateCache.SetAsync(Arg.Any<CmsTemplateCacheKey>(), Arg.Any<CmsTemplateCacheItem>(), Arg.Any<DistributedCacheEntryOptions?>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    cacheStore[call.ArgAt<CmsTemplateCacheKey>(0).ToString()] = call.ArgAt<CmsTemplateCacheItem>(1);
                    return Task.CompletedTask;
                });
            TemplateCache.RemoveAsync(Arg.Any<CmsTemplateCacheKey>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    cacheStore.Remove(call.ArgAt<CmsTemplateCacheKey>(0).ToString());
                    return Task.CompletedTask;
                });
        }

        public CmsManagementService CreateService()
        {
            var currentTenant = Substitute.For<ICurrentTenant>();
            currentTenant.Id.Returns(TenantId);
            currentTenant.IsAvailable.Returns(true);
            currentTenant.Name.Returns("tenant-a");
            return new CmsManagementService(Db, currentTenant, TemplateCache);
        }

        public async Task<CmsCategory> InsertCategoryAsync(string entityType, string slug)
        {
            var entity = new CmsCategory
            {
                Id = Guid.NewGuid(),
                TenantId = TenantId,
                Name = $"Category-{slug}",
                Slug = slug,
                EntityType = entityType,
                IsEnabled = true,
                CreationTime = DateTime.UtcNow
            };
            await Db.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return entity;
        }

        public async Task<CmsTag> InsertTagAsync(string slug)
        {
            var entity = new CmsTag
            {
                Id = Guid.NewGuid(),
                TenantId = TenantId,
                Name = $"Tag-{slug}",
                Slug = slug,
                CreationTime = DateTime.UtcNow
            };
            await Db.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return entity;
        }

        public async Task<CmsMediaDescriptor> InsertMediaAsync(string fileName)
        {
            var entity = new CmsMediaDescriptor
            {
                Id = Guid.NewGuid(),
                TenantId = TenantId,
                FileName = fileName,
                BlobName = fileName,
                MimeType = "image/png",
                Size = 128,
                CreationTime = DateTime.UtcNow
            };
            await Db.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return entity;
        }

        public async Task<CmsBlog> InsertBlogAsync(string slug)
        {
            var entity = new CmsBlog
            {
                Id = Guid.NewGuid(),
                TenantId = TenantId,
                Name = $"Blog-{slug}",
                Slug = slug,
                IsActive = true,
                CreationTime = DateTime.UtcNow
            };
            await Db.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return entity;
        }

        public void Dispose()
        {
            (Db as IDisposable)?.Dispose();
            try
            {
                if (File.Exists(_dbPath))
                {
                    File.Delete(_dbPath);
                }
            }
            catch
            {
                // ignore test cleanup failures
            }
        }
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        public ISqlSugarClient SqlSugarClient { get; }

        public SqliteTestDbContext(string dbPath)
        {
            SqlSugarClient = new SqlSugarScope(new ConnectionConfig
            {
                DbType = DbType.Sqlite,
                ConnectionString = $"DataSource={dbPath}",
                IsAutoCloseConnection = true,
                InitKeyType = InitKeyType.Attribute
            });
        }

        public ISqlSugarClient GetConnectionClient(string? connectionName = null) => SqlSugarClient;

        public void BackupDataBase() { }

        public void Dispose()
        {
            (SqlSugarClient as SqlSugarScope)?.Dispose();
        }
    }

}
