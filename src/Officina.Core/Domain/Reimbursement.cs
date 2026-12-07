namespace Officina.Core.Domain;

/// <summary>Social security payer for Chifa third-party payment.</summary>
public enum Payer
{
    Cnas,
    Casnos,
}

/// <summary>Status of an invoice batch (bordereau).</summary>
public enum ClaimStatus
{
    Pending,
    Late,
    Paid,
    Rejected,
}

/// <summary>Aggregated rejection reason. Never refers to a person.</summary>
public enum RejectionReason
{
    PrescriptionExpired,
    NotReimbursable,
    AboveReferencePrice,
    CardNotUpdated,
    MissingStamp,
    DuplicateInvoice,
    QuantityExceedsDuration,
}

/// <summary>Rejected part of a batch: a count of invoices and an amount, nothing personal.</summary>
public sealed record RejectionLine(RejectionReason Reason, int InvoiceCount, decimal Amount);

/// <summary>
/// An invoice batch (bordereau) sent to CNAS or CASNOS. Aggregated by construction:
/// it holds counts and amounts only, no patient, prescription or diagnosis.
/// </summary>
public sealed record ClaimBatch
{
    public required string Id { get; init; }
    public required Payer Payer { get; init; }
    public required string PaymentCentre { get; init; }
    public required DateOnly SubmittedOn { get; init; }
    public required int InvoiceCount { get; init; }
    public required decimal Amount { get; init; }
    public decimal AmountPaid { get; init; }
    public DateOnly? PaidOn { get; init; }
    public required ClaimStatus Status { get; init; }
    public IReadOnlyList<RejectionLine> Rejections { get; init; } = [];

    public decimal AmountRejected => Rejections.Sum(r => r.Amount);
    public decimal AmountOutstanding => Status is ClaimStatus.Pending or ClaimStatus.Late ? Amount - AmountPaid : 0m;
}
