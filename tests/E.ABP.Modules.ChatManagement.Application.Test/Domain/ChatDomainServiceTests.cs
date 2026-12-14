using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp.MultiTenancy;
using E.ABP.Modules.ChatManagement.Domain.Repositories;
using E.ABP.Modules.ChatManagement.Domain.Services;
using E.ABP.Modules.ChatManagement.Domain.Entities;

namespace E.ABP.Modules.ChatManagement.Application.Test.Domain.Services;

/// <summary>
/// ChatDomainService 单元测试
/// 测试领域服务的核心业务逻辑
/// </summary>
public class ChatDomainServiceTests
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly ChatManagementOptions _options;
    private readonly ChatDomainService _service;

    public ChatDomainServiceTests()
    {
        _conversationRepository = Substitute.For<IConversationRepository>();
        _messageRepository = Substitute.For<IMessageRepository>();
        _currentTenant = Substitute.For<ICurrentTenant>();
        _options = new ChatManagementOptions { SystemUserId = Guid.Parse("00000000-0000-0000-0000-000000000001") };
        _service = new ChatDomainService(_conversationRepository, _messageRepository, _currentTenant, Options.Create(_options));
    }

    // ==================== CanUserAccessConversationAsync 测试 ====================

    [Fact]
    public async Task CanUserAccessConversationAsync_Should_Return_True_When_User_Is_Member()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = $"[\"{userId}\",\"33333333-3333-3333-3333-333333333333\"]";

        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(), Guid.Parse("11111111-1111-1111-1111-111111111111"), "Test", membersJson);

        _conversationRepository.GetAsync(conversationId, true, default)
            .Returns(Task.FromResult<Conversation?>(conversation));

        // Act
        var result = await _service.CanUserAccessConversationAsync(userId, conversationId);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task CanUserAccessConversationAsync_Should_Return_False_When_User_Is_Not_Member()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = "[\"33333333-3333-3333-3333-333333333333\",\"44444444-4444-4444-4444-444444444444\"]";

        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(), Guid.Parse("11111111-1111-1111-1111-111111111111"), "Test", "Desc", membersJson);

        _conversationRepository.GetAsync(conversationId, true, default)
            .Returns(Task.FromResult<Conversation?>(conversation));

        // Act
        var result = await _service.CanUserAccessConversationAsync(userId, conversationId);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public async Task CanUserAccessConversationAsync_Should_Return_False_When_Conversation_Is_Null()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        _conversationRepository.GetAsync(conversationId, true, default)
            .Returns(Task.FromResult<Conversation?>(null));

        // Act
        var result = await _service.CanUserAccessConversationAsync(userId, conversationId);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public async Task CanUserAccessConversationAsync_Should_Return_False_When_Members_Is_Empty()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = "[]";

        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(), Guid.Parse("11111111-1111-1111-1111-111111111111"), "Test", "Desc", membersJson);

        _conversationRepository.GetAsync(conversationId, true, default)
            .Returns(Task.FromResult<Conversation?>(conversation));

        // Act
        var result = await _service.CanUserAccessConversationAsync(userId, conversationId);

        // Assert
        result.ShouldBeFalse();
    }

    // ==================== CanSendMessageToConversationAsync 测试 ====================

    [Fact]
    public async Task CanSendMessageToConversationAsync_Should_Return_True_For_Group_With_Normal_User()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = $"[\"{userId}\",\"33333333-3333-3333-3333-333333333333\"]";

        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(), Guid.Parse("11111111-1111-1111-1111-111111111111"), "Test", "Desc", membersJson);

        // 使用 ReturnsForAnyArgs 来处理多次调用
        _conversationRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Conversation?>(conversation));

        // Act
        var result = await _service.CanSendMessageToConversationAsync(userId, conversationId);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task CanSendMessageToConversationAsync_Should_Return_True_For_Private_With_Normal_User()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = $"[\"{userId}\",\"33333333-3333-3333-3333-333333333333\"]";

        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(), Guid.Parse("11111111-1111-1111-1111-111111111111"), "Test", membersJson);

        _conversationRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Conversation?>(conversation));

        // Act
        var result = await _service.CanSendMessageToConversationAsync(userId, conversationId);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task CanSendMessageToConversationAsync_Should_Return_False_When_User_Cannot_Access()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = "[\"33333333-3333-3333-3333-333333333333\"]";

        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(), Guid.Parse("11111111-1111-1111-1111-111111111111"), "Test", "Desc", membersJson);

        _conversationRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Conversation?>(conversation));

        // Act
        var result = await _service.CanSendMessageToConversationAsync(userId, conversationId);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public async Task CanSendMessageToConversationAsync_Should_Return_False_For_System_User_In_Private()
    {
        // Arrange
        var systemUserId = _options.SystemUserId;
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = $"[\"{systemUserId}\",\"33333333-3333-3333-3333-333333333333\"]";

        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(), Guid.Parse("11111111-1111-1111-1111-111111111111"), "Test", membersJson);

        _conversationRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Conversation?>(conversation));

        // Act
        var result = await _service.CanSendMessageToConversationAsync(systemUserId, conversationId);

        // Assert
        result.ShouldBeFalse();
    }

    // ==================== GetUnreadMessageCountAsync 测试 ====================

    [Fact]
    public async Task GetUnreadMessageCountAsync_Should_Call_Repository_Method()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        _messageRepository.GetUnreadCountAsync(userId, conversationId)
            .Returns(Task.FromResult(5));

        // Act
        var result = await _service.GetUnreadMessageCountAsync(userId, conversationId);

        // Assert
        result.ShouldBe(5);
    }

    [Fact]
    public async Task GetUnreadMessageCountAsync_Should_Call_Repository_Method_Without_Conversation()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _messageRepository.GetUnreadCountAsync(userId, null)
            .Returns(Task.FromResult(3));

        // Act
        var result = await _service.GetUnreadMessageCountAsync(userId);

        // Assert
        result.ShouldBe(3);
    }
}
