using System.Collections.Generic;

namespace Kturker.UnityBase.Core.Purchases
{
    // RevenueCat's customer info as the gateway reads it: the active entitlement ids, every non-subscription
    // transaction (one-time and consumable products, oldest first as RevenueCat lists them) and whether RevenueCat's
    // entitlement verification (Trusted Entitlements) failed for this customer info
    public sealed class CustomerSnapshot
    {
        public static readonly CustomerSnapshot Empty = new CustomerSnapshot(new string[0], new StoreTransaction[0]);

        public CustomerSnapshot(IReadOnlyCollection<string> activeEntitlements, IReadOnlyList<StoreTransaction> transactions,
            bool verificationFailed = false)
        {
            ActiveEntitlements = activeEntitlements ?? new string[0];
            Transactions = transactions ?? new StoreTransaction[0];
            VerificationFailed = verificationFailed;
        }

        public IReadOnlyCollection<string> ActiveEntitlements { get; }
        public IReadOnlyList<StoreTransaction> Transactions { get; }
        public bool VerificationFailed { get; }
    }
}
