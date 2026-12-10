namespace DocumentManagement.Api.Models.Enums;

public enum DocumentType { Invoice = 1, CreditNote = 2 }

public enum DocumentStatus { Pending = 1, Approved = 2, Rejected = 3 }

public enum ProcessingStatus { Uploaded = 1, Extracted = 2, ExtractionFailed = 3, Confirmed = 4 }

public enum ApprovalStage { None = 0, Reviewer = 1, Manager = 2, Finance = 3 }

public enum ApprovalDecision { Approved = 1, Rejected = 2 }

public enum DuplicateMatchType { FileHash = 1, InvoiceNumber = 2, VendorAmount = 3 }
