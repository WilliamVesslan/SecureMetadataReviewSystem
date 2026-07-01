using Microsoft.AspNetCore.Authorization;
using SecureMetadataReviewSystem.Controllers;

namespace SecureMetadataReviewSystem.Tests;

public class ControllerAuthorizationTests
{
    [Fact]
    public void MetadataRecordsController_RequiresAuthorization()
    {
        var authorizeAttribute = typeof(MetadataRecordsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorizeAttribute);
    }
    [Fact]
    public void ApproveRecord_RequiresReviewerOrAdministratorRole()
    {
        var method = typeof(MetadataRecordsController)
            .GetMethod("ApproveRecord");

        var authorizeAttribute = method!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .SingleOrDefault();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal("Reviewer,Administrator", authorizeAttribute.Roles);
    }
    [Fact]
    public void SecurityReviewRecord_RequiresSecurityReviewerOrAdministratorRole()
    {
        var method = typeof(MetadataRecordsController)
            .GetMethod("SecurityReviewRecord");

        var authorizeAttribute = method!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .SingleOrDefault();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal("SecurityReviewer,Administrator", authorizeAttribute.Roles);
    }
    [Fact]
    public void ExportRecord_RequiresReviewerOrAdministratorRole()
    {
        var method = typeof(MetadataRecordsController)
            .GetMethod("ExportRecord");

        var authorizeAttribute = method!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .SingleOrDefault();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal("Reviewer,Administrator", authorizeAttribute.Roles);
    }
    [Fact]
    public void SoftDeleteRecord_RequiresAdministratorRole()
    {
        var method = typeof(MetadataRecordsController)
            .GetMethod("SoftDeleteRecord");

        var authorizeAttribute = method!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .SingleOrDefault();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal("Administrator", authorizeAttribute.Roles);
    }
    [Fact]
    public void UpdateField_RequiresReviewerOrAdministratorRole()
    {
        var method = typeof(MetadataRecordsController)
            .GetMethod("UpdateField");

        var authorizeAttribute = method!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .SingleOrDefault();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal("Reviewer,Administrator", authorizeAttribute.Roles);
    }
}