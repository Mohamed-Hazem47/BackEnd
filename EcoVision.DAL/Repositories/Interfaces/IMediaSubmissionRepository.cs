using EcoVision.Models.Entities;

namespace EcoVision.DAL.Repositories.Interfaces;

public interface IMediaSubmissionRepository
{
    Task<MediaSubmission?> GetByIdWithDetailsAsync(Guid submissionId, CancellationToken ct = default);
    Task<MediaSubmission?> GetByClientRequestIdAsync(string clientRequestId, CancellationToken ct = default);
    Task<IReadOnlyList<MediaSubmission>> GetByUserAsync(Guid userId, int take = 50, CancellationToken ct = default);
    Task AddAsync(MediaSubmission submission, CancellationToken ct = default);
}
