using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureMetadataReviewSystem.Controllers;
using SecureMetadataReviewSystem.Data;
using SecureMetadataReviewSystem.Models;
using SecureMetadataReviewSystem.Services;

namespace SecureMetadataReviewSystem.Tests;

public class MetadataRecordsControllerTests
{
    [Fact]
    public async Task ApproveRecord_ReturnsBadRequest_WhenAnyFieldIsNotReviewed()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(
                databaseName: Guid.NewGuid().ToString()
            )
            .Options;

        await using var context = new AppDbContext(options);

        var record = new MetadataRecord
        {
            RawText = "Testtext",
            Status = "NeedsReview",
            CreatedBy = "reviewer1",
            Fields =
            [
                new MetadataField
                {
                    FieldName = "Title",
                    SuggestedValue = "Röda rummet",
                    FinalValue = "Röda rummet",
                    ReviewStatus = "Reviewed"
                },
                new MetadataField
                {
                    FieldName = "Creator",
                    SuggestedValue = "August Strindberg",
                    FinalValue = "August Strindberg",
                    ReviewStatus = "Pending"
                }
            ]
        };

        context.MetadataRecords.Add(record);
        await context.SaveChangesAsync();

        var controller = new MetadataRecordsController(
            context,
            new MetadataExtractionService(),
            new SecurityTextInspectionService()
        );

        var result = await controller.ApproveRecord(
            record.Id,
            new ApproveMetadataRecordRequest
            {
                UserId = "reviewer1"
            }
        );

        Assert.IsType<BadRequestObjectResult>(
            result.Result
        );

        var savedRecord = await context.MetadataRecords
            .FirstAsync(r => r.Id == record.Id);

        Assert.Equal(
            "NeedsReview",
            savedRecord.Status
        );
    }
}