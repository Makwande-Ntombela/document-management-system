using DocumentManagement.Api.Data;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Services;

public class NotificationService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager)
{
    // Call after the workflow changes the document and before saving,
    // so the decision and its notifications are saved together
    public async Task AddAsync(
        Document document, string actorId, string? comment, CancellationToken cancellationToken)
    {
        var name = $"{document.VendorName} {document.InvoiceNumber}";

        if (document.Status == DocumentStatus.Approved)
        {
            Add(document.UploadedByUserId, document.Id, $"Fully approved: {name}");
        }
        else if (document.Status == DocumentStatus.Rejected)
        {
            Add(document.UploadedByUserId, document.Id, $"Rejected: {name}. Reason: {comment}");
        }
        else
        {
            foreach (var userId in await ApproversFor(document, actorId, cancellationToken))
            {
                Add(userId, document.Id, $"Waiting for your approval: {name}");
            }
        }
    }

    private async Task<List<string>> ApproversFor(
        Document document, string actorId, CancellationToken cancellationToken)
    {
        var stage = document.CurrentApprovalStage;

        string[] roles = stage switch
        {
            ApprovalStage.Reviewer => [Roles.Reviewer],
            ApprovalStage.Manager => [Roles.Manager],
            ApprovalStage.Finance => [Roles.Finance, Roles.Admin],
            _ => []
        };

        // People who approved another stage may not approve this one
        var blocked = await db.ApprovalActions
            .Where(a => a.DocumentId == document.Id &&
                a.Action == ApprovalDecision.Approved &&
                a.ApprovalStage != stage)
            .Select(a => a.UserId)
            .ToListAsync(cancellationToken);

        blocked.Add(actorId);

        var ids = new List<string>();

        foreach (var role in roles)
        {
            var users = await userManager.GetUsersInRoleAsync(role);

            ids.AddRange(users
                .Where(u => !(u.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1)))
                .Select(u => u.Id));
        }

        return ids.Distinct().Except(blocked).ToList();
    }

    private void Add(string userId, Guid documentId, string message) =>
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            DocumentId = documentId,
            Message = message.Length <= 500 ? message : message[..500]
        });
}
