using System.ComponentModel.DataAnnotations;

namespace DocumentManagement.Api.DTOs;

public record HistoryDto(
    int SubmissionNumber, string Stage, string Decision, string By, string? Comment, DateTime Date);

public record ApprovalStateDto(
    string CurrentStage,
    int SubmissionNumber,
    bool CanSubmit,
    string? SubmitHint,
    bool CanDecide,
    string? DecideHint,
    List<HistoryDto> History,
    bool CanOverride);

public record OverrideRequest(
    [Required] int? SubmissionNumber,
    [Required] string Stage,
    [Required] string Decision,
    [Required, StringLength(900)] string Comment);

// The approver sends back what they were looking at, so stale pages are refused
public record DecisionRequest(
    [Required] int? SubmissionNumber,
    [Required] string Stage,
    [StringLength(1000)] string? Comment);
