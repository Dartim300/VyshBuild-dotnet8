namespace VyshBuild.Contracts;

public sealed record Artifact(Guid Id);
public sealed record Submission(Guid Id, Guid ArtifactId, string Student, string Assignment,
    string FileName, DateTimeOffset SubmittedAt);
public sealed record Check(string Name, bool Passed, string Detail);
public sealed record Report(Submission Submission, DateTimeOffset CheckedAt, bool Success, List<Check> Checks);
public sealed record Attempt(Submission Submission, string Status, bool? Success);
public sealed record Summary(string Assignment, int Total, int Passed, int Failed, int Pending, List<Attempt> Items);
public static class Limits
{
    public const int FileBytes = 8 * 1024 * 1024;
}
