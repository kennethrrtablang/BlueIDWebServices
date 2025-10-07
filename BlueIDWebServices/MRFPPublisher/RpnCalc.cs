using System.Collections.Generic;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class RpnCalc
    {
        #region Public Methods

        public string Evaluate(string source, int nparam, int noldparam, int nnewparam)
        {
            XmlDocument xml = new XmlDocument();
            xml.LoadXml("<root>" + source + "</root>");
            XmlNode nodeRoot = xml.FirstChild;
            XmlNodeList nodelistRpnCalcs = nodeRoot.SelectNodes("RpnCalc");

            foreach (XmlNode nodeRpnCalc in nodelistRpnCalcs)
                nodeRpnCalc.InnerText = DoIntMath(nodeRpnCalc.InnerText, nparam, noldparam, nnewparam);
            //

            return nodeRoot.InnerText;
        }

        #endregion

        #region Private Methods

        private string DoIntMath(string input, int nparam, int noldparam, int nnewparam)
        {
            Stack<int> stack = new Stack<int>();
            foreach (string s in Code.Utilities.SplitOnSpace(input))
            {
                if (s.Equals("n"))
                    stack.Push(nparam);
                else if (s.Equals("nOld"))
                    stack.Push(noldparam);
                else if (s.Equals("nNew"))
                    stack.Push(nnewparam);
                else if (s.Equals("+"))
                {
                    int i2 = stack.Pop();
                    int i1 = stack.Pop();
                    int ival = i1 + i2;
                    stack.Push(ival);
                }
                else if (s.Equals("-"))
                {
                    int i2 = stack.Pop();
                    int i1 = stack.Pop();
                    int ival = i1 - i2;
                    stack.Push(ival);
                }
                else if (s.Equals("*"))
                {
                    int i2 = stack.Pop();
                    int i1 = stack.Pop();
                    int ival = i1 * i2;
                    stack.Push(ival);
                }
                else if (s.Equals("/"))
                {
                    int i2 = stack.Pop();
                    int i1 = stack.Pop();
                    int ival = i1 / i2;
                }
                else
                    stack.Push(int.Parse(s.ToString()));
                //
            }

            int iretval = stack.Pop();
            return iretval.ToString();
        }

        #endregion
    }
}