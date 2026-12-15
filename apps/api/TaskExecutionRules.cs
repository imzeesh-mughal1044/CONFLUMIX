namespace Conflumix.Api;

/// <summary>Shared execution policy; authorization always uses immutable participant IDs.</summary>
public static class TaskExecutionRules
{
    // Shared app.review.ck_trove_review_comment also constrains FORGE reviews.
    public const int MaxFeedbackLength = 2000;
    public static bool ValidFeedback(int? rating, string? comment) => ValidFeedback(rating, comment, true);
    public static bool ValidFeedback(int? rating, string? comment, bool publisher) =>
        (rating is null ? !publisher : rating is >= 1 and <= 5)
        && (comment?.Trim().Length ?? 0) <= MaxFeedbackLength
        && (rating.HasValue || !string.IsNullOrWhiteSpace(comment));
    private static readonly HashSet<string> Working = ["solver_selected", "in_progress", "revision"];
    public static bool IsParticipant(Guid actor, Guid owner, Guid solver) => actor == owner || actor == solver;
    public static bool CanSubmit(string task, string assignment, bool solver) => solver && assignment == "active" && Working.Contains(task);
    public static bool CanReview(string task, string assignment, bool owner) => owner && assignment == "active" && task == "submitted";
    public static bool CanCancel(string task, string assignment, bool owner) => owner && assignment == "active" && Working.Contains(task);
    public static bool CanStart(string task, string assignment, bool solver) => solver && assignment == "active" && task == "solver_selected";
    public static bool CanNote(string task, string assignment) => assignment == "active" && (Working.Contains(task) || task == "submitted");
    public static bool ValidLinks(string[]? links) => links is { Length: <= 5 } && links.All(link => link.Length <= 2048 && Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo));
}
