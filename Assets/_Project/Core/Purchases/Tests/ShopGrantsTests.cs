using System;
using Kturker.UnityBase.Features.Economy;
using NUnit.Framework;

namespace Kturker.UnityBase.Core.Purchases.Tests
{
    // The shop's ledger: a bought row pays once per store transaction, whether it arrives by the purchase event, by a
    // customer info or by both; a consumable from before this install's first launch pays nothing; a one-time row pays
    // once per ledger, by ownership
    public sealed class ShopGrantsTests
    {
        private const string Json =
            "{\"version\":1,\"currency\":{\"name\":\"coins\",\"color\":\"#F9B817\"}," +
            "\"boosters\":[{\"id\":\"bomb\",\"price\":80,\"offer\":\"inRun\",\"start\":0}," +
            "{\"id\":\"shield\",\"price\":120,\"offer\":\"preRun\",\"start\":0}]," +
            "\"shop\":{\"kind\":\"full\",\"rows\":[" +
            "{\"id\":\"starter_pack\",\"usd\":1.99,\"coins\":400,\"boosters\":{\"bomb\":2},\"tag\":90}," +
            "{\"id\":\"remove_ads\",\"usd\":4.99}," +
            "{\"id\":\"bundle_1\",\"usd\":9.99,\"coins\":1000,\"boosters\":{\"bomb\":1,\"shield\":1}}," +
            "{\"id\":\"coins_2\",\"usd\":1.99,\"coins\":300}]}}";

        // FakeRevenueCatGateway.Transaction buys at 2026-10-28 12:00 UTC; the game was first launched two hours before
        private static readonly DateTime FirstLaunch = new DateTime(2026, 10, 28, 10, 0, 0, DateTimeKind.Utc);

        private sealed class Rig
        {
            public readonly MemoryEconomyStore Store = new MemoryEconomyStore();
            public readonly FakePurchases Purchases = new FakePurchases();
            public readonly Economy Economy;
            public readonly ShopGrants Grants;
            public DateTime Now = FirstLaunch;

            public Rig(string json = Json, bool launched = true)
            {
                if (launched) Store.Save(new EconomyState { FirstLaunchUtcTicks = FirstLaunch.Ticks });
                var config = json == null ? null : EconomyConfig.Parse(json);
                Economy = new Economy(config, Store);
                Grants = new ShopGrants(Economy, Purchases, new EconomyShopCatalog(config), () => Now);
                Grants.Initialize();
            }

            public EconomyState State => Store.Load();
        }

        // The real RevenueCatPurchases over the fake gateway, with RevenueCat already started (it answered: nothing bought)
        private static RevenueCatPurchases Granting(out Economy economy, out FakeRevenueCatGateway gateway)
        {
            var store = new MemoryEconomyStore();
            store.Save(new EconomyState { FirstLaunchUtcTicks = FirstLaunch.Ticks });
            var config = EconomyConfig.Parse(Json);
            economy = new Economy(config, store);
            gateway = new FakeRevenueCatGateway();
            var purchases = new RevenueCatPurchases(gateway, new Kturker.UnityBase.Tests.EditMode.FakePreferences(),
                new Kturker.UnityBase.Tests.EditMode.FakeLog(), new Kturker.UnityBase.Tests.EditMode.FakeClock(), "test_key", true);
            purchases.Start();
            var grants = new ShopGrants(economy, purchases, new EconomyShopCatalog(config), () => FirstLaunch);
            grants.Initialize();
            return purchases;
        }

        [Test]
        public void an_unverified_customer_info_pays_nothing_and_the_verified_one_pays_once()
        {
            Granting(out var economy, out var gateway);
            var transaction = FakeRevenueCatGateway.Transaction("t1", "coins_2");

            gateway.Push(new CustomerSnapshot(new string[0], new[] { transaction }, verificationFailed: true));
            Assert.That(economy.Coins, Is.Zero);

            gateway.Push(FakeRevenueCatGateway.Customer(new string[0], transaction));
            gateway.Push(FakeRevenueCatGateway.Customer(new string[0], transaction));
            Assert.That(economy.Coins, Is.EqualTo(300));
        }

        [Test]
        public void a_purchase_answered_unverified_pays_nothing_until_a_verified_customer_info()
        {
            var purchases = Granting(out var economy, out var gateway);
            gateway.Offerings = FakeRevenueCatGateway.Offering("coins_2");
            var transaction = FakeRevenueCatGateway.Transaction("t1", "coins_2");
            gateway.PurchaseReply = FakeRevenueCatGateway.Bought(
                new CustomerSnapshot(new string[0], new[] { transaction }, verificationFailed: true), transaction);

            purchases.PurchaseAsync("coins_2", System.Threading.CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(economy.Coins, Is.Zero);

            gateway.Push(FakeRevenueCatGateway.Customer(new string[0], transaction));
            Assert.That(economy.Coins, Is.EqualTo(300));
        }

        // The purchase result carries the store's id, the customer info RevenueCat's: a purchase whose customer info
        // does not list it yet pays once, when a customer info does
        [Test]
        public void a_purchase_seen_first_without_then_with_its_customer_info_entry_pays_once()
        {
            var purchases = Granting(out var economy, out var gateway);
            gateway.Offerings = FakeRevenueCatGateway.Offering("coins_2");
            gateway.PurchaseReply = FakeRevenueCatGateway.Bought(FakeRevenueCatGateway.Free,
                FakeRevenueCatGateway.Transaction("GPA.3372-1155-8812-40001", "coins_2"));

            purchases.PurchaseAsync("coins_2", System.Threading.CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(economy.Coins, Is.Zero);

            var listed = FakeRevenueCatGateway.Transaction("o1_abc", "coins_2");
            gateway.Push(FakeRevenueCatGateway.Customer(new string[0], listed));
            gateway.Push(FakeRevenueCatGateway.Customer(new string[0], listed));
            Assert.That(economy.Coins, Is.EqualTo(300));
        }

        // An earlier purchase of the same pack (from before this install's first launch, so unpaid) is not taken for
        // the new one while its customer info entry is missing
        [Test]
        public void a_purchase_without_its_customer_info_entry_does_not_pay_an_earlier_one_of_the_product()
        {
            var purchases = Granting(out var economy, out var gateway);
            gateway.Offerings = FakeRevenueCatGateway.Offering("coins_2");
            var earlier = new StoreTransaction("o1_old", "coins_2", FirstLaunch.AddDays(-3));
            gateway.Push(FakeRevenueCatGateway.Customer(new string[0], earlier));
            gateway.PurchaseReply = FakeRevenueCatGateway.Bought(FakeRevenueCatGateway.Customer(new string[0], earlier),
                FakeRevenueCatGateway.Transaction("GPA.1", "coins_2"));

            purchases.PurchaseAsync("coins_2", System.Threading.CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(economy.Coins, Is.Zero);

            gateway.Push(FakeRevenueCatGateway.Customer(new string[0], earlier, FakeRevenueCatGateway.Transaction("o1_new", "coins_2")));
            Assert.That(economy.Coins, Is.EqualTo(300));
        }

        [Test]
        public void a_coin_pack_purchase_grants_its_coins()
        {
            var rig = new Rig();
            rig.Purchases.RaiseProductPurchased(FakeRevenueCatGateway.Transaction("t1", "coins_2"));

            Assert.That(rig.Economy.Coins, Is.EqualTo(300));
            Assert.That(rig.State.GrantedTransactions, Is.EqualTo(new[] { "t1" }));
        }

        [Test]
        public void the_same_transaction_twice_grants_once()
        {
            var rig = new Rig();
            var transaction = FakeRevenueCatGateway.Transaction("t1", "coins_2");
            rig.Purchases.RaiseProductPurchased(transaction);
            rig.Purchases.RaiseTransactionsUpdated(new[] { transaction });
            rig.Purchases.RaiseTransactionsUpdated(new[] { FakeRevenueCatGateway.Transaction("t1", "coins_2") });

            Assert.That(rig.Economy.Coins, Is.EqualTo(300));
            Assert.That(rig.State.GrantedTransactions, Is.EqualTo(new[] { "t1" }));
        }

        [Test]
        public void a_purchase_missed_by_the_event_is_granted_from_the_next_customer_info()
        {
            var rig = new Rig();
            rig.Purchases.RaiseTransactionsUpdated(new[] { FakeRevenueCatGateway.Transaction("t2", "bundle_1") });

            Assert.That(rig.Economy.Coins, Is.EqualTo(1000));
            Assert.That(rig.Economy.Count("bomb"), Is.EqualTo(1));
            Assert.That(rig.Economy.Count("shield"), Is.EqualTo(1));
            Assert.That(rig.State.GrantedTransactions, Is.EqualTo(new[] { "t2" }));
        }

        [Test]
        public void a_purchase_the_store_knew_at_launch_is_granted_on_initialize()
        {
            var store = new MemoryEconomyStore();
            store.Save(new EconomyState { FirstLaunchUtcTicks = FirstLaunch.Ticks });
            var config = EconomyConfig.Parse(Json);
            var economy = new Economy(config, store);
            var purchases = new FakePurchases { Transactions = new[] { FakeRevenueCatGateway.Transaction("t3", "coins_2") } };
            var grants = new ShopGrants(economy, purchases, new EconomyShopCatalog(config), () => FirstLaunch);

            grants.Initialize();

            Assert.That(economy.Coins, Is.EqualTo(300));
            grants.Dispose();
        }

        [Test]
        public void transactions_before_the_first_launch_grant_nothing()
        {
            var rig = new Rig();
            var before = new StoreTransaction("t0", "coins_2", FirstLaunch.AddDays(-3));
            rig.Purchases.RaiseTransactionsUpdated(new[] { before });

            Assert.That(rig.Economy.Coins, Is.EqualTo(0));
            Assert.That(rig.State.GrantedTransactions, Is.Empty, "not written down either");
        }

        [Test]
        public void a_new_install_records_its_first_launch_once()
        {
            var rig = new Rig(launched: false);
            Assert.That(rig.State.FirstLaunchUtcTicks, Is.EqualTo(FirstLaunch.Ticks));

            // A later launch keeps the first one
            var economy = new Economy(EconomyConfig.Parse(Json), rig.Store);
            new ShopGrants(economy, rig.Purchases, new EconomyShopCatalog(economy.Config), () => FirstLaunch.AddDays(5)).Initialize();
            Assert.That(rig.State.FirstLaunchUtcTicks, Is.EqualTo(FirstLaunch.Ticks));
        }

        // The device clock may run ahead of the store's: a purchase made now pays whatever its time says
        [Test]
        public void a_live_purchase_pays_even_with_the_clock_ahead()
        {
            var rig = new Rig();
            rig.Purchases.RaiseProductPurchased(new StoreTransaction("t4", "coins_2", FirstLaunch.AddMinutes(-5)));

            Assert.That(rig.Economy.Coins, Is.EqualTo(300));
        }

        [Test]
        public void restore_does_not_regrant_a_bundle()
        {
            var rig = new Rig();
            var starter = FakeRevenueCatGateway.Transaction("t5", "starter_pack");
            rig.Purchases.RaiseProductPurchased(starter);
            Assert.That((rig.Economy.Coins, rig.Economy.Count("bomb")), Is.EqualTo((400, 2)));

            // A restore brings back the same transaction with the premium entitlement
            rig.Purchases.RaiseTransactionsUpdated(new[] { starter, FakeRevenueCatGateway.Transaction("t6", "remove_ads") });
            Assert.That((rig.Economy.Coins, rig.Economy.Count("bomb")), Is.EqualTo((400, 2)));
        }

        [Test]
        public void remove_ads_grants_no_coins()
        {
            var rig = new Rig();
            rig.Purchases.RaiseProductPurchased(FakeRevenueCatGateway.Transaction("t7", "remove_ads"));

            Assert.That(rig.Economy.Coins, Is.EqualTo(0));
            Assert.That(rig.State.GrantedTransactions, Is.Empty);
        }

        [Test]
        public void a_product_not_in_the_catalog_grants_nothing()
        {
            var rig = new Rig();
            rig.Purchases.RaiseProductPurchased(FakeRevenueCatGateway.Transaction("t8", "coins_6"));
            rig.Purchases.RaiseTransactionsUpdated(new[] { FakeRevenueCatGateway.Transaction("t9", "premium_monthly") });

            Assert.That(rig.Economy.Coins, Is.EqualTo(0));
            Assert.That(rig.State.GrantedTransactions, Is.Empty);
        }

        [Test]
        public void without_an_economy_nothing_is_granted()
        {
            var rig = new Rig(json: null);
            rig.Purchases.RaiseProductPurchased(FakeRevenueCatGateway.Transaction("t1", "coins_2"));

            Assert.That(rig.Economy.Coins, Is.EqualTo(0));
            Assert.That(rig.State.GrantedTransactions, Is.Empty);
        }

        // A one-time row pays by ownership: the customer info lists it and the ledger has no grant for it, whenever it
        // was bought (the first launch's time plays no part)
        [Test]
        public void an_owned_one_time_row_missing_from_the_ledger_pays_once_whatever_its_time()
        {
            var rig = new Rig();
            var starter = new StoreTransaction("t5", "starter_pack", FirstLaunch.AddDays(-30));

            rig.Purchases.RaiseTransactionsUpdated(new[] { starter });
            rig.Purchases.RaiseTransactionsUpdated(new[] { starter });
            rig.Purchases.RaiseProductPurchased(FakeRevenueCatGateway.Transaction("t5b", "starter_pack"));

            Assert.That((rig.Economy.Coins, rig.Economy.Count("bomb")), Is.EqualTo((400, 2)));
            Assert.That(rig.State.GrantedTransactions, Is.EqualTo(new[] { TransactionIds.OneTime("starter_pack"), "t5" }),
                "one grant, by product (with the transaction that brought it)");
        }

        [Test]
        public void a_one_time_id_is_a_hashed_id_of_its_own()
        {
            var id = TransactionIds.OneTime("starter_pack");

            Assert.That(id, Does.Match("^tx:[0-9a-f]{32}$"));
            Assert.That(id, Is.EqualTo(TransactionIds.OneTime("starter_pack")));
            Assert.That(id, Is.Not.EqualTo(TransactionIds.OneTime("no_ads_bundle")));
            Assert.That(id, Does.Not.Contain("starter_pack"));
        }

        // The device clock turned back before the first launch: the ledger already holds the pack, so the customer info
        // that lists it pays nothing again
        [Test]
        public void a_clock_set_back_before_the_first_launch_does_not_pay_a_one_time_row_again()
        {
            var store = new MemoryEconomyStore();
            var held = new EconomyState { Coins = 400 };
            held.GrantedTransactions.Add(TransactionIds.OneTime("starter_pack"));
            store.Save(held);
            var config = EconomyConfig.Parse(Json);
            var economy = new Economy(config, store);
            var purchases = new FakePurchases();
            new ShopGrants(economy, purchases, new EconomyShopCatalog(config), () => FirstLaunch.AddYears(-2)).Initialize();

            purchases.RaiseTransactionsUpdated(new[] { FakeRevenueCatGateway.Transaction("t5", "starter_pack") });

            Assert.That(economy.Coins, Is.EqualTo(400));
            Assert.That(store.Load().GrantedTransactions, Is.EqualTo(new[] { TransactionIds.OneTime("starter_pack") }));
        }

        // A ledger that paid the pack under its store transaction (before one-time rows were paid by ownership) does not
        // pay it again by product
        [Test]
        public void a_one_time_row_paid_under_its_transaction_id_pays_nothing_by_ownership()
        {
            var store = new MemoryEconomyStore();
            var held = new EconomyState { FirstLaunchUtcTicks = FirstLaunch.Ticks, Coins = 400 };
            held.GrantedTransactions.Add("t5");
            store.Save(held);
            var config = EconomyConfig.Parse(Json);
            var economy = new Economy(config, store);
            var purchases = new FakePurchases();
            new ShopGrants(economy, purchases, new EconomyShopCatalog(config), () => FirstLaunch).Initialize();

            purchases.RaiseTransactionsUpdated(new[] { FakeRevenueCatGateway.Transaction("t5", "starter_pack") });

            Assert.That(economy.Coins, Is.EqualTo(400));
            Assert.That(store.Load().GrantedTransactions, Is.EqualTo(new[] { "t5" }));
        }

        // A consumable keeps the first launch's cut: its history from before this install pays nothing
        [Test]
        public void a_consumable_before_the_first_launch_still_pays_nothing_next_to_an_owned_one_time_row()
        {
            var rig = new Rig();
            rig.Purchases.RaiseTransactionsUpdated(new[]
            {
                new StoreTransaction("t0", "coins_2", FirstLaunch.AddDays(-3)),
                new StoreTransaction("t5", "starter_pack", FirstLaunch.AddDays(-3))
            });

            Assert.That(rig.Economy.Coins, Is.EqualTo(400), "the pack only");
            Assert.That(rig.State.GrantedTransactions, Does.Not.Contain("t0"));
        }

        [Test]
        public void dispose_stops_listening()
        {
            var rig = new Rig();
            rig.Grants.Dispose();
            rig.Purchases.RaiseProductPurchased(FakeRevenueCatGateway.Transaction("t1", "coins_2"));

            Assert.That(rig.Economy.Coins, Is.EqualTo(0));
        }
    }
}
