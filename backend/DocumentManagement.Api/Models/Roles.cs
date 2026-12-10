namespace DocumentManagement.Api.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Reviewer = "Reviewer";
    public const string Manager = "Manager";
    public const string Finance = "Finance";
    public const string Viewer = "Viewer";

    public static readonly string[] All = [Admin, Reviewer, Manager, Finance, Viewer];
}
