using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Kturker.UnityBase.Core.Domain;
using Kturker.UnityBase.Core.Preferences;
using Kturker.UnityBase.Core.Update;
using VContainer.Unity;

namespace Kturker.UnityBase.Core.Purchases
{
    // IPurchases over RevenueCat. Start configures the SDK (only when available) and asks for the customer info; the
    // last known premium state is kept in the preferences with the time RevenueCat last confirmed it, so a returning
    // premium user is premium offline too, for PremiumGraceMillis after that time (a Test Store premium from before
    // the shop counts as Remove Ads). Once RevenueCat answers in a session, its answer alone counts. A customer info
    // whose entitlement verification failed grants nothing: not premium, no transactions. The last verified customer
    // info's transactions are kept. A purchase is reported (ProductPurchased) under its customer info entry only, never
    // under the store's transaction id: one its answer does not list yet waits for the customer info that does.
    public sealed class RevenueCatPurchases : IPurchases, IPremiumStatus, IStartable
    {
        public const string PremiumKey = "purchases.premium";
        // Unix milliseconds (invariant text) of RevenueCat's last premium answer; gone while not premium
        public const string PremiumConfirmedKey = "purchases.premium.confirmed";
        // How long the kept premium counts while RevenueCat does not answer (3 days)
        public const long PremiumGraceMillis = 3L * 24 * 60 * 60 * 1000;

        private readonly IRevenueCatGateway gateway;
        private readonly IPreferences preferences;
        private readonly ILog log;
        private readonly IClock clock;
        private readonly string apiKey;
        // The products of the last offering: the SDK can buy only those
        private HashSet<string> offeredIds = new HashSet<string>();
        // RevenueCat's last answer in this session, else the kept flag (with its confirmation time)
        private bool premium;
        private bool answered;
        private long? confirmedAt;
        // Purchases answered without their customer info entry: the product with the entries it had before
        private readonly List<(string ProductId, HashSet<string> Before)> waiting = new List<(string, HashSet<string>)>();

        public RevenueCatPurchases(IRevenueCatGateway gateway, IPreferences preferences, ILog log, IClock clock, string apiKey,
            bool available)
        {
            this.gateway = gateway;
            this.preferences = preferences;
            this.log = log;
            this.clock = clock;
            this.apiKey = apiKey;
            IsAvailable = available;
            premium = preferences.GetBool(PremiumKey, false);
            var kept = preferences.GetString(PremiumConfirmedKey, null);
            confirmedAt = long.TryParse(kept, NumberStyles.Integer, CultureInfo.InvariantCulture, out var at) ? at : (long?)null;
            // A premium flag from a build before the confirmation time has none: stamp it once with now, so the grace
            // period runs from this first start (a present but unreadable time is not replaced)
            if (premium && kept == null)
            {
                confirmedAt = clock.NowMillis;
                preferences.SetString(PremiumConfirmedKey, confirmedAt.Value.ToString(CultureInfo.InvariantCulture));
                preferences.Save();
            }
        }

        public bool IsAvailable { get; }

        // The kept premium stops counting when the grace period ends, even mid-session (no Changed then: readers ask
        // when they decide, e.g. before an ad); a confirmation time ahead of the clock does not count
        public bool IsPremium => answered ? premium : premium && KeptPremiumCounts(clock.NowMillis);
        public IReadOnlyList<StoreTransaction> Transactions { get; private set; } = new StoreTransaction[0];

        public event Action Changed;
        public event Action<StoreTransaction> ProductPurchased;
        public event Action<IReadOnlyList<StoreTransaction>> TransactionsUpdated;

        public void Start()
        {
            Mark();
            if (!IsAvailable)
            {
                log.Warning("Purchases are off (a release build with a Test Store key, or the editor): add your keys to PurchasesConfig");
                return;
            }
            if (PurchasesConfig.IsTestStoreKey(apiKey)) log.Warning("TEST KEYS - replace the keys in PurchasesConfig before you ship");
            gateway.Configure(apiKey, customer => Update(customer));
            RefreshAsync().Forget();
        }

        public bool Owns(string productId) => Transactions.Any(t => t.ProductId == productId);

        public async UniTask<IReadOnlyList<ShopProduct>> ProductsAsync(CancellationToken cancellation)
        {
            if (!IsAvailable) return null;
            var reply = await gateway.OfferingsAsync().AttachExternalCancellation(cancellation);
            if (!reply.IsOk)
            {
                log.Warning($"Could not load the offerings: {reply.Error}");
                return null;
            }
            if (reply.Value == null)
            {
                offeredIds = new HashSet<string>();
                log.Warning("No shop offering: add a 'shop' offering (or mark one current) in the RevenueCat dashboard");
                return null;
            }
            offeredIds = new HashSet<string>(reply.Value.Select(p => p.Id));
            return reply.Value;
        }

        public async UniTask<PurchaseResult> PurchaseAsync(string productId, CancellationToken cancellation)
        {
            if (!IsAvailable) return PurchaseResult.Error(PurchasesKeys.ErrorUnavailable);
            // The shop may have been opened before RevenueCat answered, or the offering changed: ask once more
            if (!offeredIds.Contains(productId)) await ProductsAsync(cancellation);
            if (!offeredIds.Contains(productId)) return PurchaseResult.Error(PurchasesKeys.ErrorPackageUnavailable);
            // The product's entries before this purchase: the purchase is the entry that is not among them
            var before = new HashSet<string>(Transactions.Where(t => t.ProductId == productId).Select(t => t.Id));
            var reply = await gateway.PurchaseAsync(productId).AttachExternalCancellation(cancellation);
            if (!reply.IsOk) return Failed("Purchase", reply.Error);
            // The purchase result carries the store's transaction id, the customer info RevenueCat's ("o1_…") for the same
            // purchase: report the customer info entry only, so both paths name the purchase alike and it is paid once
            // (the SDK's listener may have delivered that customer info before the purchase callback). An answer without
            // it (or unverified: it grants nothing) leaves the purchase waiting for the next customer info that lists it.
            waiting.Add((productId, before));
            if (!Update(reply.Value.Customer)) return PurchaseResult.Success;
            if (waiting.Any(w => ReferenceEquals(w.Before, before)))
                log.Warning($"Purchase of {productId} is not in the customer info yet: the next customer info carries it");
            return PurchaseResult.Success;
        }

        // A restore succeeds only when it brings premium back
        public async UniTask<PurchaseResult> RestoreAsync(CancellationToken cancellation)
        {
            if (!IsAvailable) return PurchaseResult.Error(PurchasesKeys.ErrorUnavailable);
            var reply = await gateway.RestoreAsync().AttachExternalCancellation(cancellation);
            if (!reply.IsOk) return Failed("Restore", reply.Error);
            Update(reply.Value);
            return IsPremium ? PurchaseResult.Success : PurchaseResult.Error(PurchasesKeys.ErrorNothingToRestore);
        }

        private async UniTaskVoid RefreshAsync()
        {
            var reply = await gateway.CustomerInfoAsync();
            if (reply.IsOk) Update(reply.Value);
            else log.Warning($"Could not refresh the customer info: {reply.Error}");
        }

        private PurchaseResult Failed(string what, StoreErrorKind error)
        {
            log.Warning($"{what} failed: {error}");
            return error == StoreErrorKind.Cancelled ? PurchaseResult.Cancelled : PurchaseResult.Error(PurchasesKeys.Error(error));
        }

        // False for a customer info whose verification failed: it grants nothing (premium off, its transactions left out,
        // no TransactionsUpdated); a verified one later brings them
        private bool Update(CustomerSnapshot customer)
        {
            customer = customer ?? CustomerSnapshot.Empty;
            if (customer.VerificationFailed)
            {
                log.Warning("RevenueCat could not verify the customer info: it grants nothing until it does");
                UpdatePremium(false);
                return false;
            }
            Transactions = customer.Transactions;
            UpdatePremium(customer.ActiveEntitlements.Contains(PurchasesConfig.PremiumEntitlement));
            ReportWaiting();
            TransactionsUpdated?.Invoke(Transactions);
            return true;
        }

        // A waiting purchase is its product's newest entry that was not there before it; an entry is reported once (the
        // other waiting purchases count it as there before them)
        private void ReportWaiting()
        {
            for (var i = 0; i < waiting.Count; i++)
            {
                var (productId, before) = waiting[i];
                var bought = Transactions
                    .Where(t => t != null && t.ProductId == productId && !string.IsNullOrEmpty(t.Id) && !before.Contains(t.Id))
                    .OrderByDescending(t => t.PurchasedUtc).FirstOrDefault();
                if (bought == null) continue;
                waiting.RemoveAt(i--);
                foreach (var other in waiting) other.Before.Add(bought.Id);
                ProductPurchased?.Invoke(bought);
            }
        }

        private bool KeptPremiumCounts(long now) =>
            confirmedAt.HasValue && now >= confirmedAt.Value && now - confirmedAt.Value <= PremiumGraceMillis;

        // Every premium answer renews the confirmation time; a free one clears what is kept
        private void UpdatePremium(bool value)
        {
            var was = IsPremium;
            var kept = premium || confirmedAt.HasValue;
            answered = true;
            premium = value;
            if (value)
            {
                confirmedAt = clock.NowMillis;
                preferences.SetBool(PremiumKey, true);
                preferences.SetString(PremiumConfirmedKey, confirmedAt.Value.ToString(CultureInfo.InvariantCulture));
                preferences.Save();
            }
            else if (kept)
            {
                confirmedAt = null;
                preferences.SetBool(PremiumKey, false);
                preferences.Delete(PremiumConfirmedKey);
                preferences.Save();
            }
            if (value == was) return;
            Mark();
            Changed?.Invoke();
        }

        private void Mark() =>
            log.Marker($"CMPOSE_PURCHASES available={(IsAvailable ? "true" : "false")} premium={(IsPremium ? "true" : "false")}");
    }
}
