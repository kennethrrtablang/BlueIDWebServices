using System;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;

namespace BlueIDWebServices.MRFPPublisher
{
    public class BlacklineTagCleaner
    {
        #region Private Members

        private ArrayList _debug = new ArrayList();

        #endregion

        #region Public Methods

        public string CleanText(string text)
        {
            StringBuilder sb = new StringBuilder(text.Length);

            _debug.Clear();

            int startpos = 0;

            string pattern = "<ins>(.*?)</ins>|<del>(.*?)</del>";
            //Dim input As String = "This this <ins>is a nice day.</ins> What <del>about</del> this? <ins>This tastes good.</ins> I saw a a dog.<ins><p></ins> the p"
            string input = CleanBrokenTags(text);

            foreach (Match match in Regex.Matches(input, pattern, RegexOptions.IgnoreCase))
            {
                string matchValue = match.Value;
                int posInOriginalText = match.Index;
                string insGroup = match.Groups[1].Value;
                string delGroup = match.Groups[2].Value;

                string dl = match.Value + " at " + match.Index.ToString() + " group=" + match.Groups[1].Value + "," + match.Groups[2].Value;
                _debug.Add(dl);
                // copy everything before the match
                sb.Append(input.Substring(startpos, posInOriginalText - startpos));
                // copy the match
                if (insGroup.Equals("<p>") | insGroup.Equals("<p></p>") | insGroup.Equals("</p>"))
                    sb.Append(insGroup); // ie: replace <ins><p></ins> and just keep <p>
                else if (insGroup.Contains("</p><p>"))
                {
                    // Bug 48. replace <p> with <p><ins> poorly written...continue with "else" logic. 
                    sb.Append(matchValue.Replace("</p><p>", "</p><p><ins>").Replace("<ins><li>", "<li><ins>").Replace("</li></ins>", "</ins></li>"));
                }
                else if (delGroup.Equals("<p>") | delGroup.Equals("<p></p>") | delGroup.Equals("</p>"))
                {
                    //sb.Append(delGroup) ' ie: replace <del><p></del> and just keep <p>
                }
                else if (delGroup.Contains("<li>") | delGroup.Contains("<p>") | delGroup.Contains("</p>") | delGroup.Contains("</li>") | delGroup.Contains("<ul>") | delGroup.Contains("</ul>"))
                    sb.Append(matchValue.Replace("<li>", String.Empty).Replace("</li>", String.Empty).Replace("<p>", String.Empty).Replace("</p>", String.Empty).Replace("<ul>", String.Empty).Replace("</ul>", String.Empty));
                else
                    sb.Append(matchValue.Replace("<ins><li>", "<li><ins>").Replace("</li></ins>", "</ins></li>")); // keep entire match
                //

                // advance position
                startpos = posInOriginalText + matchValue.Length;
            }
            sb.Append(input.Substring(startpos, input.Length - startpos));

            return sb.ToString();
        }

        public string GetDebug()
        {
            string s = Environment.NewLine;
            foreach (char c in _debug)
                s = s + "[tagcleaner]" + c + Environment.NewLine;
            //

            return s;
        }

        #endregion

        #region Private Methods

        private string CleanBrokenTags(string text)
        {
            StringBuilder sb = new StringBuilder(text.Length);
            int startpos = 0;

            string pattern = "<ins>(.*?)</ins>|<del>(.*?)</del>";
            string input = CleanInHtmlTags(text);

            foreach (Match match in Regex.Matches(input, pattern, RegexOptions.IgnoreCase))
            {
                string matchValue = match.Value;
                int posInOriginalText = match.Index;
                string insGroup = match.Groups[1].Value;
                string delGroup = match.Groups[2].Value;

                if (!insGroup.Equals(String.Empty))
                {
                    string insRef = "<ins>";
                    string cleaned = CleanBrokenFront(insGroup, insRef);
                    cleaned = CleanBrokenEnd(cleaned, insRef);

                    //Did cleaned text change from the original insGroup?
                    if (!(cleaned.Equals(insGroup)))
                        matchValue = cleaned;
                    //
                }
                else if (!delGroup.Equals(String.Empty))
                {
                    string delRef = "<del>";
                    string cleaned = CleanBrokenFront(insGroup, delRef);
                    cleaned = CleanBrokenEnd(cleaned, delRef);

                    //Did cleaned text change from the original insGroup?
                    if (!(cleaned.Equals(insGroup)))
                        matchValue = cleaned;
                    //
                }

                // copy everything before the match
                sb.Append(input.Substring(startpos, posInOriginalText - startpos));
                // copy the match
                sb.Append(matchValue);
                // advance position
                startpos = posInOriginalText + matchValue.Length;
            }
            sb.Append(input.Substring(startpos, input.Length - startpos));

            return sb.ToString();
        }

        private string CleanInHtmlTags(string text)
        {
            StringBuilder sb = new StringBuilder(text.Length);
            int startpos = 0;
            bool intag = false;
            bool intagEnd = false;

            string pattern = "<ins>(.*?)</ins>|<del>(.*?)</del>";
            string input = text;

            foreach (Match match in Regex.Matches(input, pattern, RegexOptions.IgnoreCase))
            {
                string matchValue = match.Value;
                int posInOriginalText = match.Index;
                string insGroup = match.Groups[1].Value;
                string delGroup = match.Groups[2].Value;

                // copy everything before the match
                sb.Append(input.Substring(startpos, posInOriginalText - startpos));

                // Test if i'm inside a tag.
                int lastLT = sb.ToString().LastIndexOf("<");
                int lastGT = sb.ToString().LastIndexOf(">");
                intag = lastLT != -1 & lastGT < lastLT;

                int lastLTinMatch = !insGroup.Equals(String.Empty) ? insGroup.LastIndexOf("<") : delGroup.LastIndexOf("<");
                int lastGTinMatch = !insGroup.Equals(String.Empty) ? insGroup.LastIndexOf(">") : delGroup.LastIndexOf(">");
                intagEnd = lastLTinMatch != -1 & lastGTinMatch < lastLTinMatch;

                //debug.Add("intag=" + intag.ToString + "," + posInOriginalText.ToString + ", " + lastLT.ToString + "," + lastGT.ToString + ": " + matchValue)
                //debug.Add("intag=" + intag.ToString + "," + lastLT.ToString + "," + lastGT.ToString + ": " + matchValue + ":" + sb.ToString())
                if (intag)
                {
                    // advance posInOriginalText to compensate that i'm deleting this guy
                    startpos = posInOriginalText + matchValue.Length;
                    if (!insGroup.Equals(String.Empty))
                        sb.Append(CleanBrokenFront(insGroup, "<ins>"));
                    //
                }
                else if (!intag & intagEnd)
                {
                    // advance posInOriginalText to compensate that i'm deleting this guy
                    startpos = posInOriginalText + matchValue.Length;
                    if (!insGroup.Equals(String.Empty))
                    {
                        sb.Append("<ins>");
                        sb.Append(insGroup);
                    }
                    else if (!delGroup.Equals(String.Empty))
                    {
                        sb.Append("<del>");
                        // Do nothing
                    }
                }
                else
                {
                    // Do nothing
                    // copy the match
                    sb.Append(matchValue);
                    // advance position
                    startpos = posInOriginalText + matchValue.Length;

                }

            }

            sb.Append(input.Substring(startpos, input.Length - startpos));

            _debug.Add("Final InTag cleaning" + sb.ToString());

            return sb.ToString();
        }

        private string CleanBrokenFront(string text, string tag)
        {
            int firstLT = text.IndexOf("<");
            int firstGT = text.IndexOf(">");

            if ((firstLT == -1 & firstGT == -1) | (firstLT != -1 & firstGT == -1) | (firstLT < firstGT))
                return text; // everything looks proper. nothing to do.
            else
                return text.Substring(0, firstGT + 1) + tag + text.Substring(firstGT + 1); // We're inside a tag! move <ins> to after firstGT.
            //
        }

        private string CleanBrokenEnd(string text, string tag)
        {
            int lastLT = text.LastIndexOf("<");
            int lastGT = text.LastIndexOf(">");

            if ((lastLT == -1 & lastGT == -1) | (lastLT == -1 & lastGT != -1) | (lastLT < lastGT))
            {
                // everything looks proper. nothing to do.
                return text;
            }
            else
            {
                // We're inside a tag! move <ins> to after firstGT.
                return text.Substring(0, lastLT) + tag + text.Substring(lastLT);
            }
        }

        #endregion
    }
}