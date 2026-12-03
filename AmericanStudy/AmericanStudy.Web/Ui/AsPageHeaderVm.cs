namespace AmericanStudy.Web.Ui;

public sealed record AsPageHeaderVm(
    string Title, string? Description = null,
    string? Section = null, string? Current = null);
