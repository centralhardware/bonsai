using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Bonsai.Areas.Admin.Logic.Changesets;

/// <summary>
/// Word-by-word diff of two HTML fragments, for any alphabet.
/// HtmlDiff compares non-latin words char by char, especially when they are encoded as HTML entities by Razor.
/// </summary>
public static class WordDiff
{
    private static readonly Regex PartRegex = new(@"<[^>]*>|[^<]+", RegexOptions.Compiled);
    private static readonly Regex WordRegex = new(@"\w+|\s+|[^\w\s]", RegexOptions.Compiled);

    /// <summary>
    /// Returns the new fragment with removed words wrapped in DEL and added words wrapped in INS.
    /// </summary>
    public static string Build(string oldHtml, string newHtml)
    {
        var a = Tokenize(oldHtml);
        var b = Tokenize(newHtml);

        // lengths of the longest common subsequences of all suffixes
        var lcs = new int[a.Count + 1, b.Count + 1];
        for (var i = a.Count - 1; i >= 0; i--)
            for (var j = b.Count - 1; j >= 0; j--)
                lcs[i, j] = a[i] == b[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);

        var result = new StringBuilder();
        var removed = new List<string>();
        var added = new List<string>();

        int x = 0, y = 0;
        while (x < a.Count || y < b.Count)
        {
            if (x < a.Count && y < b.Count && a[x] == b[y])
            {
                Flush();
                result.Append(Encode(a[x]));
                x++;
                y++;
            }
            else if (y == b.Count || (x < a.Count && lcs[x + 1, y] >= lcs[x, y + 1]))
            {
                removed.Add(a[x++]);
            }
            else
            {
                added.Add(b[y++]);
            }
        }

        Flush();
        return result.ToString();

        void Flush()
        {
            // old markup is only kept when there is no new markup to replace it
            Append(removed, "del", !added.Any(IsTag));
            Append(added, "ins", true);
            removed.Clear();
            added.Clear();
        }

        void Append(List<string> tokens, string tag, bool keepMarkup)
        {
            var text = new StringBuilder();
            foreach (var token in tokens)
            {
                if (!IsTag(token))
                {
                    text.Append(Encode(token));
                    continue;
                }

                Wrap();
                if (keepMarkup)
                    result.Append(token);
            }

            Wrap();

            void Wrap()
            {
                if (string.IsNullOrWhiteSpace(text.ToString()))
                    result.Append(text);
                else
                    result.Append($"<{tag} class='diffmod'>{text}</{tag}>");

                text.Clear();
            }
        }
    }

    private static bool IsTag(string token) => token[0] == '<' && token.Length > 1;

    private static string Encode(string token) => IsTag(token) ? token : WebUtility.HtmlEncode(token);

    /// <summary>
    /// Splits HTML into tags, words, spaces and punctuation marks.
    /// </summary>
    private static List<string> Tokenize(string html)
    {
        return PartRegex.Matches(html ?? "")
                        .SelectMany(x => x.Value.StartsWith('<')
                            ? [x.Value]
                            : WordRegex.Matches(WebUtility.HtmlDecode(x.Value)).Select(y => y.Value))
                        .ToList();
    }
}
