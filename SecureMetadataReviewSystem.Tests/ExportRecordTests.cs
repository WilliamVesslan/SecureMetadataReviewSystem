using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureMetadataReviewSystem.Controllers;
using SecureMetadataReviewSystem.Data;
using SecureMetadataReviewSystem.Models;
using SecureMetadataReviewSystem.Services;

namespace SecureMetadataReviewSystem.Tests;

public class ExportRecordTests
{
    [Fact]
    public async Task ExportRecord_ReturnsBadRequest_WhenRecordIsNotApproved()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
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

        var result = await controller.ExportRecord(record.Id);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }
}