namespace Conflumix.Api;

/// <summary>Workroom feedback reads preserve shared moderation and assignment participants.</summary>
public static class TaskFeedbackSql
{
    private const string AccountRooms = """
        SELECT t.id AS task_id,t.title,a.owner_user_id,a.solver_user_id
        FROM app.task t JOIN app.task_assignment a ON a.task_id=t.id AND a.owner_user_id=t.owner_user_id
        JOIN app.task_proposal p ON p.id=a.proposal_id AND p.task_id=t.id AND p.solver_user_id=a.solver_user_id
        WHERE t.status='completed' AND a.status='completed' AND p.status IN ('accepted','completed')
          AND (a.owner_user_id=@actor OR a.solver_user_id=@actor)
        """;
    private const string ParticipantPair = """
        ((r.author_user_id=room.owner_user_id AND r.subject_user_id=room.solver_user_id)
         OR (r.author_user_id=room.solver_user_id AND r.subject_user_id=room.owner_user_id))
        """;

    public static string AccountSummary => $$"""
        WITH rooms AS ({{AccountRooms}}), feedback AS (
            SELECT r.* FROM app.review r JOIN rooms room ON room.task_id=r.task_id
            WHERE r.mode='forge' AND {{ParticipantPair}}
        ) SELECT jsonb_build_object(
            'received',(SELECT count(*) FROM feedback WHERE subject_user_id=@actor AND status='published'),
            'submitted',(SELECT count(*) FROM feedback WHERE author_user_id=@actor),
            'awaitingPublication',(SELECT count(*) FROM feedback WHERE subject_user_id=@actor AND status='pending'),
            'pending',(SELECT count(*) FROM rooms room WHERE NOT EXISTS(
                SELECT 1 FROM app.review r WHERE r.task_id=room.task_id AND r.mode='forge' AND r.author_user_id=@actor)))::text;
        """;

    public static string AccountItems(string tab)
    {
        if(tab=="pending")return $$"""
            WITH rooms AS ({{AccountRooms}})
            SELECT jsonb_build_object('id',room.task_id,'taskId',room.task_id,'taskTitle',room.title)::text
            FROM rooms room WHERE NOT EXISTS(SELECT 1 FROM app.review r
                WHERE r.task_id=room.task_id AND r.mode='forge' AND r.author_user_id=@actor)
            ORDER BY room.task_id LIMIT 20 OFFSET @offset;
            """;
        var predicate=tab switch {"received"=>"r.subject_user_id=@actor AND r.status='published'", "submitted"=>"r.author_user_id=@actor", _=>throw new ArgumentOutOfRangeException(nameof(tab))};
        return $$"""
            WITH rooms AS ({{AccountRooms}})
            SELECT jsonb_build_object('id',r.id,'taskId',r.task_id,'taskTitle',room.title,
                'rating',r.rating,'comment',r.comment,'status',r.status,'createdAt',r.created_at,
                'authorName',COALESCE(p.display_name,'Account unavailable'))::text
            FROM app.review r JOIN rooms room ON room.task_id=r.task_id
            LEFT JOIN app.user_profile p ON p.user_id=r.author_user_id
            WHERE r.mode='forge' AND {{ParticipantPair}} AND {{predicate}}
            ORDER BY r.created_at DESC,r.id DESC LIMIT 20 OFFSET @offset;
            """;
    }

    public const string Visible = """
        SELECT jsonb_build_object('id',r.id,'rating',r.rating,'comment',r.comment,'status',r.status,
            'isOwn',r.author_user_id=@actor,'authorName',COALESCE(p.display_name,'Account unavailable'),
            'createdAt',r.created_at)::text
        FROM app.review r JOIN app.task_assignment a ON a.task_id=r.task_id
        LEFT JOIN app.user_profile p ON p.user_id=r.author_user_id
        WHERE r.task_id=@task AND r.mode='forge'
          AND ((r.author_user_id=a.owner_user_id AND r.subject_user_id=a.solver_user_id)
            OR (r.author_user_id=a.solver_user_id AND r.subject_user_id=a.owner_user_id))
          AND (r.author_user_id=@actor OR (r.subject_user_id=@actor AND r.status='published'))
        ORDER BY r.created_at,r.id;
        """;

    // A recipient can see that feedback awaits moderation, never its unpublished rating/comment.
    public const string PendingReceivedCount = """
        SELECT count(*) FROM app.review r JOIN app.task_assignment a ON a.task_id=r.task_id
        WHERE r.task_id=@task AND r.mode='forge' AND r.subject_user_id=@actor AND r.status='pending'
          AND ((r.author_user_id=a.owner_user_id AND r.subject_user_id=a.solver_user_id)
            OR (r.author_user_id=a.solver_user_id AND r.subject_user_id=a.owner_user_id));
        """;
}
