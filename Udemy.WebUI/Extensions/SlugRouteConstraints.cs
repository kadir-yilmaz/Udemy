using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Udemy.WebUI.Extensions
{
    /// <summary>
    /// Bidirectional Base62 encoder/decoder for MongoDB 24-hex ObjectIds (and GUIDs).
    /// </summary>
    public static class Base62Helper
    {
        private const string Base62Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        private static readonly Regex Hex24Regex = new(@"^[0-9a-fA-F]{24}$", RegexOptions.Compiled);

        public static string Encode(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            if (Hex24Regex.IsMatch(input))
            {
                var bytes = Convert.FromHexString(input);
                // Append 0x01 sentinel byte to keep BigInteger positive and preserve exact 12-byte length (including leading zeros)
                var padded = new byte[bytes.Length + 1];
                Buffer.BlockCopy(bytes, 0, padded, 0, bytes.Length);
                padded[bytes.Length] = 0x01;
                return EncodeBigInt(new BigInteger(padded));
            }

            if (Guid.TryParse(input, out var guid))
            {
                var bytes = guid.ToByteArray();
                var positiveBytes = new byte[bytes.Length + 1];
                Buffer.BlockCopy(bytes, 0, positiveBytes, 0, bytes.Length);
                return EncodeBigInt(new BigInteger(positiveBytes));
            }

            return input;
        }

        public static string Decode(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            if (Hex24Regex.IsMatch(input))
                return input.ToLowerInvariant();

            if (Guid.TryParse(input, out var directGuid))
                return directGuid.ToString();

            if (input.Length <= 24 && TryDecodeBigInt(input, out var bigInt))
            {
                var bytes = bigInt.ToByteArray();

                // 12-byte ObjectId with 0x01 sentinel at index 12
                if (bytes.Length == 13 && bytes[12] == 0x01)
                {
                    var objBytes = new byte[12];
                    Buffer.BlockCopy(bytes, 0, objBytes, 0, 12);
                    return Convert.ToHexString(objBytes).ToLowerInvariant();
                }

                // Fallback GUID (16 bytes)
                var guidBytes = new byte[16];
                Buffer.BlockCopy(bytes, 0, guidBytes, 0, Math.Min(bytes.Length, 16));
                return new Guid(guidBytes).ToString();
            }

            return input;
        }

        private static string EncodeBigInt(BigInteger bigInt)
        {
            if (bigInt.IsZero)
                return "0";

            var sb = new StringBuilder();
            while (bigInt > 0)
            {
                bigInt = BigInteger.DivRem(bigInt, 62, out var rem);
                sb.Append(Base62Chars[(int)rem]);
            }
            return sb.ToString();
        }

        private static bool TryDecodeBigInt(string base62, out BigInteger bigInt)
        {
            bigInt = BigInteger.Zero;
            if (string.IsNullOrWhiteSpace(base62))
                return false;

            try
            {
                var multiplier = BigInteger.One;
                for (int i = 0; i < base62.Length; i++)
                {
                    int digit = Base62Chars.IndexOf(base62[i]);
                    if (digit < 0) return false;
                    bigInt += digit * multiplier;
                    multiplier *= 62;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Builds and parses SEO-friendly URLs:
    /// Course:   /{slug}-p-{base62Id}
    /// Category: /{slug}-c-{base62Id}
    /// </summary>
    public static class SlugHelper
    {
        private static readonly Regex ProductPattern = new(@"^(.+)-p-([a-zA-Z0-9\-]+)$", RegexOptions.Compiled);
        private static readonly Regex CategoryPattern = new(@"^(.+)-c-([a-zA-Z0-9\-]+)$", RegexOptions.Compiled);

        public static bool IsProductSlug(string? value)
            => !string.IsNullOrWhiteSpace(value) && ProductPattern.IsMatch(value);

        public static bool IsCategorySlug(string? value)
            => !string.IsNullOrWhiteSpace(value) && CategoryPattern.IsMatch(value);

        public static (string slug, string id) ParseProductSlug(string compositeSlug)
        {
            var match = ProductPattern.Match(compositeSlug);
            if (!match.Success)
                return (compositeSlug, string.Empty);

            return (match.Groups[1].Value, Base62Helper.Decode(match.Groups[2].Value));
        }

        public static (string slug, string id) ParseCategorySlug(string compositeSlug)
        {
            var match = CategoryPattern.Match(compositeSlug);
            if (!match.Success)
                return (compositeSlug, string.Empty);

            return (match.Groups[1].Value, Base62Helper.Decode(match.Groups[2].Value));
        }

        public static string BuildCourseUrl(string? name, string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return "/Home/Courses";

            var cleanSlug = ToSlug(name, "kurs");
            var encodedId = Base62Helper.Encode(id);
            return $"/{cleanSlug}-p-{encodedId}";
        }

        public static string BuildCategoryUrl(string? name, string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return "/Home/Courses";

            var cleanSlug = ToSlug(name, "kategori");
            var encodedId = Base62Helper.Encode(id);
            return $"/{cleanSlug}-c-{encodedId}";
        }

        public static string ToSlug(string? text, string fallback = "kurs")
        {
            if (string.IsNullOrWhiteSpace(text))
                return fallback;

            text = text
                .Replace("İ", "i")
                .Replace("I", "i")
                .ToLowerInvariant()
                .Replace("ı", "i")
                .Replace("ğ", "g")
                .Replace("ü", "u")
                .Replace("ş", "s")
                .Replace("ö", "o")
                .Replace("ç", "c");

            text = Regex.Replace(text, @"[^a-z0-9\s-]", "");
            text = Regex.Replace(text, @"[\s-]+", "-").Trim('-');

            return string.IsNullOrWhiteSpace(text) ? fallback : text;
        }
    }

    public class CourseSlugConstraint : IRouteConstraint
    {
        public bool Match(HttpContext? httpContext, IRouter? route, string routeKey,
            RouteValueDictionary values, RouteDirection routeDirection)
        {
            if (!values.TryGetValue(routeKey, out var value) || value == null)
                return false;

            return SlugHelper.IsProductSlug(value.ToString());
        }
    }

    public class CategorySlugConstraint : IRouteConstraint
    {
        public bool Match(HttpContext? httpContext, IRouter? route, string routeKey,
            RouteValueDictionary values, RouteDirection routeDirection)
        {
            if (!values.TryGetValue(routeKey, out var value) || value == null)
                return false;

            return SlugHelper.IsCategorySlug(value.ToString());
        }
    }
}
