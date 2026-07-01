using Microsoft.EntityFrameworkCore;
using SecureMetadataReviewSystem.Controllers;
using SecureMetadataReviewSystem.Data;
using SecureMetadataReviewSystem.Models;
using SecureMetadataReviewSystem.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace SecureMetadataReviewSystem.Tests;

public class UpdateFieldAuditLogTests
{
    [Fact]
    public async Task UpdateField_ChangesValue_AndCreatesAuditLog()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new AppDbContext(options);

        var record = new MetadataRecord
        {
            RawText = "Strindberg, August",
            Status = "NeedsReview",
            CreatedBy = "reviewer1",
            Fields =
            [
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

        var field = record.Fields.Single();

        var controller = new MetadataRecordsController(
            context,
            new MetadataExtractionService(),
            new SecurityTextInspectionService()
        );

        await controller.UpdateField(
            record.Id,
            field.Id,
            new UpdateMetadataFieldRequest
            {
                FinalValue = "Johan August Strindberg",
                ReviewStatus = "Reviewed",
                UserId = "reviewer1"
            }
        );

        var savedField = await context.MetadataFields
            .SingleAsync(f => f.Id == field.Id);

        Assert.Equal(
            "Johan August Strindberg",
            savedField.FinalValue
        );

        Assert.Equal(
            "Reviewed",
            savedField.ReviewStatus
        );

        var auditLog = await context.AuditLogs
            .SingleAsync(log =>
                log.MetadataRecordId == record.Id &&
                log.Action == "UpdatedField"
            );

        Assert.Equal("TestUser", auditLog.UserId);
        Assert.Equal("Creator", auditLog.FieldName);
        Assert.Equal("August Strindberg", auditLog.OldValue);
        Assert.Equal("Johan August Strindberg", auditLog.NewValue);
    }
    [Fact]
    public async Task UpdateField_UsesAuthenticatedUserId_InAuditLog()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new AppDbContext(options);

        var record = new MetadataRecord
        {
            RawText = "Test metadata",
            Status = "Draft",
            CreatedBy = "system",
            CreatedAt = DateTime.UtcNow,
            Fields =
            [
                new MetadataField
            {
                FieldName = "Title",
                SuggestedValue = "Old title",
                FinalValue = "Old title",
                Confidence = 0.9,
                ReviewStatus = "Pending"
            }
            ]
        };

        context.MetadataRecords.Add(record);
        await context.SaveChangesAsync();

        var controller = new MetadataRecordsController(
            context,
            new MetadataExtractionService(),
            new SecurityTextInspectionService());

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(
                    new ClaimsIdentity(
                        [
                            new Claim(ClaimTypes.NameIdentifier, "authenticated-user-123")
                        ],
                        "TestAuthentication"))
            }
        };

        var field = record.Fields.Single();

        var request = new UpdateMetadataFieldRequest
        {
            FinalValue = "New title",
            ReviewStatus = "Reviewed",
            UserId = "fake-client-user"
        };

        await controller.UpdateField(record.Id, field.Id, request);

        var auditLog = await context.AuditLogs.SingleAsync();

        Assert.Equal("authenticated-user-123", auditLog.UserId);
        Assert.NotEqual("fake-client-user", auditLog.UserId);
    }
}