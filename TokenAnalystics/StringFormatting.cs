using System;
using System.Text;

namespace TokenAnalystics
{
    internal static class StringFormatting
    {
        public static string FormatString(this string input, string delimiter = "\n", int? maxLineLength = null)
        {
            if (string.IsNullOrEmpty(input))
            {
                return input;
            }

            delimiter = string.IsNullOrEmpty(delimiter)
                ? Environment.NewLine
                : delimiter;

            int maxLength = maxLineLength is > 0
                ? maxLineLength.Value
                : 50;

            var result = new StringBuilder(input.Length);
            var line = new StringBuilder();
            bool firstLine = true;

            foreach (string paragraph in input.Split(
                ["\r\n", "\n", "\r"],
                StringSplitOptions.None))
            {
                foreach (string word in paragraph.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    if (line.Length > 0 &&
                        line.Length + word.Length + 1 > maxLength)
                    {
                        AddLine();
                    }

                    if (line.Length > 0)
                    {
                        line.Append(' ');
                    }

                    line.Append(word);
                }

                AddLine();
            }

            void AddLine()
            {
                if (!firstLine)
                {
                    result.Append(delimiter);
                }

                result.Append(line);
                line.Clear();
                firstLine = false;
            }

            return result.ToString();
        }
    }
}
