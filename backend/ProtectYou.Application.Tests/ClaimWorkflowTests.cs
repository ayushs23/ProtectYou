using ProtectYou.Application.Claims;
using ProtectYou.Domain.Claims;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProtectYou.Infrastructure.Persistence;

namespace ProtectYou.Application.Tests;

public sealed class ClaimWorkflowTests
{
    [Fact]
    public async Task CreateAsync_RegistersClaimProcessAndAuditEntry()
    {
        var repository = new MemoryClaimRepository();
        var service = new ClaimService(repository);

        var result = await service.CreateAsync(
            new CreateClaimRequest("Maya Chen", "PL-558219", "Motor", "Singapore", "Rear impact.", 4500m, null),
            "adjuster@protectyou.local",
            CancellationToken.None);

        Assert.Equal(ClaimStatus.Open, result.Claim.Status);
        Assert.StartsWith("PY-", result.Claim.ClaimNumber);
        Assert.Contains(result.Processes, process => process.Name == "Claim registered");
        Assert.Contains(result.AuditEntries, entry => entry.Action == "Claim created");
    }

    [Fact]
    public async Task CreateAsync_RejectsNegativeLiabilityWithoutPersisting()
    {
        var repository = new MemoryClaimRepository();
        var service = new ClaimService(repository);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(
            new CreateClaimRequest("Maya Chen", "PL-558219", "Motor", "Singapore", "Rear impact.", -1m, null),
            "adjuster@protectyou.local",
            CancellationToken.None));

        Assert.Empty(repository.Claims);
    }

    [Fact]
    public async Task ArchiveAsync_RetainsAuditHistoryAndExcludesClaimFromDashboard()
    {
        var repository = new MemoryClaimRepository();
        var service = new ClaimService(repository);
        var created = await service.CreateAsync(
            new CreateClaimRequest("Maya Chen", "PL-558219", "Motor", "Singapore", "Rear impact.", 4500m, null),
            "adjuster@protectyou.local",
            CancellationToken.None);

        await service.DeleteAsync(created.Claim.Id, "adjuster@protectyou.local", CancellationToken.None);

        Assert.Contains(repository.ArchivedClaims, claim =>
            claim.AuditEntries.Any(entry => entry.Action == "Claim archived"));
        Assert.Equal(0, (await service.GetDashboardAsync(CancellationToken.None)).TotalClaims);
    }

    [Fact]
    public async Task AttachmentService_RejectsUnsupportedFilesBeforeStorage()
    {
        var repository = new MemoryClaimRepository();
        var storage = new MemoryAttachmentStorage();
        var service = new AttachmentService(repository, storage);
        var claim = Claim.Create("PY-26-100184", "Maya Chen", "PL-558219", "Motor", "Singapore", "Rear impact.", 4500m, null);
        await repository.AddAsync(claim, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync(
            claim.Id, "payload.exe", "application/octet-stream", 8, new MemoryStream(new byte[] { 1 }),
            "adjuster@protectyou.local", CancellationToken.None));

        Assert.Equal(0, storage.SaveCount);
    }

    [Fact]
    public async Task MessagingService_RecordsPartnerConversationAndAudit()
    {
        var repository = new MemoryClaimRepository();
        var claim = Claim.Create("PY-26-100184", "Maya Chen", "PL-558219", "Motor", "Singapore", "Rear impact.", 4500m, null);
        claim.AssignRepairer("RapidFix Auto");
        await repository.AddAsync(claim, CancellationToken.None);
        var service = new ClaimMessagingService(repository);

        await service.SendAsync(
            claim.Id, new SendMessageRequest(" Estimate is ready. "), "RapidFix Auto", "Partner", CancellationToken.None);

        Assert.Equal("Estimate is ready.", Assert.Single(claim.Messages).Body);
        Assert.Contains(claim.AuditEntries, entry => entry.Action == "Message sent");
    }

    [Fact]
    public async Task UpdateAsync_PersistsClaimAndAppendsAuditUsingSqlite()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ClaimsDbContext>().UseSqlite(connection).Options;
        await using var dbContext = new ClaimsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var service = new ClaimService(new ClaimRepository(dbContext));
        var created = await service.CreateAsync(
            new CreateClaimRequest("Maya Chen", "PL-558219", "Motor", "Singapore", "Rear impact.", 4500m, null),
            "adjuster@protectyou.local",
            CancellationToken.None);

        var updated = await service.UpdateAsync(
            created.Claim.Id,
            new UpdateClaimRequest("Maya Chen", "PL-558219", "Motor", "Singapore", "Estimate received.", 4700m, null),
            "adjuster@protectyou.local",
            CancellationToken.None);

        Assert.Equal("Estimate received.", updated.Claim.Description);
        Assert.Contains(updated.AuditEntries, entry => entry.Action == "Claim updated");
        Assert.Equal(2, await dbContext.Set<ClaimAudit>().CountAsync());
    }

    [Fact]
    public async Task MessagingService_HidesClaimsFromUnassignedPartner()
    {
        var repository = new MemoryClaimRepository();
        var claim = Claim.Create("PY-26-100184", "Maya Chen", "PL-558219", "Motor", "Singapore", "Rear impact.", 4500m, null);
        claim.AssignRepairer("RapidFix Auto");
        await repository.AddAsync(claim, CancellationToken.None);
        var service = new ClaimMessagingService(repository);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SendAsync(
            claim.Id, new SendMessageRequest("Can I access this claim?"), "Other Repairs", "Partner",
            CancellationToken.None));

        Assert.Empty(claim.Messages);
    }

    private sealed class MemoryClaimRepository : IClaimRepository
    {
        public List<Claim> Claims { get; } = [];
        public IEnumerable<Claim> ArchivedClaims => Claims.Where(claim => claim.IsDeleted);

        public Task<IReadOnlyList<Claim>> ListAsync(ClaimQuery query, CancellationToken cancellationToken)
        {
            IEnumerable<Claim> result = Claims.Where(claim => !claim.IsDeleted);
            if (query.Status.HasValue)
                result = result.Where(claim => claim.Status == query.Status);
            if (!string.IsNullOrWhiteSpace(query.Search))
                result = result.Where(claim => claim.ClaimNumber.Contains(query.Search, StringComparison.OrdinalIgnoreCase));
            result = query.NewestFirst
                ? result.OrderByDescending(claim => claim.OpenedAtUtc)
                : result.OrderBy(claim => claim.OpenedAtUtc);
            return Task.FromResult<IReadOnlyList<Claim>>(result.Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize).ToArray());
        }

        public Task<IReadOnlyList<Claim>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Claim>>(Claims.Where(claim => !claim.IsDeleted).ToArray());

        public async Task<int> CountAsync(ClaimQuery query, CancellationToken cancellationToken) =>
            (await ListAsync(query with { Page = 1, PageSize = int.MaxValue }, cancellationToken)).Count;

        public Task<Claim?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Claims.SingleOrDefault(claim => claim.Id == id && !claim.IsDeleted));

        public Task AddAsync(Claim claim, CancellationToken cancellationToken)
        {
            Claims.Add(claim);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MemoryAttachmentStorage : IAttachmentStorage
    {
        public int SaveCount { get; private set; }

        public Task<StoredAttachment> SaveAsync(
            Guid claimId, string originalFileName, Stream content, CancellationToken cancellationToken)
        {
            SaveCount++;
            return Task.FromResult(new StoredAttachment($"{claimId:N}/file.bin"));
        }

        public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken) =>
            Task.FromResult<Stream>(new MemoryStream());

    }
}
