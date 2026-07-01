using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureMetadataReviewSystem.Data;
using SecureMetadataReviewSystem.Models;
using SecureMetadataReviewSystem.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace SecureMetadataReviewSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MetadataRecordsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly MetadataExtractionService _metadataExtractionService;
    private readonly SecurityTextInspectionService _securityTextInspectionService;

    public MetadataRecordsController(
        AppDbContext context,
        MetadataExtractionService metadataExtractionService,
        SecurityTextInspectionService securityTextInspectionService)
    {
        _context = context;
        _metadataExtractionService = metadataExtractionService;
        _securityTextInspectionService = securityTextInspectionService;
    }
    private string GetCurrentUserId()
    {
        if (User?.Identity?.IsAuthenticated != true)
        {
            return "TestUser";
        }

        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "UnknownUser";
    }

    [HttpPost]
    public async Task<ActionResult<MetadataRecord>> CreateRecord(CreateMetadataRecordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RawText))
        {
            return BadRequest("RawText cannot be empty.");
        }

        var hasSuspiciousInstruction =
            _securityTextInspectionService.ContainsSuspiciousInstruction(request.RawText);

        var record = new MetadataRecord
        {
            RawText = request.RawText,
            Status = "NeedsReview",
            CreatedBy = request.CreatedBy ?? "system",
            HasSuspiciousInstruction = hasSuspiciousInstruction
        };

        var extractedFields = _metadataExtractionService.ExtractFields(request.RawText);

        foreach (var field in extractedFields)
        {
            record.Fields.Add(field);
        }

        _context.MetadataRecords.Add(record);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetRecord), new { id = record.Id }, record);
    }

    [HttpGet]
    public async Task<ActionResult<List<MetadataRecord>>> GetRecords()
    {
        var records = await _context.MetadataRecords
            .Include(record => record.Fields)
            .Where(record => !record.IsDeleted)
            .OrderByDescending(record => record.CreatedAt)
            .ToListAsync();

        return records;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MetadataRecord>> GetRecord(int id)
    {
        var record = await _context.MetadataRecords
            .Include(r => r.Fields)
            .Include(r => r.AuditLogs)
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        if (record == null)
        {
            return NotFound();
        }

        return record;
    }

    [HttpPut("{recordId}/fields/{fieldId}")]
    [Authorize(Roles = "Reviewer,Administrator")]
    public async Task<ActionResult<MetadataField>> UpdateField(
        int recordId,
        int fieldId,
        UpdateMetadataFieldRequest request)
    {
        var field = await _context.MetadataFields
            .FirstOrDefaultAsync(f => f.Id == fieldId && f.MetadataRecordId == recordId);

        if (field == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.FinalValue))
        {
            return BadRequest("FinalValue cannot be empty.");
        }

        var oldValue = field.FinalValue;

        field.FinalValue = request.FinalValue;
        field.ReviewStatus = request.ReviewStatus ?? "Reviewed";

        var auditLog = new AuditLog
        {
            MetadataRecordId = recordId,
            UserId = GetCurrentUserId(),
            Action = "UpdatedField",
            FieldName = field.FieldName,
            OldValue = oldValue,
            NewValue = field.FinalValue
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        return field;
    }

    [HttpPost("{id}/approve")]
    [Authorize(Roles = "Reviewer,Administrator")]
    public async Task<ActionResult<MetadataRecord>> ApproveRecord(
        int id,
        ApproveMetadataRecordRequest request)
    {
        var record = await _context.MetadataRecords
            .Include(r => r.Fields)
            .Include(r => r.AuditLogs)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            return NotFound();
        }
        if (record.Fields.Any(field => field.ReviewStatus != "Reviewed"))
        {
            return BadRequest(
                "All metadata fields must be reviewed before the record can be approved."
            );
        }

        if (record.HasSuspiciousInstruction && !record.SecurityReviewed)
        {
            return BadRequest(
                "Record contains suspicious instruction-like text and must be security reviewed before approval."
            );
        }

        var oldStatus = record.Status;

        record.Status = "Approved";

        var auditLog = new AuditLog
        {
            MetadataRecordId = record.Id,
            UserId = GetCurrentUserId(),
            Action = "ApprovedRecord",
            FieldName = "Status",
            OldValue = oldStatus,
            NewValue = record.Status
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        return record;
    }

    [HttpGet("{id}/export")]
    [Authorize(Roles = "Reviewer,Administrator")]
    public async Task<ActionResult<ExportMetadataRecordResponse>> ExportRecord(int id)
    {
        var record = await _context.MetadataRecords
            .Include(r => r.Fields)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        if (record.Status != "Approved")
        {
            return BadRequest("Record must be approved before export.");
        }

        var response = new ExportMetadataRecordResponse
        {
            RecordId = record.Id,
            ExportedAt = DateTime.UtcNow,
            ReviewStatus = record.Status,
            Metadata = record.Fields.ToDictionary(
                field => field.FieldName,
                field => field.FinalValue
            )
        };

        return response;
    }
    [HttpPost("{id}/security-review")]
    [Authorize(Roles = "SecurityReviewer,Administrator")]
    public async Task<ActionResult<MetadataRecord>> SecurityReviewRecord(
    int id,
    SecurityReviewRequest request)
    {
        var record = await _context.MetadataRecords
            .Include(r => r.Fields)
            .Include(r => r.AuditLogs)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        if (!record.HasSuspiciousInstruction)
        {
            return BadRequest("Record has not been flagged for suspicious content.");
        }

        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            return BadRequest("UserId is required.");
        }

        record.SecurityReviewed = true;
        record.SecurityReviewedBy = request.UserId;
        record.SecurityReviewedAt = DateTime.UtcNow;

        var auditLog = new AuditLog
        {
            MetadataRecordId = record.Id,
            UserId = GetCurrentUserId(),
            Action = "SecurityReviewedRecord",
            FieldName = "SecurityReviewed",
            OldValue = "False",
            NewValue = "True"
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        return record;
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> SoftDeleteRecord(
    int id,
    DeleteMetadataRecordRequest request)
    {
        var record = await _context.MetadataRecords
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        if (record.IsDeleted)
        {
            return BadRequest("Record is already deleted.");
        }

        record.IsDeleted = true;
        record.DeletedAt = DateTime.UtcNow;

        var auditLog = new AuditLog
        {
            MetadataRecordId = record.Id,
            UserId = GetCurrentUserId(),
            Action = "DeletedRecord",
            FieldName = "IsDeleted",
            OldValue = "False",
            NewValue = "True"
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public class CreateMetadataRecordRequest
{
    public string RawText { get; set; } = string.Empty;

    public string? CreatedBy { get; set; }
}

public class UpdateMetadataFieldRequest
{
    public string FinalValue { get; set; } = string.Empty;

    public string? ReviewStatus { get; set; }

    public string? UserId { get; set; }
}

public class ApproveMetadataRecordRequest
{
    public string? UserId { get; set; }
}

public class ExportMetadataRecordResponse
{
    public int RecordId { get; set; }

    public DateTime ExportedAt { get; set; }

    public string ReviewStatus { get; set; } = string.Empty;

    public Dictionary<string, string> Metadata { get; set; } = new();
}
public class SecurityReviewRequest
{
    public string UserId { get; set; } = string.Empty;
}

public class DeleteMetadataRecordRequest
{
    public string? UserId { get; set; }
}