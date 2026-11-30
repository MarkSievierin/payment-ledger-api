namespace PaymentLedger.Application.Abstractions;

public enum PaymentEventType
{
    Unsupported = 0,
    Authorized = 1,
    Alerted = 2
}

public static class PaymentEventTypeClassifier
{
    public static PaymentEventType Classify(string rawEventType) => rawEventType switch
    {
        "payment.authorized" => PaymentEventType.Authorized,
        "payment.alerted" => PaymentEventType.Alerted,
        _ => PaymentEventType.Unsupported
    };
}
