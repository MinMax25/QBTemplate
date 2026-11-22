namespace QBTemplate.Class;

public sealed class GroupExpandRequest
{
    public bool IsExpanded { get; }

    public GroupExpandRequest(bool isExpanded)
    {
        IsExpanded = isExpanded;
    }
}
