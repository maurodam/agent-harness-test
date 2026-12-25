namespace AgentHarness.Tools;

public sealed class AgentRuntimeException : Exception
{
    public AgentRuntimeException(string message)
        : base(message)
    {
    }
}
