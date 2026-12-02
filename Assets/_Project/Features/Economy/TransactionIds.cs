using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Kturker.UnityBase.Features.Economy
{
    // The wallet's ledger ids that are not a store transaction's own id
    public static class TransactionIds
    {
        private const string Prefix = "tx:";
        private const string OneTimeSalt = "cmpose-own:";

        // A one-time product's id (ShopProducts.IsOneTime): "tx:" + the first 32 lowercase hex digits of SHA-256 over the
        // UTF-8 of "cmpose-own:" + its product id. It is paid once per ledger, whichever transaction brings it
        public static string OneTime(string productId)
        {
            if (productId == null) throw new ArgumentNullException(nameof(productId));
            return Prefix + Sha256Hex(OneTimeSalt + productId, 32);
        }

        // The first `digits` (even, at most 64) lowercase hex digits of SHA-256 over the UTF-8 of text
        private static string Sha256Hex(string text, int digits)
        {
            byte[] digest;
            using (var sha = SHA256.Create()) digest = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var builder = new StringBuilder(digits);
            for (var i = 0; i < digits / 2; i++) builder.Append(digest[i].ToString("x2", CultureInfo.InvariantCulture));
            return builder.ToString();
        }
    }
}
