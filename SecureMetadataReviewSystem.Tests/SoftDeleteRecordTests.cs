using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureMetadataReviewSystem.Controllers;
using SecureMetadataReviewSystem.Data;
using SecureMetadataReviewSystem.Models;
using SecureMetadataReviewSystem.Services;

namespace SecureMetadataReviewSystem.Tests;

public class SoftDeleteRecordTests
{
    [Fact]
    public async Task SoftDeleteRecord_MarksRecordAsDeleted_AndGetRecordReturnsNotFound()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new AppDbContext(options);

        var record = new MetadataRecord
        {
            RawText = "Testtext",
            Status = "NeedsReview",
            CreatedBy = "reviewer1"
        };

        context.MetadataRecords.Add(record);
        await context.SaveChangesAsync();

        var controller = new MetadataRecordsController(
            context,
            new MetadataExtractionService(),
            new SecurityTextInspectionService()
        );

        var deleteResult = await controller.SoftDeleteRecord(
            record.Id,
            new DeleteMetadataRecordRequest
            {
                UserId = "reviewer1"
            }
        );

        Assert.IsType<NoContentResult>(deleteResult);

        var deletedRecord = await context.MetadataRecords
            .IgnoreQueryFilters()
            .SingleAsync(r => r.Id == record.Id);

        Assert.True(deletedRecord.IsDeleted);
        Assert.NotNull(deletedRecord.DeletedAt);

        var getResult = await controller.GetRecord(record.Id);

        Assert.IsType<NotFoundResult>(getResult.Result);

        var auditLog = await context.AuditLogs
            .IgnoreQueryFilters()
            .SingleAsync();

        Assert.Equal("TestUser", auditLog.UserId);
        Assert.Equal("False", auditLog.OldValue);
        Assert.Equal("True", auditLog.NewValue);
    }
}