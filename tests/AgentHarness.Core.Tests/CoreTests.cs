using AgentHarness.Core;

namespace AgentHarness.Core.Tests;

public sealed class CoreTests
{
    [Fact]
    public void ChatMessage_IsValueBasedRecord()
    {
        var first = new ChatMessage(ChatRoles.User, "ciao");
        var second = new ChatMessage(ChatRoles.User, "ciao");

        Assert.Equal(first, second);
        Assert.Equal("user", first.Role);
    }

    [Fact]
    public void ChatResponse_PreservesTokenUsage()
    {
        var response = new ChatResponse("risposta", 10, 20);

        Assert.Equal(10, response.PromptTokens);
        Assert.Equal(20, response.CompletionTokens);
    }

    [Fact]
    public void ChatRoles_UsesProviderCompatibleValues()
    {
        Assert.Equal("system", ChatRoles.System);
        Assert.Equal("user", ChatRoles.User);
        Assert.Equal("assistant", ChatRoles.Assistant);
        Assert.Equal("tool", ChatRoles.Tool);
    }
}
