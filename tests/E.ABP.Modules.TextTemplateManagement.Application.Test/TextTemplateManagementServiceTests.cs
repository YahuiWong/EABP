using E.ABP.Modules.TextTemplateManagement.Application.Contracts.Dtos;
using E.ABP.Modules.TextTemplateManagement.Application.Services;
using Shouldly;
using Volo.Abp;

namespace E.ABP.Modules.TextTemplateManagement.Application.Test;

public class TextTemplateManagementServiceTests
{
    [Fact]
    public async Task Render_Should_Use_Fallback_Culture()
    {
        var service = CreateService();

        await service.UpsertDefinitionAsync(new UpsertTextTemplateDefinitionInput
        {
            Name = "WelcomeEmail",
            DisplayName = "Welcome Email",
            DefaultCultureName = "en"
        });

        await service.UpsertContentAsync(new UpsertTextTemplateContentInput
        {
            TemplateName = "WelcomeEmail",
            CultureName = "en",
            Content = "Hello {{Name}}"
        });

        var rendered = await service.RenderAsync(new RenderTextTemplateInput
        {
            TemplateName = "WelcomeEmail",
            CultureName = "zh-Hans",
            Model = new Dictionary<string, string> { ["Name"] = "Sample" }
        });

        rendered.IsFallback.ShouldBeTrue();
        rendered.Content.ShouldBe("Hello Sample");
    }

    [Fact]
    public async Task Upsert_Content_Should_Be_Queryable()
    {
        var service = CreateService();

        await service.UpsertDefinitionAsync(new UpsertTextTemplateDefinitionInput
        {
            Name = "SmsCode",
            DisplayName = "SMS Code"
        });

        var content = await service.UpsertContentAsync(new UpsertTextTemplateContentInput
        {
            TemplateName = "SmsCode",
            CultureName = "zh-Hans",
            Content = "验证码: {{Code}}"
        });

        content.Id.ShouldNotBe(Guid.Empty);
        (await service.GetContentsAsync(new TextTemplateContentQueryInput { TemplateName = "SmsCode" })).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Render_Should_Support_Layout_Inheritance()
    {
        var service = CreateService();

        await service.UpsertDefinitionAsync(new UpsertTextTemplateDefinitionInput
        {
            Name = "BaseLayout",
            DisplayName = "Base Layout",
            IsLayout = true,
            AllowedVariables = ["content", "Name"],
            DefaultCultureName = "en"
        });
        await service.UpsertContentAsync(new UpsertTextTemplateContentInput
        {
            TemplateName = "BaseLayout",
            CultureName = "en",
            Content = "[Layout] {{content}} - {{Name}}"
        });

        await service.UpsertDefinitionAsync(new UpsertTextTemplateDefinitionInput
        {
            Name = "WelcomeWithLayout",
            DisplayName = "Welcome",
            Layout = "BaseLayout",
            AllowedVariables = ["Name"],
            DefaultCultureName = "en"
        });
        await service.UpsertContentAsync(new UpsertTextTemplateContentInput
        {
            TemplateName = "WelcomeWithLayout",
            CultureName = "en",
            Content = "Hello {{Name}}"
        });

        var rendered = await service.RenderAsync(new RenderTextTemplateInput
        {
            TemplateName = "WelcomeWithLayout",
            CultureName = "en",
            Model = new Dictionary<string, string> { ["Name"] = "Sample" }
        });

        rendered.Content.ShouldBe("[Layout] Hello Sample - Sample");
    }

    [Fact]
    public async Task Render_Should_Reject_Model_Key_Outside_AllowedVariables()
    {
        var service = CreateService();

        await service.UpsertDefinitionAsync(new UpsertTextTemplateDefinitionInput
        {
            Name = "SecureTemplate",
            DisplayName = "Secure Template",
            AllowedVariables = ["Code"],
            DefaultCultureName = "en"
        });
        await service.UpsertContentAsync(new UpsertTextTemplateContentInput
        {
            TemplateName = "SecureTemplate",
            CultureName = "en",
            Content = "Code={{Code}}"
        });

        await Should.ThrowAsync<UserFriendlyException>(() => service.RenderAsync(new RenderTextTemplateInput
        {
            TemplateName = "SecureTemplate",
            Model = new Dictionary<string, string>
            {
                ["Code"] = "123456",
                ["Hacker"] = "X"
            }
        }));
    }

    private static TextTemplateManagementService CreateService()
    {
        return new TextTemplateManagementService(new InMemoryTextTemplateDefinitionStore(), new InMemoryTextTemplateContentStore());
    }
}
