using System.Text.Json;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;

namespace EduHub.MiniApi.Caching;

/// <summary>Result of a cached read: the data plus whether it came from the cache (HIT) or the database (MISS).</summary>
public record CourseListResult(IReadOnlyList<CourseDto> Courses, bool FromCache);

/// <summary>
/// Cache-aside for the course list (slide "Cache danh sách khoá học EduHub").
/// Program.cs registers this class; it receives the repository, the cache and a logger.
/// </summary>
public sealed class CourseService(IEduHubRepository repo, IDistributedCache cache, ILogger<CourseService> logger)
{
    // TODO(bt03-1.2): choose the key (with the "eduhub:" InstanceName prefix the real key becomes
    //                 eduhub:courses:list) and a TTL suited to a list that contains seat counts.
    public const string ListKey = "courses:list";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    public async Task<CourseListResult> GetCoursesAsync(CancellationToken ct = default)
    {
        // TODO(bt03-1.2): cache-aside
        //   1. json = await cache.GetStringAsync(ListKey, ct); if found -> deserialize, FromCache = true (HIT)
        //   2. MISS: courses = await repo.GetCoursesAsync(ct)
        //   3. await cache.SetStringAsync(ListKey, JsonSerializer.Serialize(courses),
        //          new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ... }, ct)
        //   4. return new CourseListResult(courses, FromCache: false)
        // TODO(bt03-1.3): if Redis is down (cache calls throw), log a warning with logger
        //                 and still return the data from the database.
        try
        {
            var json = await cache.GetStringAsync(ListKey, ct);
            if (!string.IsNullOrEmpty(json))
            {
                var cached = JsonSerializer.Deserialize<IReadOnlyList<CourseDto>>(json);
                if (cached is not null)
                    return new CourseListResult(cached, FromCache: true);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable while reading {CacheKey}; falling back to database.", ListKey);
        }

        var courses = await repo.GetCoursesAsync(ct);

        try
        {
            await cache.SetStringAsync(
                ListKey,
                JsonSerializer.Serialize(courses),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheTtl },
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable while writing {CacheKey}; returning database result.", ListKey);
        }

        return new CourseListResult(courses, FromCache: false);
    }

    public async Task InvalidateAsync(CancellationToken ct = default)
    {
        // TODO(bt03-1.3): remove ListKey so the next GET is a MISS. A Redis error must not break the write.
        try
        {
            await cache.RemoveAsync(ListKey, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable while invalidating {CacheKey}.", ListKey);
        }
    }
}
