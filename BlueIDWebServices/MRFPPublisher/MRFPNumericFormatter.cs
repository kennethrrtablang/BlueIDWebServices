using System.Text.RegularExpressions;

namespace BlueIDWebServices.MRFPPublisher
{
    public class MRFPNumericFormatter
    {
        #region Private Members

        // Regex information can be found here:
        //   http://msdn.microsoft.com/en-us/library/az24scfc.aspx#substitutions
        //   http://msdn.microsoft.com/en-us/library/xwewhkd1.aspx
        // "\d,\d{2}(?=\d)" means a digit followed by a comma followed by two digits and look ahead for the third digit. Lookahead is needed for future captures.
        // "\d*?\.d" means match zero-or-more digits (as few as possible) followed by period followed by a digit
        private Regex _rThousands = new Regex("\\d,\\d{2}(?=\\d)");
        private Regex _rDecimal = new Regex("\\d*?\\.\\d");
        private Regex _nbspThousands = new Regex("\\d{1,3}\\s\\d{3}");
        private Regex _nbspDollar = new Regex("\\d*\\s\\$");
        private Regex _nbspPercentage = new Regex("\\d*\\s\\%");

        #endregion

        #region Public Methods

        public string FrenchThousandsMatchEvaluator(Match match)
        {
            return match.ToString().Replace(",", " ");
        }

        public string FrenchDecimalMatchEvaluator(Match match)
        {
            return match.ToString().Replace(".", ",");
        }

        public string Currency(string v, string language)
        {
            string vNoDollar = v.Replace("$", " ").Trim();

            if ((language.Equals("fr-CA")))
                vNoDollar = _rThousands.Replace(vNoDollar, new MatchEvaluator(FrenchThousandsMatchEvaluator));
            //

            string[] vsplit = vNoDollar.Split(new char[1] { '.' });

            if (vNoDollar.Equals("-"))
            {
                // Special case is "-"
                if (language.Equals("fr-CA"))
                    return "{t3}- ";
                else
                    return "{tab}{tab}   -";
                //
            }
            else if (vsplit.Length == 2)
            {
                // Decimal detected. Tab alignment
                if (language.Equals("fr-CA") & vsplit[1].Length == 2)
                    return "{t3}" + vsplit[0] + "," + vsplit[1] + " ";
                else if (language.Equals("fr-CA"))
                    return "{t3}" + vsplit[0] + "," + vsplit[1];
                else
                    return "{tab}" + vsplit[0] + ".{tab}" + vsplit[1];
                //
            }
            else // No decimal in text. Tab to right alignment
                return "{t3}" + vNoDollar;
            //
        }

        public string PercentageAndNumbers(string v, string language)
        {
            return "{t3}" + PercentageAndNumbersNoAlignment(v, language);
        }

        public string PercentageAndNumbersNoAlignment(string v, string language)
        {
            if ((language.Equals("fr-CA")))
                return _rDecimal.Replace(_rThousands.Replace(v, new MatchEvaluator(FrenchThousandsMatchEvaluator)), new MatchEvaluator(FrenchDecimalMatchEvaluator)).Replace("%", " %");
            else
                return v;
            //
        }

        #endregion
    }
}