using Regneraeven.Core.Maths;
using Regneraeven.Core.Tasks;
using Regneraeven.Core.Topics;
using Regneraeven.Web.Data;

namespace Regneraeven.Web.Models;

public sealed record HomeModel(Profile Profile, List<GameTask> Daily, List<SavedProblem> RecentProblems, int XpThisWeek, int Streak, List<SavedProblem> Homework, DateOnly Today, List<Services.TaskSetView> TaskSets);

/// <summary>"Opgavesæt": the child's open and finished sets, and the form when a grown-up is there.</summary>
public sealed record TaskSetsModel(Profile Profile, List<Services.TaskSetView> Open, List<TaskSet> Finished, bool IsParent)
{
    /// <summary>Rows for "løs N opgaver med …" in the form.</summary>
    public const int TopicRows = 3;
}

public sealed record ProfilesModel(List<Profile> Profiles, Profile? Current);

public sealed class ProfileForm
{
    public string? Name { get; set; }
    public string? Color { get; set; }
    public int Grade { get; set; } = 5;
}

public sealed record StepsModel(string? Input, string? Error, SolveResult? Similar, IReadOnlyList<Topic>? Topics, int Seed);

public sealed record TagCount(string Name, int Count, TopicInfo? Topic);

public sealed record ProblemListModel(List<SavedProblem> Problems, List<TagCount> Tags, string? Query, string? Tag, string? Status, int Total, int OpenHomework, DateOnly Today);

public sealed class ProblemForm
{
    public int? Id { get; set; }
    public string? Text { get; set; }
    public string? Note { get; set; }
    public List<string>? Topics { get; set; }
    public string? OwnTags { get; set; }
    public bool IsHomework { get; set; }
    public DateOnly? DueDate { get; set; }
}

public sealed record ProblemDetailsModel(SavedProblem Problem, bool IsExpression, SolveResult? Solved, string? SolveError, DateOnly Today);

public sealed record GameHubModel(Profile Profile, List<GameTask> Daily, int Streak, List<XpEvent> RecentXp, Dictionary<Topic, int> SolvedByTopic);

public sealed record GameTaskModel(GameTask Entity, MathTask Task, int FullXp, List<GameTask>? Daily);

public sealed record TypingIndexModel(Dictionary<string, int> BestStars, Dictionary<string, int> BestWpm);

public sealed record TypingLessonModel(Regneraeven.Core.Typing.TypingLesson Lesson, string Text, int BestStars);

/// <param name="Owned">Theme and thing ids the child owns (free ones and the foxes of owned themes included).</param>
/// <param name="Refund">Gold given back for the old room's things – shown once (0 = nothing to say).</param>
public sealed record RoomModel(Profile Profile, List<string> Owned, Regneraeven.Core.Room.RoomState State, int Refund);

/// <summary>Tabeller: tables in a row right now, tables that gave XP today and the bonuses already given today.</summary>
public sealed record TablesModel(int InARow, int XpTablesToday, List<int> BonusesToday);
