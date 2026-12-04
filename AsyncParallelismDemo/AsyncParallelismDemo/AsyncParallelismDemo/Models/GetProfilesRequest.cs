namespace AsyncParallelismDemo.Models;

public sealed class GetProfilesRequest
{
    public List<string> UserIds { get; set; } = [];
    public int MaxDegreeOfParallelism { get; set; } = 10;
}
