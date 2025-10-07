using System;
using System.Collections;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class RulesEngine
    {
        #region Private Members

        private string _language;
        private string _masterFundCode;
        private ArrayList _textDocmapIDs;
        private ArrayList _tableDocmapIDs;
        private ArrayList _graphDocmapIDs;
        private ArrayList _debug = new ArrayList();

        #endregion

        #region Contructor

        public RulesEngine(ref string language, ref string masterFundCode, ref ArrayList textDocmapIDs, ref ArrayList tableDocmapIDs, ref ArrayList graphDocmapIDs)
        {
            _language = language;
            _masterFundCode = masterFundCode;
            _textDocmapIDs = textDocmapIDs;
            _tableDocmapIDs = tableDocmapIDs;
            _graphDocmapIDs = graphDocmapIDs;
        }

        #endregion

        #region Public Methods
        
        public bool IncludeNode(XmlNode node)
        {
            _debug.Clear();

            try
            {
                return IncludeWhen(Code.Utilities.GetNullableAttributeNamedItemValue(node, "includeWhen"));
            }
            catch
            {
            }

            return true;
        }

        public string GetDebug()
        {
            string s = String.Empty;
            foreach (Char c in _debug)
                s = s + "[x]" + c;
            //

            return s;
        }

        #endregion

        #region Private Methods

        private bool IncludeWhen(string includeWhenRule)
        {
            string s = "includeWhen called with " + includeWhenRule;
            _debug.Add(s);

            if ((includeWhenRule.Equals("always")))
                return true;
            else if ((includeWhenRule.StartsWith("Text:")))
            {
                _debug.Add("Running Text logic");
                return _textDocmapIDs.Contains(includeWhenRule.Substring(5));
            }
            else if ((includeWhenRule.StartsWith("Table:")))
            {
                _debug.Add("Running Table logic");
                return _tableDocmapIDs.Contains(includeWhenRule.Substring(6));
            }
            else if ((includeWhenRule.StartsWith("NoTable:")))
            {
                _debug.Add("Running NoTable logic");
                return !_tableDocmapIDs.Contains(includeWhenRule.Substring(8));
            }
            else if ((includeWhenRule.StartsWith("Language:")))
            {
                _debug.Add("Running Language logic");
                return _language.Equals(includeWhenRule.Substring(9));
            }
            else if ((includeWhenRule.StartsWith("MasterFundCode:")))
            {
                _debug.Add("Running MasterFundCode logic");
                return _masterFundCode.Equals(includeWhenRule.Substring(15));
            }
            else if ((includeWhenRule.StartsWith("DocumentCode:")))
            {
                _debug.Add("Running DocumentCode logic");
                return _masterFundCode.Equals(includeWhenRule.Substring(13));
            }
            else if ((includeWhenRule.StartsWith("And(") & includeWhenRule.EndsWith(")")))
            {
                _debug.Add("Running And logic");

                bool bval = false;
                foreach (string param in includeWhenRule.Substring(4, includeWhenRule.Length - 5).Split(new char[1] { ',' }))
                {
                    // Recursion. Keep in mind if the param is not understood, the recursive call will return true. It must be this way (ie: enforce the user to enter a proper rule)
                    bval = IncludeWhen(param);
                    // If false, we can stop checking.
                    if (!bval)
                        break;
                    //
                }

                return bval;
            }
            else if (includeWhenRule.StartsWith("Or:"))
            {
                _debug.Add("Running Or logic");

                bool bval = false;
                foreach (string param in includeWhenRule.Substring(3).Split(new char[1] { '|' }))
                {
                    // Recursion. Keep in mind if the param is not understood, the recursive call will return true. It must be this way (ie: enforce the user to enter a proper rule)
                    bval = IncludeWhen(param);
                    // If at least 1 true, we can stop checking.
                    if (bval)
                        break;
                    //
                }

                return bval;
            }
            else
                return true;
            //
        }

        #endregion
    }
}