namespace CodeLens.Web.Models;

/// <summary>What is kept in the browser so that a reload does not lose it.</summary>
/// <param name="LessonId">The example or exercise being worked on, if any.</param>
public sealed record SavedWork(string Source, string? LessonId);
