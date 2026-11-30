namespace PaymentLedger.Domain.Ledger;

public enum LedgerAccount
{
    PspClearing = 1,
    MerchantPayable = 2,
    PlatformAuthFeeRevenue = 3,
    PlatformAlertFeeRevenue = 4
}

public static class LedgerAccountCodes
{
    public static string ToCode(this LedgerAccount account) => account switch
    {
        LedgerAccount.PspClearing => "psp_clearing",
        LedgerAccount.MerchantPayable => "merchant_payable",
        LedgerAccount.PlatformAuthFeeRevenue => "platform_auth_fee_revenue",
        LedgerAccount.PlatformAlertFeeRevenue => "platform_alert_fee_revenue",
        _ => throw new ArgumentOutOfRangeException(nameof(account), account, "Unsupported ledger account.")
    };
}
