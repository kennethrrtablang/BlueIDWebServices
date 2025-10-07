using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class DocumentEntity : Entity
    {
        #region Private Members

        private string _requestType;
        private string _language;
        private string _masterFundCode;
        private string _batch;
        private ArrayList _textDocmapIDs = new ArrayList();
        private ArrayList _tableDocmapIDs = new ArrayList();
        private ArrayList _graphDocmapIDs = new ArrayList();
        private ArrayList _variantDocJobs = new ArrayList();

        private Hashtable _tableRealColumns = new Hashtable();
        private Hashtable _chartJobs = new Hashtable();

        #endregion

        #region Private Properties

        private string BaseName
        {
            get { return Layout + "." + TemplateCode + "." + _masterFundCode + "." + _language + "." + RequestID; }
        }

        #endregion

        #region Constructor

        public DocumentEntity(XmlDocument requestXml, string outputPath, string envPath, string cachePath)
            : base(requestXml, outputPath, envPath, cachePath)
        {
        }

        #endregion

        #region Public Properties

        public DocumentJob DocumentJob { get; set; }
        public string TemplateCode { get; set; }
        public string DocumentType { get; set; }
        public string Layout { get; set; }
        public bool IsBatch
        {
            get
            {
                return _batch.Equals("true");
            }
        }

        #endregion

        #region Public Methods

        public ArrayList GetAllChartJobs()
        {
            ArrayList array = new ArrayList();
            foreach (string docmapID in _graphDocmapIDs)
            {
                ChartJob job = _chartJobs[docmapID] as ChartJob;
                if (job != null)
                    array.Add(job);
                //
            }

            return array;
        }

        public ArrayList GetVariantDocumentJobs()
        {
            return _variantDocJobs;
        }

        public void SaveLog()
        {
            //WriteLog(_outputPath + "ws-CreateDocument/debug/" + BaseName + ".log", true);
            WriteLog(Path.Combine(_outputPath, "ws-CreateDocument","debug",  BaseName + ".log"), true);
        }

        public int DoLogic()
        {
            // setup env
            CreateDirectories();

            MRFPNumericFormatter formatter = new MRFPNumericFormatter();
            BlacklineTagCleaner blacklineTagCleaner = new BlacklineTagCleaner();

            string testx = "<<ins>p>Test</p> <</ins>ul>";
            Log(Code.Constants.DEBUG, "Testing Blackline XML: in =" + testx);
            Log(Code.Constants.DEBUG, "Testing Blackline XML: out=" + blacklineTagCleaner.CleanText(testx));

            // A hashtable to store Text related to graphs.
            Hashtable graphText = new Hashtable();

            try
            {
                XmlNode nodeMRFPPublisherRequest = _requestXml.FirstChild;

                nodeMRFPPublisherRequest = _requestXml.SelectSingleNode("PublisherRequest"); //Added to get xml element.

                   XmlNode nodeCompositionParameters = nodeMRFPPublisherRequest.SelectSingleNode("CompositionParameters");

                RequestID = nodeMRFPPublisherRequest.SelectSingleNode("RequestID").InnerText;

                // Save the original request before further manipulations.
                //_requestXml.Save(_outputPath + "ws-CreateDocument/xml/" + RequestID + ".xml");
                _requestXml.Save(Path.Combine(_outputPath , "ws-CreateDocument","xml",  RequestID + ".xml"));

                _requestType = nodeMRFPPublisherRequest.SelectSingleNode("RequestType").InnerText;
                DocumentType = nodeCompositionParameters.SelectSingleNode("DocumentType") == null ? String.Empty : nodeMRFPPublisherRequest.SelectSingleNode("DocumentType").InnerText;
                _language = nodeCompositionParameters.SelectSingleNode("Language").InnerText;
                Layout = nodeCompositionParameters.SelectSingleNode("Layout").InnerText.Replace("_", "-");
                nodeCompositionParameters.SelectSingleNode("Layout").InnerText = Layout;
                TemplateCode = nodeCompositionParameters.SelectSingleNode("TemplateCode").InnerText;
                _batch = nodeMRFPPublisherRequest.SelectSingleNode("Batch") == null ? String.Empty : nodeMRFPPublisherRequest.SelectSingleNode("Batch").InnerText;

                //masterFundCode = nodeCompositionParameters.SelectSingleNode("MasterFundCode").InnerText
                if ((nodeCompositionParameters.SelectSingleNode("DocumentCode") != null))
                    _masterFundCode = nodeCompositionParameters.SelectSingleNode("DocumentCode").InnerText;
                else
                    _masterFundCode = nodeCompositionParameters.SelectSingleNode("MasterFundCode").InnerText;
                //

                // ****** Text ******
                bool isEsdDocument = Layout.ToUpper().EndsWith("ESD");
                string ff3bText = String.Empty;
                // Oct 9, 14 For Desjardins FF.
                foreach (XmlNode nodeText in nodeCompositionParameters.SelectNodes("Content/TextContent/Text"))
                {
                    string docmapID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeText, "docmapID");
                    string v = nodeText.InnerText.Replace("\n", String.Empty);

                    nodeText.InnerText = v;

                    if (docmapID.StartsWith("MFF1") && !v.StartsWith("<p>"))
                        nodeText.InnerText = "<p>" + v + "</p>";
                    //

                    _textDocmapIDs.Add(docmapID);

                    if ((docmapID.StartsWith("M15") || docmapID.StartsWith("M32")))
                        graphText.Add(docmapID, v);
                    //

                    // Oct 9, 14 For Desjardins FF.
                    if (docmapID.Equals("FF3b"))
                        ff3bText = v;
                    else if (docmapID.Equals("E3b") && isEsdDocument)
                        ff3bText = v;
                    //
                }

                // ****** Table ******
                foreach (XmlNode nodeTable in nodeCompositionParameters.SelectNodes("Content/TableContent/Table"))
                {
                    string docmapID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeTable, "docmapID");
                    if (String.IsNullOrEmpty(docmapID))
                        continue;
                    //

                    _tableDocmapIDs.Add(docmapID);

                    int maxCol = 0;

                    bool[] hasColumnValues = new bool[1];
                    hasColumnValues[0] = false;
                    //Assume no content

                    XmlNodeList nodelistRow = nodeTable.SelectNodes("TableRows/row");
                    // Bug 51. Blacklining. Remove tables that have no rows.
                    if (nodelistRow.Count < 1)
                    {
                        _tableDocmapIDs.Remove(docmapID);
                        nodeTable.Attributes["docmapID"].Value = docmapID + "-NOROWS-BLUEID";
                    }

                    foreach (XmlNode nodeRow in nodelistRow)
                    {
                        string nodeRef = Code.Utilities.GetNullableAttributeNamedItemValue(nodeRow, "ref");
                        string headerFlag = nodeRow.Attributes["header"] == null ? "False" : Code.Utilities.GetNullableAttributeNamedItemValue(nodeRow, "header");

                        // Copy the docmapID to the <row>
                        XmlNode rowattr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-docmapID", String.Empty);
                        rowattr.Value = docmapID;
                        nodeRow.Attributes.SetNamedItem(rowattr);

                        foreach (XmlNode nodeCell in nodeRow.SelectNodes("cell"))
                        {
                            string rowref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "rowref");
                            string colref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "colref");
                            string v = nodeCell.SelectSingleNode("v").InnerText.Replace("<p>", String.Empty).Replace("<P>", String.Empty).Replace("</p>", String.Empty).Replace("</P>", String.Empty).Replace("\n", String.Empty);
                            nodeCell.SelectSingleNode("v").InnerText = v;

                            // Copy the docmapID to the <cell>
                            XmlNode cellattr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-docmapID", String.Empty);
                            cellattr.Value = docmapID;
                            nodeCell.Attributes.SetNamedItem(cellattr);

                            // Special BlueID handling for xmls that were requested in other environments.
                            if ((nodeCell.SelectSingleNode("v").Attributes["ws-blueid-v-original"] != null))
                            {
                                Log(Code.Constants.DEBUG, docmapID + " Cell Value restored from ws-blueid-v-original.");
                                v = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell.SelectSingleNode("v"), "ws-blueid-v-original");
                            }

                            int col = Int32.Parse(colref);
                            if (col > maxCol)
                                maxCol = col;
                            //

                            // Do we need to expand our boolean array?
                            if (col - 1 > Information.UBound(hasColumnValues))
                            {
                                Array.Resize(ref hasColumnValues, col);
                                hasColumnValues[col - 1] = false;
                            }

                            if ((v.Length > 0 & !hasColumnValues[col - 1]))
                                hasColumnValues[col - 1] = true;
                            //

                            // Special BlueID logic on cell value:
                            // Copy value to attribute.
                            XmlNode attr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-v-original", String.Empty);
                            attr.Value = v;
                            nodeCell.SelectSingleNode("v").Attributes.SetNamedItem(attr);

                            // Process anything that looks like currency.
                            if (v.StartsWith("$"))
                            {
                                if (docmapID.Equals("FF28") || docmapID.Equals("FF30"))
                                {
                                    // Do nothing for FF28 or FF30
                                }
                                else if (docmapID.ToUpper().Equals("F6") && colref.Equals("2"))
                                {
                                    // Aug 19, 2013: Do not format F6 on column 2.
                                }
                                else if (TemplateCode.EndsWith("3"))
                                {
                                    // this code comes from the empire transformer.  Should rethink how this is done.
                                    nodeCell.SelectSingleNode("v").InnerText = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                                                                + "{tab}" + formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                                                                + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);

                                }
                                else if (docmapID.StartsWith("M20") && TemplateCode.StartsWith("4"))
                                {
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.Currency(v, _language);
                                }
                                else if (docmapID.StartsWith("M20"))
                                {
                                    string vNoDollar = v.Substring(1).Trim();
                                    nodeCell.SelectSingleNode("v").InnerText = vNoDollar;
                                    //Case 8736 May 27, 2015 - Owen Fairholm
                                }
                                else if (TemplateCode.Equals("18"))
                                {
                                    //Do nothing
                                    //Case 8736 end
                                }
                                else
                                {
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.Currency(v, _language);
                                }

                            }
                            else if (v.EndsWith("%"))
                            {
                                if (docmapID.Equals("FF28") || docmapID.Equals("FF30"))
                                {
                                    // Do nothing for FF28 or FF30
                                }
                                else if (docmapID.ToUpper().Equals("F6") && colref.Equals("2"))
                                {
                                    // Aug 19, 2013: Do not format F6 on column 2.
                                }
                                else if ((docmapID.StartsWith("M11") || docmapID.StartsWith("M12") | docmapID.StartsWith("M17")))
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbers(v, _language);
                                else
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbersNoAlignment(v, _language);
                                //
                            }
                            else if ((docmapID.StartsWith("M11") || docmapID.StartsWith("M12") || docmapID.StartsWith("M17")) && (col > 1) && (!rowref.Equals("1")) && headerFlag.Equals("False"))
                            {
                                // Process M12 and M17 for alignments. (Add M11 for CIBC)
                                nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbers(v, _language);
                            }
                            else if (docmapID.StartsWith("M20") && TemplateCode.StartsWith("4") && (col > 1) && (!rowref.Equals("1")) && headerFlag.Equals("False"))
                            {
                                // Process M20 percentages and numbers on Empire only.
                                nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbers(v, _language);
                            }
                            else if (docmapID.Equals("FF28") || docmapID.Equals("FF30"))
                            {
                                // Do not format FF28 or FF30
                            }
                            else if (docmapID.ToUpper().Equals("F6") && colref.Equals("2"))
                            {
                                // Aug 19, 2013: Do not format F6 on column 2.
                            }
                            else if ((docmapID.ToUpper().Equals("F9B") || docmapID.ToUpper().Equals("F9C")) && colref.Equals("3"))
                            {
                                // Do not format F9B/F9C on column 3.
                            }
                            else if ((docmapID.Equals("F11a") || docmapID.Equals("F29")) && (!rowref.Equals("1")) && headerFlag.Equals("False"))
                            {
                                // Process all columns (ie: include col 1 as well) of F29 and F11a
                                nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbersNoAlignment(v, _language);
                            }
                            else if (docmapID.StartsWith("F") && (col > 1) && (!rowref.Equals("1")) && headerFlag.Equals("False"))
                            {
                                // Process FS Notes.
                                nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbersNoAlignment(v, _language);

                                //ElseIf (Not (docmapID.ToUpper().Equals("FF28"))) And _
                                //(Not (docmapID.ToUpper().Equals("F9B") And colref.Equals("3"))) And _
                                //(Not (docmapID.ToUpper().Equals("F9C") And colref.Equals("3"))) And _
                                //docmapID.StartsWith("F") And (col > 1) And (Not rowref.Equals("1")) And headerFlag.Equals("False") Then
                                //    ' Process FS Notes.
                                //    nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbersNoAlignment(v, language)
                            }
                            else if ((docmapID.Equals("C17") || docmapID.Equals("C18")
                                                             || docmapID.Equals("C19")
                                                             || docmapID.Equals("C20")
                                                             || docmapID.Equals("C21")
                                                             || docmapID.Equals("C23")
                                                             || docmapID.Equals("C26")
                                                             || docmapID.Equals("C27")
                                                             || docmapID.Equals("C29")
                                                             || docmapID.Equals("C31"))
                                    && (col > 1)
                                    && !rowref.Equals("1")
                                    && headerFlag.Equals("False"))
                            {
                                // Process FSCB Notes.
                                nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbersNoAlignment(v, _language);
                            }

                            // Special BlueID handling for test injections.
                            if ((nodeCell.SelectSingleNode("v").Attributes["ws-blueid-v-inject"] != null))
                            {
                                string x = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell.SelectSingleNode("v"), "ws-blueid-v-inject");
                                Log(Code.Constants.DEBUG, docmapID + " Cell Value injected via ws-blueid-v-inject with " + x);
                                nodeCell.SelectSingleNode("v").InnerText = x;
                            }

                            Log(Code.Constants.DEBUG, docmapID + " Cell Value (" + rowref + "," + colref + "," + hasColumnValues[col - 1].ToString() + ") = " + v + " --> " + nodeCell.SelectSingleNode("v").InnerText);
                        }
                    }

                    int realCol = 0;
                    for (int i = Information.UBound(hasColumnValues); i >= 0; i += -1)
                    {
                        if (hasColumnValues[i])
                        {
                            realCol = i + 1;
                            break;
                        }
                    }

                    _tableRealColumns.Add(docmapID, realCol);
                    Log(Code.Constants.DEBUG, docmapID + " maxCol=" + maxCol.ToString() + ", realCol=" + realCol.ToString());
                }


                // ****** Graph ******
                double yMaxAllFunds = 0;
                double yMinAllFunds = 0;
                foreach (XmlNode nodeChart in nodeCompositionParameters.SelectNodes("Content/ChartContent/Chart"))
                {
                    string docmapID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeChart, "docmapID");

                    if (TemplateCode.Equals("56") & docmapID.Equals("YY1"))
                        continue;
                    //

                    XmlNodeList nodelistGraphpoint = nodeChart.SelectNodes("ChartData/graphpoint");
                    foreach (XmlNode nodeGraphpoint in nodelistGraphpoint)
                    {
                        string y = Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "y", "0");

                        try
                        {
                            double yN = y.Length > 0 ? double.Parse(y) : 0;
                            yMaxAllFunds = yN > yMaxAllFunds ? yN : yMaxAllFunds;
                            yMinAllFunds = yN < yMinAllFunds ? yN : yMinAllFunds;
                        }
                        catch
                        {
                            Log(Code.Constants.SEVERE, "Failed to parse graphpoint y-value = " + y);
                        }
                    }
                }

                foreach (XmlNode nodeChart in nodeCompositionParameters.SelectNodes("Content/ChartContent/Chart"))
                {
                    ArrayList inputArray = new ArrayList();
                    string inputData = "Layout" + Code.Constants.TAB + "Language" + Code.Constants.TAB + "DocmapID" + Code.Constants.TAB + "Content" + Environment.NewLine;

                    string docmapID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeChart, "docmapID");
                    // Only addd unique entries (we can see the same docmapID if blacklining)
                    if (!_graphDocmapIDs.Contains(docmapID))
                        _graphDocmapIDs.Add(docmapID);
                    //

                    // This is for loggging only.
                    string asOfDate = Code.Utilities.GetNullableAttributeNamedItemValue(nodeChart, "asOfDate");

                    XmlNodeList nodelistGraphpoint = nodeChart.SelectNodes("ChartData/graphpoint");
                    double yMax = 0;
                    double yMin = 0;
                    int xNum = 0;
                    int yLT0 = 0;
                    //Case 8690 - May 20, 2015: Added for Desjardin to manage graph sub categories
                    int currentCategory = 0;
                    int tempCategory = 0;

                    foreach (XmlNode nodeGraphpoint in nodelistGraphpoint)
                    {
                        // Copy the docmapID to the graphpoint
                        XmlNode gpattr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-docmapID", String.Empty);
                        gpattr.Value = docmapID;
                        nodeGraphpoint.Attributes.SetNamedItem(gpattr);

                        //Case 8690
                        int? y2 = null;
                        if (Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "y2") != null)
                        {
                            int testValue;
                            if (int.TryParse(Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "y2"), out testValue))
                                y2 = testValue;
                            //
                        }

                        tempCategory = int.Parse(Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "x"));
                        if ((tempCategory != currentCategory & y2 == null))
                            currentCategory = tempCategory;
                        else if (y2 != null && currentCategory > 0)
                        {
                            XmlNode catNode = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-category", String.Empty);
                            catNode.Value = currentCategory.ToString();
                            nodeGraphpoint.Attributes.SetNamedItem(catNode);
                        }

                        //Copy the asOfDate if present
                        if (!String.IsNullOrEmpty(asOfDate))
                        {
                            XmlNode asOfDateNode = _requestXml.CreateNode(XmlNodeType.Attribute, "asOfDate", String.Empty);
                            asOfDateNode.Value = asOfDate;
                            nodeGraphpoint.Attributes.SetNamedItem(asOfDateNode);
                        }
                        //End Case 8690

                        if (String.IsNullOrEmpty(Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "y2")))
                        {
                            string x = Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "x");
                            string y = Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "y", "0");
                            Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + x + Code.Constants.TAB + y + Code.Constants.TAB + asOfDate);
                            inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + x + Code.Constants.TAB + y + Code.Constants.TAB + asOfDate + Environment.NewLine;
                            inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + x + Code.Constants.TAB + y);

                            try
                            {
                                bool nonemptyY = y.Length > 0;
                                double yN = nonemptyY ? double.Parse(y) : 0;
                                yMax = yN > yMax ? yN : yMax;
                                yMin = yN < yMin ? yN : yMin;

                                if (nonemptyY)
                                {
                                    if (yN < 0)
                                        yLT0 = yLT0 + 1;
                                    //

                                    xNum += 1;
                                }
                            }
                            catch
                            {
                                // Parsing exception.
                                Log(Code.Constants.SEVERE, "Failed to parse Graph " + docmapID + " y-value = " + y);
                            }
                        }
                    }

                    // These formulas determine a y-scale that is a multiple of 5
                    double yMaxscale = yMaxAllFunds;
                    int scale = 5;
                    if (yMaxAllFunds % scale > 0)
                        yMaxscale = scale * Code.Utilities.CustomRounding(yMaxAllFunds, scale) + scale;
                    //
                    double yMinscale = yMinAllFunds;
                    if (yMinAllFunds % scale < 0)
                        yMinscale = scale * (int)(yMinAllFunds / scale) - scale;
                    //

                    double yMid = yMinscale + ((yMaxscale - yMinscale) / 2);
                    double yLowerMid = yMinscale + ((yMaxscale - yMinscale) / 4);
                    double yUpperMid = yMaxscale - ((yMaxscale - yMinscale) / 4);

                    // Balance yMax to yMin
                    if (yMaxscale > -yMinscale)
                        yMinscale = -yMaxscale;
                    else if (yMinscale < -yMaxscale)
                        yMaxscale = -yMinscale;
                    //

                    Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".minscale" + Code.Constants.TAB + Strings.FormatNumber(yMinscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate);
                    Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".maxscale" + Code.Constants.TAB + Strings.FormatNumber(yMaxscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate);
                    inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".minscale" + Code.Constants.TAB + Strings.FormatNumber(yMinscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate + Environment.NewLine;
                    inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".maxscale" + Code.Constants.TAB + Strings.FormatNumber(yMaxscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate + Environment.NewLine;
                    inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".minscale" + Code.Constants.TAB + Strings.FormatNumber(yMinscale, 1, TriState.True, TriState.False, TriState.False));
                    inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".maxscale" + Code.Constants.TAB + Strings.FormatNumber(yMaxscale, 1, TriState.True, TriState.False, TriState.False));

                    int col = 1;
                    foreach (XmlNode nodeLabel in nodeChart.SelectNodes("ChartLabels/label"))
                    {
                        string nodeRef = Code.Utilities.GetNullableAttributeNamedItemValue(nodeLabel, "ref");
                        string v = nodeLabel.SelectSingleNode("v").InnerText;

                        XmlNode vattr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-docmapID", String.Empty);
                        vattr.Value = docmapID;
                        nodeLabel.SelectSingleNode("v").Attributes.SetNamedItem(vattr);

                        if (_language.Equals("fr-CA") & (nodeRef.EndsWith("_2") | nodeRef.EndsWith("_3")))
                            v = v.Replace(",", " ").Replace(".", ",");
                        //

                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + nodeRef.Replace("_2", "U").Replace("_1", "L") + Code.Constants.TAB + v + Code.Constants.TAB + asOfDate);
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + nodeRef.Replace("_2", "U").Replace("_1", "L") + Code.Constants.TAB + v + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + nodeRef.Replace("_2", "U").Replace("_1", "L") + Code.Constants.TAB + v);
                        col = col + 1;
                    }

                    if (_language.Equals("fr-CA"))
                    {
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + "ANNÉE" + Code.Constants.TAB + asOfDate);
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "POURCENTAGE (%)" + Code.Constants.TAB + asOfDate);

                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + (Layout.Equals("EMPIRE-MRFP") ? "EXERCICE" : "ANNÉE") + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "POURCENTAGE (%)" + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + (Layout.Equals("EMPIRE-MRFP") ? "EXERCICE" : "ANNÉE"));
                        inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "POURCENTAGE (%)");
                    }
                    else
                    {
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + "YEAR" + Code.Constants.TAB + asOfDate);
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "PERCENTAGE (%)" + Code.Constants.TAB + asOfDate);

                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + "YEAR" + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "PERCENTAGE (%)" + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + "YEAR");
                        inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "PERCENTAGE (%)");
                    }

                    // Oct 9, 14. Add for Desjardins FF.
                    // 2018-03-29: Miles M - Modifying this so that if the current document ends in ESD (an ETF document), to output the ff3bText we found earlier
                    //                       (which should actually be the e3b text)
                    if (isEsdDocument)
                        inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + "E3b" + Code.Constants.TAB + ff3bText);
                    else
                        inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + "FF3b" + Code.Constants.TAB + ff3bText);
                    //

                    // Apr 1, 2015. Add extra data for Exstream to use in charts
                    inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + "MasterFundCode" + Code.Constants.TAB + _masterFundCode);
                    inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + "DocumentCode" + Code.Constants.TAB + _masterFundCode);
                    inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + "TemplateCode" + Code.Constants.TAB + TemplateCode);
                    inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + "Layout" + Code.Constants.TAB + Layout);
                    inputArray.Add(Layout + Code.Constants.TAB + _language + Code.Constants.TAB + "Language" + Code.Constants.TAB + _language);

                    //Get/Create the job
                    ChartJob chartJob = _chartJobs[docmapID] as ChartJob;
                    if (chartJob == null)
                    {
                        chartJob = new ChartJob(ref _logmsgs, _outputPath, _envPath, _cachePath, TemplateCode);
                        chartJob.AddProperty(Code.Constants.CHART_BASE_NAME, BaseName + "." + docmapID.Replace(" ", "_"));
                        chartJob.AddProperty(Code.Constants.DOCUMENT_MAP_ID, docmapID);

                        // Store the chartJob
                        _chartJobs.Add(docmapID, chartJob);
                    }

                    // Get/Create the template
                    TemplateDocumentChart chartTemplate = chartJob.ChartTemplate;
                    if (chartTemplate == null)
                    {
                        chartTemplate = new TemplateDocumentChart(ref _logmsgs, _outputPath, _envPath, docmapID);
                        chartTemplate.Initialize(RequestID, Code.Utilities.GetPossibleMissingValue(graphText, docmapID + "h"), Code.Utilities.GetPossibleMissingValue(graphText, docmapID + "f"));
                        chartTemplate.InitializeCoreMetaData(_language, Layout, TemplateCode, _masterFundCode, ref _textDocmapIDs, ref _tableDocmapIDs, ref _graphDocmapIDs, ref _tableRealColumns);

                        // Store the template into the job, and initialize the property.
                        chartJob.ChartTemplate = chartTemplate;
                    }

                    // Store this input.
                    chartTemplate.AddGraph(ref inputArray, xNum, yLT0, asOfDate);
                }

                // ****** DocumentJob ******
                DocumentJob = new DocumentJob(ref _logmsgs, _outputPath, _envPath, _cachePath);
                DocumentJob.AddProperty(Code.Constants.DOCUMENT_REQUEST_ID, RequestID);
                DocumentJob.AddProperty(Code.Constants.DOCUMENT_BASE_NAME, BaseName);
                DocumentJob.AddProperty(Code.Constants.DOCUMENT_TEMPLATE_CODE, TemplateCode);
                DocumentJob.RequestXml = _requestXml;

                // Create the templates
                TemplateDocumentDriver driverTemplate = new TemplateDocumentDriver(ref _logmsgs, _outputPath, _envPath);
                driverTemplate.InitializeCoreMetaData(_language, Layout, TemplateCode, _masterFundCode, ref _textDocmapIDs, ref _tableDocmapIDs, ref _graphDocmapIDs, ref _tableRealColumns);
                DocumentJob.DriverTemplate = driverTemplate;

                TemplateDocumentDefault defaultTemplate = new TemplateDocumentDefault(ref _logmsgs, _outputPath, _envPath);
                defaultTemplate.InitializeCoreMetaData(_language, Layout, TemplateCode, _masterFundCode, ref _textDocmapIDs, ref _tableDocmapIDs, ref _graphDocmapIDs, ref _tableRealColumns);
                DocumentJob.DefaultTemplate = defaultTemplate;

                // Add the Graphs data.
                foreach (string docmapID in _graphDocmapIDs)
                {
                    ChartJob job = _chartJobs[docmapID] as ChartJob;
                    if (job != null)
                        DocumentJob.AddGraphInputColumns(job.GetColumnsForGraphsInput());
                    //
                }

                // **** Sub Document Jobs ****
                if (IsBatch)
                {
                    if (Layout.EndsWith("CB"))
                    {
                        _variantDocJobs.Add(CreateSubDocumentJob("-S1"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S3"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S5"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S6"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S7"));
                    }
                    if (Layout.EndsWith("PROSPECTUS"))
                    {
                        _variantDocJobs.Add(CreateSubDocumentJob("-S1"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S3"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S5"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S6"));
                        _variantDocJobs.Add(CreateSubDocumentJob("-S7"));
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE, ex.Message + ex.StackTrace);
                return -1;
            }
        }

        #endregion

        #region Private Methods

        private void WriteLog(string outputFileName, bool showValues)
        {
            try
            {
                Encoding encoding = Encoding.GetEncoding(1252);
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, encoding))
                {
                    if (showValues)
                    {
                        FileStr.Write("------------- values -------------------" + Environment.NewLine);
                        FileStr.Write("RequestID:" + Code.Constants.TAB + RequestID + Environment.NewLine);
                        FileStr.Write("RequestType:" + Code.Constants.TAB + _requestType + Environment.NewLine);
                        FileStr.Write("RequestType:" + Code.Constants.TAB + DocumentType + Environment.NewLine);
                        FileStr.Write("Language:" + Code.Constants.TAB + _language + Environment.NewLine);
                        FileStr.Write("Layout:" + Code.Constants.TAB + Layout + Environment.NewLine);
                        FileStr.Write("TemplateCode:" + Code.Constants.TAB + TemplateCode + Environment.NewLine);
                        foreach (string docmapID in _textDocmapIDs)
                            FileStr.Write("Text Docmap: " + Code.Constants.TAB + docmapID + Environment.NewLine);
                        foreach (string docmapID in _tableDocmapIDs)
                            FileStr.Write("Table Docmap: " + Code.Constants.TAB + docmapID + Environment.NewLine);
                        //
                    }

                    FileStr.Write("------------- log messages -------------" + Environment.NewLine);
                    foreach (string msg in _logmsgs)
                        FileStr.Write(msg + Environment.NewLine);
                    //
                }
            }
            catch
            {
            }
        }

        private string XPrepFileName(string docmapID)
        {
            return docmapID.Replace(" ", "_");
        }

        private DocumentJob CreateSubDocumentJob(string subkey)
        {
            DocumentJob subdocJob = DocumentJob.ShallowCopy();
            subdocJob.AddProperty(Code.Constants.DOCUMENT_BASE_NAME, BaseName + subkey);
            subdocJob.AddProperty(Code.Constants.DOCUMENT_REQUEST_ID, RequestID + subkey);
            subdocJob.AddProperty(Code.Constants.DOCUMENT_TEMPLATE_CODE, TemplateCode + subkey);

            TemplateDocumentDriver subdriverTemplate = new TemplateDocumentDriver(ref _logmsgs, _outputPath, _envPath);
            subdriverTemplate.InitializeCoreMetaData(_language, Layout, TemplateCode + subkey, _masterFundCode, ref _textDocmapIDs, ref _tableDocmapIDs, ref _graphDocmapIDs, ref _tableRealColumns);
            subdocJob.DriverTemplate = subdriverTemplate;

            return subdocJob;
        }

        #endregion
    }
}