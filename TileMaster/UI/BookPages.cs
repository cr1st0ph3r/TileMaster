using System;
using System.Collections.Generic;
using System.Linq;

namespace TileMaster.UI
{
    /// <summary>Divides the text of a book into pages that fit in its window.</summary>
    public static class BookPages
    {
        /// <summary>
        /// Wraps the paragraphs and fills the pages with them, with an empty line in between. A paragraph that doesn't fit
        /// in what is left of a page starts on the next one, and is only divided if it is longer than a whole page.
        /// </summary>
        /// <param name="paragraphs">They can have line breaks.</param>
        /// <param name="linesPerPage">At least 1.</param>
        /// <param name="fits">Whether a text fits in the width of a line.</param>
        /// <returns>The text of each page, with a line break after each line. There is always at least one page.</returns>
        public static List<string> Divide(IEnumerable<string> paragraphs, int linesPerPage, Func<string, bool> fits)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(linesPerPage, 1);

            var pages = new List<List<string>> { new List<string>() };
            foreach (string paragraph in paragraphs)
            {
                var lines = paragraph.ReplaceLineEndings("\n").Split('\n').SelectMany(line => Wrap(line, fits)).ToList();
                var page = pages[^1];
                if (page.Count > 0)
                {
                    if (page.Count + 1 + lines.Count <= linesPerPage) page.Add(string.Empty);
                    else pages.Add(page = new List<string>());
                }

                foreach (string line in lines)
                {
                    if (page.Count == linesPerPage) pages.Add(page = new List<string>());
                    page.Add(line);
                }
            }
            return pages.Select(page => string.Join("\n", page)).ToList();
        }

        private static IEnumerable<string> Wrap(string text, Func<string, bool> fits)
        {
            string line = string.Empty;
            foreach (string next in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string word = next;
                string longer = line.Length == 0 ? word : $"{line} {word}";
                if (fits(longer))
                {
                    line = longer;
                    continue;
                }

                if (line.Length > 0) yield return line;
                // A word wider than the page is cut, at least one letter at a time
                while (word.Length > 1 && !fits(word))
                {
                    int length = word.Length - 1;
                    while (length > 1 && !fits(word[..length])) length--;
                    yield return word[..length];
                    word = word[length..];
                }
                line = word;
            }
            yield return line;
        }
    }
}
