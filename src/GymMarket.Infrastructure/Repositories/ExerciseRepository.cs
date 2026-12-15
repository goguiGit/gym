using System.Text.RegularExpressions;
using GymMarket.Application.Interfaces.Repositories;
using GymMarket.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace GymMarket.Infrastructure.Repositories;

public sealed class ExerciseRepository(GymMarketDbContext db) : IExerciseRepository
{
    public async Task<PagedList<ExerciseListItem>> SearchAsync(
        string? name, int? muscleId, int? equipmentId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.Exercises.AsQueryable();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var pattern = "%" + Regex.Replace(name.Trim(), @"[\\%_\[]", @"\$0") + "%";
            query = query.Where(e => EF.Functions.Like(e.Name, pattern, "\\"));
        }
        if (muscleId is { } muscle)
            query = query.Where(e => e.MainMuscleId == muscle || e.SecondaryMuscles.Any(s => s.MuscleId == muscle));
        if (equipmentId is { } equipment)
            query = query.Where(e => e.EquipmentId == equipment);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            // Most imported exercises have no image: by name alone, the first pages are cards without a photo.
            .OrderByDescending(e => e.Media.Any(m => m.Kind == MediaKind.Thumbnail))
            .ThenBy(e => e.Name).ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new ExerciseListItem(
                e.Id,
                e.Name,
                e.MainMuscle == null ? null : e.MainMuscle.Name,
                e.Equipment.Name,
                e.Level,
                e.Language,
                e.Media.Where(m => m.Kind == MediaKind.Thumbnail).Select(m => (int?)m.Id).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PagedList<ExerciseListItem>(items, total, page, pageSize);
    }

    public async Task<ExerciseDetail?> FindDetailAsync(int id, CancellationToken cancellationToken)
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
            .SingleOrDefaultAsync(cancellationToken);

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

    public Task<Exercise?> FindWithMediaAsync(int id, CancellationToken cancellationToken) =>
        db.Exercises
            .Include(e => e.SecondaryMuscles)
            .Include(e => e.Media)
            .AsSplitQuery()
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    public void Add(Exercise exercise) => db.Exercises.Add(exercise);

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        await db.Exercises.Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<HashSet<int>> GetSourceIdsAsync(ExerciseSource source, CancellationToken cancellationToken) =>
        (await db.Exercises
            .Where(e => e.Source == source && e.SourceId != null)
            .Select(e => e.SourceId!.Value)
            .ToListAsync(cancellationToken)).ToHashSet();

    public async Task SaveImportedAsync(Exercise exercise, CancellationToken cancellationToken)
    {
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync(cancellationToken);
        db.ChangeTracker.Clear();
    }

    public Task<MediaContent?> FindMediaContentAsync(int mediaId, CancellationToken cancellationToken) =>
        db.ExerciseMedia
            .Where(m => m.Id == mediaId)
            .Select(m => new MediaContent(m.ContentType, m.Content))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> MediaExistsAsync(int mediaId, CancellationToken cancellationToken) =>
        db.ExerciseMedia.AnyAsync(m => m.Id == mediaId, cancellationToken);
}
