using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TechagroSyncServices.Shared.Helpers
{
    public static class DescriptionHelper
    {
        // Description length limit in WAPRO Mag
        public const int MaxDescriptionLength = 1000;
        public const string DescriptionHeader = "<h2>Opis produktu</h2>";

        // Removes inline styling (style, cellpadding, cellspacing) and <br/> tags, the content stays the same
        public static string RemoveInlineStyles(string html)
        {
            if (string.IsNullOrEmpty(html))
                return html;

            html = html.Replace("\r", "").Replace("\n", "");
            html = Regex.Replace(html, @"\s(style|cellpadding|cellspacing)\s*=\s*(""[^""]*""|'[^']*')", "", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<br\s*/?>", "", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<table[^>]*>\s*</table>", "", RegexOptions.IgnoreCase);
            return Regex.Replace(html, @"\s{2,}", " ").Trim();
        }

        public static string TruncateHtml(string html, int maxLength)
        {
            if (string.IsNullOrEmpty(html))
                return html;

            // Remove all line breaks and carriage returns
            html = html.Replace("\r", "").Replace("\n", "");

            if (html.Length <= maxLength)
                return html;

            // Find the last safe closing tag before the limit
            int lastLiClose = html.LastIndexOf("</li>", maxLength, StringComparison.OrdinalIgnoreCase);
            int lastPClose = html.LastIndexOf("</p>", maxLength, StringComparison.OrdinalIgnoreCase);
            int lastDivClose = html.LastIndexOf("</div>", maxLength, StringComparison.OrdinalIgnoreCase);
            int lastTrClose = html.LastIndexOf("</tr>", maxLength, StringComparison.OrdinalIgnoreCase);

            // Choose the last valid cutoff point
            int cutoff = Math.Max(Math.Max(lastLiClose, lastPClose), Math.Max(lastDivClose, lastTrClose));
            if (cutoff == -1) cutoff = maxLength;

            // Find actual closing tag length
            string tag = null;
            if (cutoff == lastLiClose) tag = "</li>";
            else if (cutoff == lastPClose) tag = "</p>";
            else if (cutoff == lastDivClose) tag = "</div>";
            else if (cutoff == lastTrClose) tag = "</tr>";

            int cutoffLength = tag?.Length ?? 0;
            if (cutoff + cutoffLength > html.Length)
                cutoffLength = 0;

            string truncated = html.Substring(0, Math.Min(cutoff + cutoffLength, html.Length));

            // Ensure all opened tags are closed properly
            var stack = new Stack<string>();
            var regex = new Regex(@"</?([a-zA-Z0-9]+)[^>]*>");
            foreach (Match match in regex.Matches(truncated))
            {
                if (!match.Value.StartsWith("</"))
                    stack.Push(match.Groups[1].Value);
                else if (stack.Count > 0 && stack.Peek().Equals(match.Groups[1].Value, StringComparison.OrdinalIgnoreCase))
                    stack.Pop();
            }

            // Close any still-open tags, but keep length <= maxLength
            while (stack.Count > 0)
            {
                string closeTag = $"</{stack.Pop()}>";
                if (truncated.Length + closeTag.Length > maxLength)
                    break; // stop if adding would exceed limit
                truncated += closeTag;
            }

            // Final safety: hard cut if still too long
            if (truncated.Length > maxLength)
                truncated = truncated.Substring(0, maxLength);

            return truncated;
        }
    }
}