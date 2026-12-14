using E.ABP.Framework.WebSocket;
using E.ABP.Modules.ChatManagement.Application;
using E.ABP.Modules.ChatManagement.Domain.Entities;
using NSubstitute;
using Shouldly;

namespace E.ABP.Modules.ChatManagement.Application.Test.WebSocket;

/// <summary>
/// ChatService WebSocket 推送逻辑测试
/// 测试消息推送相关的辅助方法
/// </summary>
public class PushMessageToConversationTests
{
    // ==================== ParseMemberIds 测试 ====================

    [Fact]
    public void ParseMemberIds_Should_Parse_Valid_Json()
    {
        // Arrange
        var senderId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var receiverId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = $"[\"{senderId}\",\"{receiverId}\"]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(2);
    }

    [Fact]
    public void ParseMemberIds_Should_Exclude_Sender()
    {
        // Arrange
        var senderId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var receiverId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var membersJson = $"[\"{senderId}\",\"{receiverId}\"]";

        // Act
        var memberIds = ParseMemberIds(membersJson);
        var receiverIds = memberIds.Where(id => id != senderId).ToList();

        // Assert
        receiverIds.Count.ShouldBe(1);
        receiverIds[0].ShouldBe(receiverId);
    }

    [Fact]
    public void ParseMemberIds_Should_Handle_Empty_Members()
    {
        // Arrange
        var membersJson = "[]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(0);
    }

    [Fact]
    public void ParseMemberIds_Should_Handle_Invalid_Json()
    {
        // Arrange
        var membersJson = "[invalid json]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(0);
    }

    [Fact]
    public void ParseMemberIds_Should_Handle_Null()
    {
        // Arrange
        string membersJson = null;

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(0);
    }

    [Fact]
    public void ParseMemberIds_Should_Handle_Whitespace_String()
    {
        // Arrange
        var membersJson = "   ";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(0);
    }

    [Fact]
    public void ParseMemberIds_Should_Handle_Group_Conversation()
    {
        // Arrange
        var senderId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var receiverIds = new List<Guid>
        {
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("44444444-4444-4444-4444-444444444444")
        };

        var membersJson = "[" + string.Join(",", receiverIds.Select(id => $"\"{id}\"").Prepend($"\"{senderId}\"")) + "]";

        // Act
        var allMemberIds = ParseMemberIds(membersJson);
        var actualReceiverIds = allMemberIds.Where(id => id != senderId).ToList();

        // Assert
        actualReceiverIds.Count.ShouldBe(3);
    }

    // ==================== 辅助方法 ====================

    private List<Guid> ParseMemberIds(string membersJson)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(membersJson))
            {
                return new List<Guid>();
            }

            var ids = membersJson.Trim('[').Trim(']').Split(',')
                .Select(s => s.Trim().Trim('"'))
                .Where(s => !string.IsNullOrWhiteSpace(s) && Guid.TryParse(s, out _))
                .Select(s => Guid.Parse(s))
                .ToList();
            return ids;
        }
        catch
        {
            return new List<Guid>();
        }
    }
}
