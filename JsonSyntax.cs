using System;
using System.Globalization;

namespace Aurora.Configs
{
    /// <summary>
    /// Checks the syntax of a JSON text. ServiceStack reads incomplete texts without an error and leaves out the missing values.
    /// </summary>
    internal sealed class JsonSyntax
    {
        private const int c_MaxDepth = 200;
        private readonly string m_Text;
        private int m_Position;

        private JsonSyntax(string text)
        {
            m_Text = text;
        }

        /// <summary>
        /// check if the text is one complete JSON value
        /// </summary>
        public static bool IsValid(string text)
        {
            JsonSyntax syntax = new JsonSyntax(text);
            if (!syntax.Value(0))
                return false;
            syntax.SkipSpace();
            return syntax.m_Position == text.Length;
        }

        private char Current => m_Position < m_Text.Length ? m_Text[m_Position] : '\0';

        private void SkipSpace()
        {
            while (Current is ' ' or '\t' or '\r' or '\n')
                m_Position++;
        }

        private bool Take(char expected)
        {
            SkipSpace();
            if (Current != expected)
                return false;
            m_Position++;
            return true;
        }

        private bool Value(int depth)
        {
            if (depth > c_MaxDepth)
                return false;
            SkipSpace();
            switch (Current)
            {
                case '{':
                    return List('}', () => Text() && Take(':') && Value(depth + 1));
                case '[':
                    return List(']', () => Value(depth + 1));
                case '"':
                    return Text();
                default:
                    return Word();
            }
        }

        private bool List(char end, Func<bool> element)
        {
            m_Position++;
            if (Take(end))
                return true;
            do
            {
                if (!element())
                    return false;
            } while (Take(','));
            return Take(end);
        }

        private bool Text()
        {
            if (!Take('"'))
                return false;
            while (m_Position < m_Text.Length)
            {
                char character = m_Text[m_Position++];
                if (character == '"')
                    return true;
                if (character == '\\')
                    m_Position++;
            }
            return false;
        }

        /// <summary>number, true, false or null</summary>
        private bool Word()
        {
            int start = m_Position;
            while (char.IsLetterOrDigit(Current) || Current is '-' or '+' or '.')
                m_Position++;
            string word = m_Text.Substring(start, m_Position - start);
            return word is "true" or "false" or "null"
                   || double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }
    }
}
