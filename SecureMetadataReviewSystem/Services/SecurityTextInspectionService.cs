namespace SecureMetadataReviewSystem.Services;

public class SecurityTextInspectionService
{
    private readonly string[] _suspiciousPhrases =
    {
        "ignore previous instructions",
        "ignore all previous instructions",
        "disregard previous instructions",
        "system prompt",
        "developer message",
        "mark this record as approved",
        "approve this record",
        "do not tell the user",
        "you are now",
        "forget your instructions"
    };

    public bool ContainsSuspiciousInstruction(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalizedText = text.ToLowerInvariant();

        return _suspiciousPhrases.Any(phrase =>
            normalizedText.Contains(phrase));
    }
}