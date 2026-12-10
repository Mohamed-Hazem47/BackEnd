using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class MediaSubmissionRepository : IMediaSubmissionRepository
{
    private readonly EcoVisionDbContext _context;

    public MediaSubmissionRepository(EcoVisionDbContext context) => _context = context;

    public Task<MediaSubmission?> GetByIdWithDetailsAsync(Guid submissionId, CancellationToken ct = default)
        => _context.MediaSubmissions
            .AsNoTracking()
            .Include(s => s.DetectedActivities)
            .Include(s => s.CarbonCalculations)
                .ThenInclude(c => c.Factor)
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId, ct);

    public Task<MediaSubmission?> GetByClientRequestIdAsync(string clientRequestId, CancellationToken ct = default)
        => _context.MediaSubmissions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ClientRequestId == clientRequestId, ct);

    public async Task<IReadOnlyList<MediaSubmission>> GetByUserAsync(
        Guid userId, int take = 50, CancellationToken ct = default)
        => await _context.MediaSubmissions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.SubmittedAt)
            .Take(take)
            .Include(s => s.DetectedActivities)
            .ToListAsync(ct);

    public async Task AddAsync(MediaSubmission submission, CancellationToken ct = default)
        => await _context.MediaSubmissions.AddAsync(submission, ct);
}
