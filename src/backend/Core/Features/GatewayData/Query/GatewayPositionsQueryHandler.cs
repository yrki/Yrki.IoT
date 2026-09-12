using Contracts.Responses;
using Core.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Core.Features.GatewayData.Query;

public class GatewayPositionsQueryHandler(DatabaseContext db, ILogger<GatewayPositionsQueryHandler> logger)
{
    public async Task<IReadOnlyList<GatewayPositionResponse>> GetPositionsAsync(
        string gatewayId,
        int hours = 24,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug("Querying positions for gateway {GatewayId} over {Hours} hours", gatewayId, hours);

        var since = DateTimeOffset.UtcNow.AddHours(-hours);

        return await db.GatewayPositions
            .AsNoTracking()
            .Where(p => p.GatewayUniqueId == gatewayId && p.Timestamp >= since)
            .OrderBy(p => p.Timestamp)
            .Select(p => new GatewayPositionResponse(
                p.Timestamp,
                p.GatewayUniqueId,
                p.Longitude,
                p.Latitude,
                p.Heading,
                p.DriveBy))
            .ToListAsync(cancellationToken);
    }

    public async Task<GatewayPositionResponse?> GetLatestPositionAsync(
        string gatewayId,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug("Querying latest position for gateway {GatewayId}", gatewayId);

        var result = await db.GatewayPositions
            .AsNoTracking()
            .Where(p => p.GatewayUniqueId == gatewayId)
            .OrderByDescending(p => p.Timestamp)
            .Select(p => new GatewayPositionResponse(
                p.Timestamp,
                p.GatewayUniqueId,
                p.Longitude,
                p.Latitude,
                p.Heading,
                p.DriveBy))
            .FirstOrDefaultAsync(cancellationToken);

        if (result is null)
            logger.LogWarning("No position found for gateway {GatewayId}", gatewayId);

        return result;
    }

    public async Task<IReadOnlyList<GatewayActivityBucketResponse>> GetActivityAsync(
        string gatewayId,
        int hours = 24,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug("Querying activity for gateway {GatewayId} over {Hours} hours", gatewayId, hours);

        var since = DateTimeOffset.UtcNow.AddHours(-hours);

        var timestamps = await db.GatewayPositions
            .AsNoTracking()
            .Where(p => p.GatewayUniqueId == gatewayId && p.Timestamp >= since)
            .Select(p => p.Timestamp)
            .ToListAsync(cancellationToken);

        return timestamps
            .GroupBy(t => new DateTimeOffset(t.Year, t.Month, t.Day, t.Hour, 0, 0, t.Offset))
            .Select(g => new GatewayActivityBucketResponse(g.Key, g.Count()))
            .OrderBy(b => b.Hour)
            .ToList();
    }

    public async Task<IReadOnlyList<GatewayPositionResponse>> GetDriveByPositionsAsync(
        string gatewayId,
        int hours = 24,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug("Querying drive-by positions for gateway {GatewayId} over {Hours} hours", gatewayId, hours);

        var since = DateTimeOffset.UtcNow.AddHours(-hours);

        return await db.GatewayPositions
            .AsNoTracking()
            .Where(p => p.GatewayUniqueId == gatewayId && p.DriveBy && p.Timestamp >= since)
            .OrderBy(p => p.Timestamp)
            .Select(p => new GatewayPositionResponse(
                p.Timestamp,
                p.GatewayUniqueId,
                p.Longitude,
                p.Latitude,
                p.Heading,
                p.DriveBy))
            .ToListAsync(cancellationToken);
    }
}
