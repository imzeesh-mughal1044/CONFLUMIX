using System.Text.RegularExpressions;

namespace Conflumix.Api;

public static partial class ForgeTaskSkills
{
    public const string CoverageMatchSql = """
        SELECT count(*) FROM app.task_required_skill x WHERE x.task_id=t.id AND
        (x.skill_id=ANY(f.skill_ids) OR x.normalized_name IN (
          SELECT lower(regexp_replace(btrim(s.name),'\s+',' ','g')) FROM ref.skill s WHERE s.id=ANY(f.skill_ids)
          UNION SELECT lower(regexp_replace(btrim(n),'\s+',' ','g')) FROM unnest(f.custom_skills) n))
        """;
    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
    public static string Clean(string value) => Whitespace().Replace(value.Trim(), " ");
    public static string Normalize(string value) => Clean(value).ToLowerInvariant();
    public static bool Valid(TaskWriteInput input)
    {
        var references = input.SkillIds ?? [];
        var custom = input.CustomSkills ?? [];
        return references.Length + custom.Length is >= 1 and <= 12
            && references.All(value => !string.IsNullOrWhiteSpace(value))
            && custom.All(value => !string.IsNullOrWhiteSpace(value) && Clean(value).Length <= 100)
            && references.Select(Normalize).Distinct().Count() == references.Length
            && custom.Select(Normalize).Distinct().Count() == custom.Length;
    }
}
