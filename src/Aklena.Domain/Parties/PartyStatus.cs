namespace Aklena.Domain.Parties;

public enum PartyStatus
{
    Open,
    /// <summary>The host chose a dish ("we'll eat it").</summary>
    Decided,
    /// <summary>Closed without a decision: by the host, or after 3 h without activity.</summary>
    Ended
}
