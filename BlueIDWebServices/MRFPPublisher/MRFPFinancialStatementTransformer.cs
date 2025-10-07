using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class MRFPFinancialStatementTransformer
    {
        #region Private Members

        private Regex _textRegex = new Regex("[a-z]");
        private MRFPNumericFormatter _formatter;
        private string _language;
        private string _masterFundCode;
        private ArrayList _xcdList = new ArrayList();

        #endregion

        #region Internal Members

        internal XmlNode F2TableNode;
        internal XmlNode F3TableNode;
        internal XmlNode F4TableNode;
        internal XmlNode F6TableNode;
        internal XmlNode F20TableNode;

        #endregion

        #region Constructor

        public MRFPFinancialStatementTransformer(MRFPNumericFormatter formatter, string language, string masterFundCode)
        {
            _formatter = formatter;
            _language = language;
            _masterFundCode = masterFundCode;
        }

        #endregion

        #region Private Methods

        private bool HasText(string s)
        {
            string input = s.ToLower();
            string removedText = _textRegex.Replace(input, " ");
            return !input.Equals(removedText);
        }

        private Code.TransformColumnData AllocateXCD()
        {
            Code.TransformColumnData xcd = new Code.TransformColumnData();
            xcd.DocmapID = "BLUEID_XFS_C" + _xcdList.Count;
            _xcdList.Add(xcd);

            return xcd;
        }

        #endregion

        #region Public Methods

        public void RenderXCDTables(XmlDocument requestXml)
        {
            XmlNodeList nodelistAlgorithms = requestXml.GetElementsByTagName("TableContent");

            XmlNode nodeMRFPPublisherRequest = requestXml.FirstChild;
            XmlNode nodeCompositionParameters = nodeMRFPPublisherRequest.SelectSingleNode("CompositionParameters");
            XmlNode nodeContent = nodeCompositionParameters.SelectSingleNode("Content");
            XmlNode nodeTableContent = nodeContent.SelectSingleNode("TableContent");

            foreach (Code.TransformColumnData xcd in _xcdList)
            {
                XmlNode tableNode = requestXml.CreateNode(XmlNodeType.Element, "XTable", String.Empty);
                XmlNode tableDocmapID = requestXml.CreateNode(XmlNodeType.Attribute, "DocmapID", String.Empty);
                tableDocmapID.Value = xcd.DocmapID;
                tableNode.Attributes.SetNamedItem(tableDocmapID);

                foreach (XmlNode nodeRow in xcd.RowNodes)
                {
                    string fsCell1 = " ";
                    string fsCell2 = " ";
                    string fsCell3 = " ";
                    string fsCell4 = " ";
                    string fsCell5 = " ";

                    string rowref = String.Empty;
                    foreach (XmlNode nodeCell in nodeRow.SelectNodes("cell"))
                    {
                        rowref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "rowref");
                        string colref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "colref");
                        string v = nodeCell.SelectSingleNode("v").InnerText.Replace("<p>", String.Empty).Replace("<P>", String.Empty).Replace("</p>", String.Empty).Replace("</P>", String.Empty).Replace(Constants.vbLf, String.Empty);
                        nodeCell.SelectSingleNode("v").InnerText = v;

                        if (xcd.DocmapID.EndsWith("C5"))
                        {
                            if (colref.Equals("1"))
                            {
                                if (HasText(v))
                                    fsCell1 = v.Trim();
                                else
                                    fsCell1 = "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Trim(), _language);
                                //
                            }
                            else if (colref.Equals("2"))
                                fsCell2 = v.Trim();
                            else if (colref.Equals("3"))
                                fsCell4 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            else if (colref.Equals("4"))
                                fsCell5 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty) + "{t3}"
                                            + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            //
                        }
                        else if (xcd.DocmapID.EndsWith("C6"))
                        {
                            if (colref.Equals("1"))
                                fsCell1 = v.Trim();
                            else if (colref.Equals("2"))
                                fsCell2 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            else if (colref.Equals("3"))
                                fsCell3 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            else if (colref.Equals("4"))
                                fsCell4 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            else if (colref.Equals("5"))
                                fsCell5 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            //
                        }
                        else if (_language.Equals("fr-CA"))
                        {
                            if (colref.Equals("1"))
                                fsCell1 = v.Trim();
                            else if (colref.Equals("2"))
                                fsCell3 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : "   ");
                            else if (colref.Equals("3"))
                                fsCell2 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : "   ");
                            else if (colref.Equals("4"))
                                fsCell4 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : "   ");
                            else if (colref.Equals("5"))
                                fsCell5 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : "   ");
                            //
                        }
                        else
                        {
                            if (colref.Equals("1"))
                                fsCell1 = v.Trim();
                            else if (colref.Equals("2"))
                                fsCell3 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            else if (colref.Equals("3"))
                                fsCell2 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            else if (colref.Equals("4"))
                                fsCell4 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            else if (colref.Equals("5"))
                                fsCell5 = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                            + "{t3}" + _formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                            + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);
                            //
                        }

                        nodeCell.ParentNode.RemoveChild(nodeCell);
                    }

                    nodeRow.Attributes.SetNamedItem(tableDocmapID);
                    if ((nodeRow.Attributes["rowtype"] == null))
                    {
                        XmlNode nodeRowtype = requestXml.CreateNode(XmlNodeType.Attribute, "rowtype", String.Empty);
                        nodeRowtype.Value = String.Empty;
                        nodeRow.Attributes.SetNamedItem(nodeRowtype);
                        // Hack
                        //If xcd.DocmapID.EndsWith("C5") Then
                        //    If masterFundCode.Equals("ELMM") And rowref.Equals("18") Then
                        //        nodeRowtype.Value = "sstot"
                        //    ElseIf masterFundCode.Equals("ELMI") And rowref.Equals("63") Then
                        //        nodeRowtype.Value = "sstot"
                        //    ElseIf masterFundCode.Equals("ELCE") And (rowref.Equals("36") Or rowref.Equals("52")) Then
                        //        nodeRowtype.Value = "sstot"
                        //    ElseIf masterFundCode.Equals("ELSC") And rowref.Equals("87") Then
                        //        nodeRowtype.Value = "sstot"
                        //    ElseIf masterFundCode.Equals("ELDG") And rowref.Equals("61") Then
                        //        nodeRowtype.Value = "sstot"
                        //    End If
                        //End If
                    }
                    else
                    {
                        string v = nodeRow.Attributes["rowtype"].Value.Replace(" ", String.Empty);

                        if (v.StartsWith("st") | v.StartsWith("sh") | v.StartsWith("ss") | v.StartsWith("in") | v.StartsWith("foot"))
                            nodeRow.Attributes["rowtype"].Value = v;
                        else
                            nodeRow.Attributes["rowtype"].Value = "," + v;
                        //
                    }


                    //If xcd.DocmapID.EndsWith("C5") Then
                    //fsCell3 = nodeRow.Attributes.ItemOf("rowtype").Value
                    //End If

                    XmlNode Cell1Node = requestXml.CreateNode(XmlNodeType.Element, "Cell1", String.Empty);
                    Cell1Node.InnerText = fsCell1;
                    Cell1Node.Attributes.SetNamedItem(tableDocmapID);
                    nodeRow.AppendChild(Cell1Node);

                    XmlNode Cell2Node = requestXml.CreateNode(XmlNodeType.Element, "Cell2", String.Empty);
                    Cell2Node.InnerText = fsCell2;
                    Cell2Node.Attributes.SetNamedItem(tableDocmapID);
                    nodeRow.AppendChild(Cell2Node);

                    XmlNode Cell3Node = requestXml.CreateNode(XmlNodeType.Element, "Cell3", String.Empty);
                    Cell3Node.InnerText = fsCell3;
                    Cell3Node.Attributes.SetNamedItem(tableDocmapID);
                    nodeRow.AppendChild(Cell3Node);

                    XmlNode Cell4Node = requestXml.CreateNode(XmlNodeType.Element, "Cell4", String.Empty);
                    Cell4Node.InnerText = fsCell4;
                    Cell4Node.Attributes.SetNamedItem(tableDocmapID);
                    nodeRow.AppendChild(Cell4Node);

                    XmlNode Cell5Node = requestXml.CreateNode(XmlNodeType.Element, "Cell5", String.Empty);
                    Cell5Node.InnerText = fsCell5;
                    Cell5Node.Attributes.SetNamedItem(tableDocmapID);
                    nodeRow.AppendChild(Cell5Node);

                    tableNode.AppendChild(nodeRow);

                    if ((xcd.DocmapID.EndsWith("C5")))
                    {
                        if ((_masterFundCode.Equals("ELSC") & _language.Equals("en-CA") & rowref.Equals("54")) | (_masterFundCode.Equals("EEAG") & _language.Equals("fr-CA") & rowref.Equals("163")) | (_masterFundCode.Equals("EEGP") & _language.Equals("fr-CA") & rowref.Equals("163")) | (_masterFundCode.Equals("EEMG") & _language.Equals("fr-CA") & rowref.Equals("163")) | (_masterFundCode.Equals("ELMI") & _language.Equals("fr-CA") & rowref.Equals("102")) | (_masterFundCode.Equals("EEBP") & _language.Equals("fr-CA") & rowref.Equals("162")))
                        {
                            XmlNode blankRow = nodeRow.Clone();
                            blankRow.Attributes["rowtype"].Value = String.Empty;
                            blankRow.SelectSingleNode("Cell1").InnerText = " ";
                            blankRow.SelectSingleNode("Cell2").InnerText = " ";
                            blankRow.SelectSingleNode("Cell3").InnerText = " ";
                            blankRow.SelectSingleNode("Cell4").InnerText = " ";
                            blankRow.SelectSingleNode("Cell5").InnerText = " ";

                            // 1st row
                            tableNode.AppendChild(blankRow);

                            if ((!_masterFundCode.Equals("ELSC")))
                                tableNode.AppendChild(blankRow.Clone()); // 2nd row
                            //

                            if ((_masterFundCode.Equals("EECP") | _masterFundCode.Equals("ELMI") | _masterFundCode.Equals("EEBP")))
                            {
                                tableNode.AppendChild(blankRow.Clone()); // 3rd row

                                if (_masterFundCode.Equals("EECP"))
                                    tableNode.AppendChild(blankRow.Clone()); // 4th row
                                //
                            }
                        }

                        if ((_masterFundCode.Equals("EECP") & _language.Equals("en-CA") & (rowref.Equals("53") | rowref.Equals("106") | rowref.Equals("159") | rowref.Equals("210"))))
                        {
                            XmlNode blankRow = nodeRow.Clone();
                            blankRow.Attributes["rowtype"].Value = String.Empty;
                            blankRow.SelectSingleNode("Cell1").InnerText = " ";
                            blankRow.SelectSingleNode("Cell2").InnerText = " ";
                            blankRow.SelectSingleNode("Cell3").InnerText = " ";
                            blankRow.SelectSingleNode("Cell4").InnerText = " ";
                            blankRow.SelectSingleNode("Cell5").InnerText = " ";

                            // 1st row
                            tableNode.AppendChild(blankRow);
                            // 2nd row
                            tableNode.AppendChild(blankRow.Clone());
                        }

                    }
                }

                nodeTableContent.AppendChild(tableNode);
            }
        }

        public void DoLogic()
        {
            if ((F2TableNode != null))
            {
                Code.TransformColumnData xcdF2 = AllocateXCD();
                foreach (XmlNode nodeRow in F2TableNode.SelectNodes("TableRows/row"))
                    xcdF2.RowNodes.Add(nodeRow.Clone());
                //
            }
            if ((F3TableNode != null))
            {
                Code.TransformColumnData xcdF3 = AllocateXCD();
                foreach (XmlNode nodeRow in F3TableNode.SelectNodes("TableRows/row"))
                    xcdF3.RowNodes.Add(nodeRow.Clone());
                //
            }
            if ((F4TableNode != null))
            {
                Code.TransformColumnData xcdF4 = AllocateXCD();
                int counter = 0;
                int nodes = F4TableNode.SelectNodes("TableRows/row").Count;
                XmlNode firstNode = F4TableNode.SelectNodes("TableRows/row")[0];

                foreach (XmlNode nodeRow in F4TableNode.SelectNodes("TableRows/row"))
                {
                    if (counter != -1)
                        counter += 1;
                    //

                    if (counter > nodes / 2)
                    {
                        if (nodeRow.Attributes["rowtype"] != null)
                        {
                            string rowtype = nodeRow.Attributes["rowtype"].Value;
                            if (rowtype.Equals("sshead"))
                            {
                                xcdF4 = AllocateXCD();
                                xcdF4.RowNodes.Add(firstNode.Clone());
                                counter = -1;
                            }
                        }
                    }

                    xcdF4.RowNodes.Add(nodeRow.Clone());
                }
            }
            if (F6TableNode != null)
            {
                Code.TransformColumnData xcdF6 = AllocateXCD();
                foreach (XmlNode nodeRow in F6TableNode.SelectNodes("TableRows/row"))
                    xcdF6.RowNodes.Add(nodeRow.Clone());
                //
            }
            else
            {
                AllocateXCD();
            }

            if (F20TableNode != null)
            {
                Code.TransformColumnData xcdF20 = AllocateXCD();
                foreach (XmlNode nodeRow in F20TableNode.SelectNodes("TableRows/row"))
                    xcdF20.RowNodes.Add(nodeRow.Clone());
                //
            }
        }

        #endregion
    }
}