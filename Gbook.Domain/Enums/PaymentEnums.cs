namespace PooshakAhmadi.Domain.Enums;

public enum PaymentTransactionStatus
{
    Created = 1,
    Requesting = 2,
    Redirected = 3,
    VerificationPending = 4,
    Verifying = 5,
    Verified = 6,
    Completed = 7,
    Failed = 8,
    Cancelled = 9,
    Expired = 10,
    RequiresReview = 11,
    Reversed = 12
}

public enum PaymentTransactionEventType
{
    Created = 1,
    RequestSent = 2,
    AuthorityIssued = 3,
    Redirected = 4,
    CallbackReceived = 5,
    VerificationRequested = 6,
    VerificationResult = 7,
    Verified = 8,
    StockCommitted = 9,
    StockReleased = 10,
    Completed = 11,
    Failed = 12,
    Cancelled = 13,
    Expired = 14,
    InquiryRequested = 15,
    InquiryResult = 16,
    ReviewRequired = 17,
    Recovered = 18,
    DuplicateCallback = 19,
    Reversed = 20
}

public enum PaymentActorType
{
    System = 1,
    Customer = 2,
    Administrator = 3,
    Gateway = 4
}
