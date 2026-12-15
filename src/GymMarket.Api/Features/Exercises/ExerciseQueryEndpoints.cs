using System.Text.RegularExpressions;
using GymMarket.Infrastructure;
using GymMarket.Api.Features.Lookups;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Api.Features.Exercises;

public static class ExerciseQueryEndpoints
{
    public const int PageSize = 20;

    public static void MapExerciseQueryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/exercises", SearchAsync);
        app.MapGet("/api/exercises/{id:int}", async (int id, GymMarketDbContext db) =>
            await LoadDetailAsync(db, id) is { } detail ? Results.Ok(detail) : Results.NotFound());
    }

    private static async Task<PagedResult<ExerciseListItem>> SearchAsync(
        GymMarketDbContext db, string? q, int? muscleId, int? equipmentId, int page = 1)
    {
        page = Math.Clamp(page, 1, int.MaxValue / PageSize);
        var query = db.Exercises.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = "%" + Regex.Replace(q.Trim(), @"[\\%_\[]", @"\$0") + "%";
            query = query.Where(e => EF.Functions.Like(e.Name, pattern, "\\"));
        }
        if (muscleId is { } muscle)
            query = query.Where(e => e.MainMuscleId == muscle || e.SecondaryMuscles.Any(s => s.MuscleId == muscle));
        if (equipmentId is { } equipment)
            query = query.Where(e => e.EquipmentId == equipment);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(e => e.Name).ThenBy(e => e.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(e => new ExerciseListItem(
                e.Id,
                e.Name,
                e.MainMuscle == null ? null : e.MainMuscle.Name,
                e.Equipment.Name,
                e.Level,
                e.Language,
                e.Media.Where(m => m.Kind == MediaKind.Thumbnail).Select(m => (int?)m.Id).FirstOrDefault()))
            .ToListAsync();

        return new PagedResult<ExerciseListItem>(items, total, page, PageSize);
    }

    public static async Task<ExerciseDetail?> LoadDetailAsync(GymMarketDbContext db, int id)
    {
        var row = await db.Exercises
            .Where(e => e.Id == id)
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.Description,
                e.Language,
                MainMuscle = e.MainMuscle == null ? null : new LookupItem(e.MainMuscle.Id, e.MainMuscle.Name),
                Secondary = e.SecondaryMuscles.OrderBy(s => s.Muscle.Name).Select(s => new LookupItem(s.Muscle.Id, s.Muscle.Name)).ToList(),
                Equipment = new LookupItem(e.Equipment.Id, e.Equipment.Name),
                e.Level,
                Provenance = new ProvenanceInfo(e.Source, e.SourceUrl, e.License, e.LicenseAuthor),
                Media = e.Media.OrderBy(m => m.SortOrder).ThenBy(m => m.Id)
                    .Select(m => new { m.Kind, Info = new MediaInfo(m.Id, m.License, m.LicenseAuthor, m.SourceUrl) })
                    .ToList(),
            })
            .AsSplitQuery()
            .SingleOrDefaultAsync();

        if (row is null) return null;

        return new ExerciseDetail(
            row.Id,
            row.Name,
            row.Description,
            row.Language,
            row.MainMuscle,
            row.Secondary,
            row.Equipment,
            row.Level,
            row.Media.Where(m => m.Kind == MediaKind.Photo).Select(m => m.Info).ToList(),
            row.Media.FirstOrDefault(m => m.Kind == MediaKind.Gif)?.Info,
            row.Media.FirstOrDefault(m => m.Kind == MediaKind.Thumbnail)?.Info.Id,
            row.Provenance);
    }
}
