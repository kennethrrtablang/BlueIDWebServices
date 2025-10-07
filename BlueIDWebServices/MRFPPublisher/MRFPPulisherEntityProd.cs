using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class MRFPPublisherEntityProd
    {
        #region Private Members

        private XmlDocument _requestXml;
        private ArrayList _logmsgs = new ArrayList();
        private ArrayList _textDocmapIDs = new ArrayList();
        private ArrayList _tableDocmapIDs = new ArrayList();
        private ArrayList _graphDocmapIDs = new ArrayList();
        private ArrayList _graphBlacklineFileNames = new ArrayList();
        private Hashtable _tableRealColumns = new Hashtable();
        private Hashtable _graphDataInputs = new Hashtable();
        private Hashtable _graphAsOfDates = new Hashtable();
        private Hashtable _graphExtras = new Hashtable();
        private Hashtable _graphText = new Hashtable();
        private Hashtable _graphFileNameTemplateSuffixTable = new Hashtable();
        private string _outputPath;
        private string _envPath;
        private string _requestType;
        private string _language;
        private string _masterFundCode;
        private string _batch;
        private string _driverFileName;

        #endregion

        #region Constructor

        public MRFPPublisherEntityProd(XmlDocument requestXml, string putputPath, string envPath)
        {
            _requestXml = requestXml;
            _outputPath = putputPath;
            _envPath = envPath;

            GraphFileNames = new ArrayList();
        }

        #endregion

        #region Public Properties

        public string RequestID { get; private set; }
        public string TemplateCode { get; private set; }
        public string DocumentType { get; private set; }
        public string Layout { get; private set; }
        public ArrayList GraphFileNames { get; private set; }

        #endregion

        #region Private Methods

        private void Log(string level, string msg)
        {
            _logmsgs.Add("[" + level + "]" + Code.Constants.TAB + msg);
        }

        private void WriteLog(string outputFileName, bool showValues)
        {
            try
            {
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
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
                        foreach (string fname in GraphFileNames)
                            FileStr.Write("Graph Filename: " + Code.Constants.TAB + fname + Environment.NewLine);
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

        private string PrepFileName(string docmapID)
        {
            return docmapID.Replace(" ", "_");
        }

        private void WriteGraphInputData(string outputFileNamePrefix)
        {
            try
            {
                System.Text.Encoding EncodingOut = System.Text.Encoding.GetEncoding(1252);
                foreach (string docmapID in _graphDocmapIDs)
                {
                    string dataInputs = _graphDataInputs[docmapID].ToString();
                    string filename = outputFileNamePrefix + "." + PrepFileName(docmapID);

                    // I'll need these xNums to determine the template.
                    string oldXNum = String.Empty;
                    string newXNum = String.Empty;

                    // Handle blackline
                    ArrayList asOfDateArray = _graphAsOfDates[docmapID] as ArrayList;
                    if ((asOfDateArray.Count == 1))
                    {
                        // Not a blackline. Just pull back the xNum as 'newXNum' and default old to 0
                        oldXNum = "0";
                        newXNum = _graphExtras["xNum." + docmapID].ToString();

                    }
                    else if ((asOfDateArray.Count > 1))
                    {
                        dynamic oldDate = asOfDateArray[0];
                        dynamic newDate = asOfDateArray[asOfDateArray.Count - 1];
                        dataInputs = dataInputs.Replace(oldDate, "old");
                        dataInputs = dataInputs.Replace(newDate, "new");

                        _graphBlacklineFileNames.Add(filename);
                        Log(Code.Constants.DEBUG, "Blackline chart for " + docmapID + ". Found " + asOfDateArray.Count.ToString() + " Charts, using oldDate=" + oldDate + " newDate=" + newDate);

                        // Adjust Extras data.
                        oldXNum = _graphExtras["xNum." + docmapID + "." + oldDate];
                        newXNum = _graphExtras["xNum." + docmapID + "." + newDate];
                        if ((oldXNum.Equals(newXNum)))
                            _graphExtras["xNum." + docmapID] = oldXNum;
                        else
                            _graphExtras["xNum." + docmapID] = "<del>" + oldXNum + "</del><ins>" + newXNum + "</ins>";
                        //

                        string oldYLT0 = _graphExtras["yLT0." + docmapID + "." + oldDate];
                        string newYLT0 = _graphExtras["yLT0." + docmapID + "." + newDate];
                        if ((oldYLT0.Equals(newYLT0)))
                            _graphExtras["yLT0." + docmapID] = oldYLT0;
                        else
                            _graphExtras["yLT0." + docmapID] = "<del>" + oldYLT0 + "</del><ins>" + newYLT0 + "</ins>";
                        //
                    }

                    GraphFileNames.Add(filename);

                    // From the xNum, determine the graphpointCount.
                    // This is risky. The logic is specific to TD blackline, but it's used for everyone.
                    int inewXNum = Information.IsNumeric(newXNum) ? Convert.ToInt32(newXNum) : 0;
                    int ioldXNum = Information.IsNumeric(oldXNum) ? Convert.ToInt32(oldXNum) : 0;
                    int graphpointCount = inewXNum > ioldXNum ? inewXNum : ioldXNum;

                    if (docmapID.StartsWith("FF22b"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-FF22b");
                    else if (docmapID.StartsWith("FF17"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-FF17");
                    else if (graphpointCount <= 5 & docmapID.StartsWith("IM1a"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-IM1a5");
                    else if (graphpointCount <= 10 & docmapID.StartsWith("IM1a"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-IM1a10");
                    else if (docmapID.StartsWith("IM1a"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-IM1a");
                    else if (graphpointCount <= 5 & docmapID.StartsWith("IM2a"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-IM2a5");
                    else if (graphpointCount <= 10 & docmapID.StartsWith("IM2a"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-IM2a10");
                    else if (docmapID.StartsWith("IM2a"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-IM2a");
                    else if (docmapID.StartsWith("YY1"))
                        _graphFileNameTemplateSuffixTable.Add(filename, "-YY1");
                    else
                        _graphFileNameTemplateSuffixTable.Add(filename, String.Empty);
                    //

                    using (StreamWriter sw = new StreamWriter(filename, false, EncodingOut))
                        sw.Write(dataInputs);
                    //
                }
            }
            catch
            {
            }
        }

        private void WriteGraphInit(string baseName, string outputFileName)
        {
            try
            {
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
                {
                    FileStr.Write("docmapID" + Code.Constants.TAB + "tifFile" + Code.Constants.TAB + "textAbove" + Code.Constants.TAB + "textBelow" + Code.Constants.TAB + "xNum" + Code.Constants.TAB + "yLT0" + Environment.NewLine);
                    int count = 0;

                    foreach (string docmapID in _graphDocmapIDs)
                    {
                        string headerText = _graphText[docmapID + "h"].ToString();
                        string footerText = _graphText[docmapID + "f"].ToString();
                        string hID = docmapID.StartsWith("MFF2") ? "MFF2" : (docmapID.StartsWith("M15") ? "M15" : (docmapID.StartsWith("M32") ? "M32" : String.Empty));
                        if (docmapID.StartsWith("FF22b"))
                            hID = "FF22b";
                        else if (docmapID.StartsWith("FF17"))
                            hID = "FF17";
                        else if (docmapID.StartsWith("IM1a"))
                            hID = "IM1a";
                        else if (docmapID.StartsWith("IM2a"))
                            hID = "IM2a";
                        else if (docmapID.StartsWith("YY1"))
                            hID = "YY1";
                        //

                        dynamic xNum = _graphExtras["xNum." + docmapID];
                        dynamic yLT0 = _graphExtras["yLT0." + docmapID];

                        FileStr.Write(hID + Code.Constants.TAB + _outputPath + "chart/" + baseName + "." + PrepFileName(docmapID) + ".tif" + Code.Constants.TAB + headerText + Code.Constants.TAB + footerText + Code.Constants.TAB + xNum + Code.Constants.TAB + yLT0 + Environment.NewLine);
                        count += 1;
                    }

                    if (count == 0)
                        FileStr.Write("X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Environment.NewLine);
                    //
                }
            }
            catch
            {
            }
        }

        private string GetBaseName()
        {
            return Layout + "." + TemplateCode + "." + _masterFundCode + "." + _language + "." + RequestID + "." + DateTime.Now.Ticks.ToString();
        }

        private string CleanRequestXml()
        {
            string payload = _requestXml.InnerXml;

            StringBuilder sb = new StringBuilder(payload.Length);
            try
            {
                for (int i = 0; i < payload.Length; i++)
                {
                    char c = payload[i];
                    int iv = Code.Utilities.RetAsciiCode(c);
                    if (iv > 127)
                        sb.Append("&#" + iv.ToString() + ";");
                    else
                        sb.Append(c);
                    //
                }

                Log(Code.Constants.DEBUG, "HERE: " + sb.ToString());
                payload = sb.ToString();

            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE, ex.ToString());
            }

            // Transform xml
            payload = payload.Replace("<PublisherRequest>", "<MRFPPublisherRequest>");
            payload = payload.Replace("<PublisherRequest ", "<MRFPPublisherRequest ");
            payload = payload.Replace("</PublisherRequest>", "</MRFPPublisherRequest>");
            payload = payload.Replace("<DocumentCode>", "<MasterFundCode>");
            payload = payload.Replace("</DocumentCode>", "</MasterFundCode>");

            return payload;
        }

        private void CleanXml()
        {
            try
            {
                foreach (XmlNode nodeV in _requestXml.GetElementsByTagName("v"))
                {
                    string vX = String.Empty;
                    string v = nodeV.InnerXml;
                    for (int i = 0; i <= v.Length; i++)
                    {
                        char c = v[i];

                        int iv = Strings.AscW(c);

                        if (iv > 127)
                            vX = vX + "&#" + iv.ToString() + ";";
                        else
                            vX = vX + c;
                        //
                    }

                    Log(Code.Constants.DEBUG, "CLEAN: " + v + " -> " + vX);

                    nodeV.InnerXml = vX;
                }

                Log(Code.Constants.DEBUG, "HERE: " + _requestXml.InnerXml);
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE, ex.ToString());
            }
        }

        private void WriteDriver(string outputFileName)
        {
            string DEFAULT_DRIVER_FILE = "driver-template12.xml";
            string driverTemplateName = _envPath + "driver-template" + TemplateCode + ".xml";
            RulesEngine rulesEngine = new RulesEngine(ref _language, ref _masterFundCode, ref _textDocmapIDs, ref _tableDocmapIDs, ref _graphDocmapIDs);

            try
            {
                if (!File.Exists(driverTemplateName))
                {
                    _driverFileName = DEFAULT_DRIVER_FILE;
                }
                else
                {
                    XmlDocument doc = new XmlDocument();
                    doc.LoadXml(File.ReadAllText(driverTemplateName, System.Text.Encoding.GetEncoding("utf-8")));

                    string keyTracker = String.Empty;
                    ArrayList removeNodes = new ArrayList();

                    XmlNode root = doc.FirstChild;

                    // Process any Algorithms
                    foreach (XmlNode nodeAlgorithm in doc.GetElementsByTagName("wsBlueidAlgorithm"))
                    {
                        removeNodes.Add(nodeAlgorithm);
                        string logic = Code.Utilities.GetNullableAttributeNamedItemValue(nodeAlgorithm, "logic");
                        string criteria = Code.Utilities.GetNullableAttributeNamedItemValue(nodeAlgorithm, "criteria");
                        string exclude = Code.Utilities.GetNullableAttributeNamedItemValue(nodeAlgorithm, "exclude", "_NULL_");

                        XmlNode nodeToClone = nodeAlgorithm.FirstChild;

                        // Custom Blue ID algorithms!!!
                        if (logic.Equals("forEach") & criteria.StartsWith("Table:"))
                        {
                            // forEach Table algorithm.
                            string keyDocmap = criteria.Substring(6);

                            // First, find the tables that match the criteria.
                            ArrayList matchingTables = new ArrayList();
                            foreach (string docmapID in _tableDocmapIDs)
                            {
                                if ((docmapID.Equals(exclude)))
                                    continue;
                                if ((docmapID.StartsWith(keyDocmap)))
                                    matchingTables.Add(docmapID);
                                //
                            }

                            // Initialize some variables.
                            XmlNode insertAfterNode = nodeAlgorithm;
                            int tableCount = matchingTables.Count;

                            // Loop over these tables.
                            foreach (string docmapID in matchingTables)
                            {
                                XmlNode newNode = nodeToClone.Clone();
                                ArrayList entitiesToRemove = new ArrayList();

                                // Copy the Entities, run inclusion rules as needed.
                                foreach (XmlNode currEntity in newNode.ChildNodes)
                                {
                                    if ((currEntity.InnerText.Equals("{Table:DocmapID}")))
                                        currEntity.InnerText = docmapID;
                                    //

                                    string includeWhen = Code.Utilities.GetNullableAttributeNamedItemValue(currEntity, "includeWhen");
                                    if ((includeWhen.Equals("Last") & tableCount > 1))
                                        entitiesToRemove.Add(currEntity);
                                    else if ((includeWhen.Equals("notLast") & tableCount == 1))
                                        entitiesToRemove.Add(currEntity);
                                    else if ((includeWhen.Equals("First") & tableCount < matchingTables.Count))
                                        entitiesToRemove.Add(currEntity);
                                    else if ((includeWhen.Equals("NotFirst") & tableCount == matchingTables.Count))
                                        entitiesToRemove.Add(currEntity);
                                    //
                                }

                                // Remove any Entities
                                foreach (XmlNode removeEntity in entitiesToRemove)
                                    removeEntity.ParentNode.RemoveChild(removeEntity);
                                //

                                // Insert new node.
                                nodeAlgorithm.ParentNode.InsertAfter(newNode, insertAfterNode);
                                insertAfterNode = newNode;
                                tableCount = tableCount - 1;
                            }
                        }
                    }

                    // Evaluate BreakFlowContainer includeWhen logic
                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("BreakFlowContainer"))
                    {
                        if (!rulesEngine.IncludeNode(nodeContainer))
                        {
                            removeNodes.Add(nodeContainer);
                            Log(Code.Constants.DEBUG, "Container node to be removed.");
                        }
                    }

                    // Evaluate SectionContainer includeWhen logic
                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("SectionContainer"))
                    {
                        // Run inclusion rules on entities.
                        foreach (XmlNode currEntity in nodeContainer)
                        {
                            try
                            {
                                string entityName = currEntity.Name;
                                // Protect against Container entities
                                if (!entityName.EndsWith("Container"))
                                {
                                    string entityIncludeWhen = Code.Utilities.GetNullableAttributeNamedItemValue(currEntity, "includeWhen");
                                    Log(Code.Constants.DEBUG, "Entity Inclusion. " + entityName + " includeWhen=" + entityIncludeWhen);
                                    if ((entityIncludeWhen.StartsWith("Table:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(6);
                                        if (_tableDocmapIDs.Contains(keyDocmap))
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        else
                                        {
                                            removeNodes.Add(currEntity);
                                            Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                                        }
                                    }
                                    else if ((entityIncludeWhen.StartsWith("NoTable:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(8);
                                        if (!_tableDocmapIDs.Contains(keyDocmap))
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        else
                                        {
                                            removeNodes.Add(currEntity);
                                            Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                                        }
                                    }
                                    else if (entityIncludeWhen.StartsWith("And(") & entityIncludeWhen.EndsWith(")"))
                                    {
                                        if (!rulesEngine.IncludeNode(currEntity))
                                        {
                                            removeNodes.Add(currEntity);
                                            Log(Code.Constants.DEBUG, "Container node " + entityIncludeWhen + " to be removed.");
                                        }
                                    }
                                }

                            }
                            catch
                            {
                            }
                        }
                    }

                    // Evaluate TableContainer includeWhen logic

                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("TableContainer"))
                    {
                        bool skip = false;
                        if (!rulesEngine.IncludeNode(nodeContainer))
                        {
                            removeNodes.Add(nodeContainer);
                            Log(Code.Constants.DEBUG, "Container node to be removed.");
                            skip = true;
                        }

                        // Run inclusion rules on TableContainer entities.
                        if (!skip)
                        {
                            foreach (XmlNode currEntity in nodeContainer)
                            {
                                try
                                {
                                    string entityName = currEntity.Name;
                                    string entityIncludeWhen = Code.Utilities.GetNullableAttributeNamedItemValue(currEntity, "includeWhen");
                                    Log(Code.Constants.DEBUG, "Entity Inclusion. " + entityName + " includeWhen=" + entityIncludeWhen);
                                    if ((entityIncludeWhen.StartsWith("Table:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(6);
                                        if (_tableDocmapIDs.Contains(keyDocmap))
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        else
                                        {
                                            removeNodes.Add(currEntity);
                                            Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                                        }
                                    }
                                    else if ((entityIncludeWhen.StartsWith("Text:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(5);
                                        if (_textDocmapIDs.Contains(keyDocmap))
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        else
                                        {
                                            removeNodes.Add(currEntity);
                                            Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                                        }
                                    }
                                }
                                catch
                                {
                                }
                            }
                        }
                    }

                    // Evaluate NoTableContainer includeWhen logic
                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("NoTableContainer"))
                    {
                        if (!rulesEngine.IncludeNode(nodeContainer))
                        {
                            removeNodes.Add(nodeContainer);
                            Log(Code.Constants.DEBUG, "NoTableContainer node " + Code.Utilities.GetNullableAttributeNamedItemValue(nodeContainer, "includeWhen") + " to be removed.");
                        }
                    }

                    // Evaluate TextContainer includeWhen logic
                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("TextContainer"))
                    {
                        string includeWhen = Code.Utilities.GetNullableAttributeNamedItemValue(nodeContainer, "includeWhen");
                        if ((includeWhen.StartsWith("Table:")))
                        {
                            string keyDocmap = includeWhen.Substring(6);
                            if (_tableDocmapIDs.Contains(keyDocmap))
                                keyTracker = keyTracker + "." + keyDocmap;
                            else
                            {
                                removeNodes.Add(nodeContainer);
                                Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                            }
                        }
                        else if ((includeWhen.StartsWith("Text:")))
                        {
                            string keyDocmap = includeWhen.Substring(5);
                            if (_textDocmapIDs.Contains(keyDocmap))
                                keyTracker = keyTracker + "." + keyDocmap;
                            else
                            {
                                removeNodes.Add(nodeContainer);
                                Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                            }
                        }
                    }

                    // Evaluate Container includeWhen logic
                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("Container"))
                    {
                        string includeWhen = Code.Utilities.GetNullableAttributeNamedItemValue(nodeContainer, "includeWhen");
                        if ((includeWhen.StartsWith("Table:")))
                        {
                            string keyDocmap = includeWhen.Substring(6);
                            if (_tableDocmapIDs.Contains(keyDocmap))
                                keyTracker = keyTracker + "." + keyDocmap;
                            else
                            {
                                removeNodes.Add(nodeContainer);
                                Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                            }
                        }
                        else if ((includeWhen.StartsWith("Text:")))
                        {
                            string keyDocmap = includeWhen.Substring(5);
                            if (_textDocmapIDs.Contains(keyDocmap))
                                keyTracker = keyTracker + "." + keyDocmap;
                            else
                            {
                                removeNodes.Add(nodeContainer);
                                Log(Code.Constants.DEBUG, "Container node " + keyDocmap + " to be removed.");
                            }
                        }
                    }

                    // First remove nodes from XmlDocument.
                    foreach (XmlNode NodeContainer in removeNodes)
                        NodeContainer.ParentNode.RemoveChild(NodeContainer);
                    //

                    // Move into Section
                    foreach (XmlNode nodePage in doc.GetElementsByTagName("Page"))
                    {
                        if (nodePage.HasChildNodes)
                        {
                            XmlNode nodeSectionContainer = doc.CreateNode(XmlNodeType.Element, "SectionContainer", String.Empty);

                            foreach (XmlNode node in nodePage.ChildNodes)
                                if (!(node.Name.Equals("SectionContainer")))
                                    nodeSectionContainer.AppendChild(node.Clone());
                            //

                            // ***** Dec 3rd. Disable this from happening...!!!
                            nodePage.AppendChild(nodeSectionContainer);

                        }
                        else
                        {
                            Log(Code.Constants.DEBUG, "Page doesn't have children");
                        }
                    }

                    Log(Code.Constants.DEBUG, "Saving Driver. For reference, tracking name no longer used, but would have been : " + "driver-template" + TemplateCode + "." + _masterFundCode + "." + _language + keyTracker + ".xml");
                    doc.Save(outputFileName);
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.DEBUG, "Driver Exception " + ex.ToString());
                _driverFileName = DEFAULT_DRIVER_FILE;
            }

            Log(Code.Constants.DEBUG, "Driver is " + _driverFileName);
        }

        private void WriteDefault(string outputFileName)
        {
            string defaultDriverFile = "default-template12.xml";
            string defaultTemplateName = _envPath + "default-template" + TemplateCode + ".xml";

            try
            {
                if ((!File.Exists(defaultTemplateName)))
                {
                    // I guess we should return the default.
                    Log(Code.Constants.SEVERE, "No default template.");
                }
                else
                {
                    XmlDocument doc = new XmlDocument();
                    doc.LoadXml(File.ReadAllText(defaultTemplateName, System.Text.Encoding.GetEncoding("utf-8")));
                    ArrayList removeNodes = new ArrayList();
                    XmlNode root = doc.FirstChild;

                    // Process any Algorithms
                    foreach (XmlNode nodeAlgorithm in doc.GetElementsByTagName("wsBlueidAlgorithm"))
                    {
                        removeNodes.Add(nodeAlgorithm);
                        string logic = Code.Utilities.GetNullableAttributeNamedItemValue(nodeAlgorithm, "logic");
                        string criteria = Code.Utilities.GetNullableAttributeNamedItemValue(nodeAlgorithm, "criteria");
                        string exclude = Code.Utilities.GetNullableAttributeNamedItemValue(nodeAlgorithm, "exclude", "_NULL_");

                        // Custom Blue ID algorithms!!!
                        if (logic.Equals("forEach") & criteria.StartsWith("Table:"))
                        {
                            // forEach Table algorithm.
                            string keyDocmap = criteria.Substring(6);

                            // First, find the tables that match the criteria.
                            ArrayList matchingTables = new ArrayList();
                            foreach (string docmapID in _tableDocmapIDs)
                            {
                                if ((docmapID.Equals(exclude)))
                                    continue;
                                if ((docmapID.StartsWith(keyDocmap)))
                                    matchingTables.Add(docmapID);
                                //
                            }

                            // Initialize some variables.
                            XmlNode insertAfterNode = nodeAlgorithm;

                            // Loop over these tables.
                            foreach (string docmapID in matchingTables)
                            {
                                int realCols = (int)_tableRealColumns[docmapID];
                                string includeWhenMatch = realCols.ToString() + "DataColumns";

                                foreach (XmlNode testNodeForInclusion in nodeAlgorithm.SelectNodes("TableRowRules"))
                                {
                                    string includeWhen = Code.Utilities.GetNullableAttributeNamedItemValue(testNodeForInclusion, "includeWhen");

                                    if ((includeWhen.Equals(includeWhenMatch)))
                                    {
                                        XmlNode newNode = testNodeForInclusion.Clone();
                                        XmlNode childNode = newNode.Attributes.GetNamedItem("docmapID");
                                        if (childNode != null)
                                            childNode.Value = docmapID;
                                        //

                                        foreach (XmlNode subnode in newNode.SelectNodes("TableRowRule"))
                                        {
                                            childNode = subnode.Attributes.GetNamedItem("docmapID");
                                            if (childNode != null)
                                                childNode.Value = docmapID;
                                            //
                                        }

                                        nodeAlgorithm.ParentNode.InsertAfter(newNode, insertAfterNode);
                                        insertAfterNode = newNode;
                                    }
                                }
                            }
                        }
                    }

                    foreach (XmlNode NodeContainer in removeNodes)
                        NodeContainer.ParentNode.RemoveChild(NodeContainer);
                    //

                    removeNodes.Clear();

                    foreach (XmlNode nodeTRR in doc.GetElementsByTagName("TableRowRule"))
                    {
                        string trrLanguage = Code.Utilities.GetNullableAttributeNamedItemValue(nodeTRR, "language");

                        if (trrLanguage.Equals("{Request:Language}"))
                            nodeTRR.Attributes.GetNamedItem("language").Value = _language;
                        else if (!trrLanguage.Equals(_language))
                            removeNodes.Add(nodeTRR); // Delete this TableRowRule.
                        //
                    }

                    foreach (XmlNode NodeContainer in removeNodes)
                        NodeContainer.ParentNode.RemoveChild(NodeContainer);
                    //

                    doc.Save(outputFileName);

                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.DEBUG, "Driver Exception " + ex.ToString());
                _driverFileName = defaultDriverFile;
            }
        }

        #endregion

        #region Public Methods

        public bool IsBatch()
        {
            return _batch.Equals("true");
        }

        public bool DoBlacklineChartComposition(string filename)
        {
            return _graphBlacklineFileNames.Contains(filename);
        }

        public string GetChartTemplateSuffix(string filename)
        {
            return _graphFileNameTemplateSuffixTable[filename].ToString();
        }

        public string SaveToDisk()
        {
            string baseName = GetBaseName();
            try
            {
                using (StreamWriter FileStr = new StreamWriter(_outputPath + "xml/" + baseName + ".xml", false, Encoding.GetEncoding(1252)))
                    FileStr.Write(CleanRequestXml());
                //
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE, "SaveToDisk: " + ex.ToString());
            }

            _requestXml.Save(_outputPath + "xml/old-" + baseName + ".xml");

            WriteDriver(_outputPath + "driver/" + baseName + ".xml");
            WriteDefault(_outputPath + "default/" + baseName + ".xml");
            WriteGraphInputData(_outputPath + "chart/" + baseName);
            WriteGraphInit(baseName, _outputPath + "chart/" + baseName + ".txt");
            WriteLog(_outputPath + "debug/" + baseName + ".log", true);

            return baseName;
        }

        public int DoLogic()
        {
            MRFPNumericFormatter formatter = new MRFPNumericFormatter();
            BlacklineTagCleaner blacklineTagCleaner = new BlacklineTagCleaner();

            string testx = "<<ins>p>Test</p> <</ins>ul>";
            Log(Code.Constants.DEBUG, "Testing Blackline XML: in =" + testx);
            Log(Code.Constants.DEBUG, "Testing Blackline XML: out=" + blacklineTagCleaner.CleanText(testx));

            try
            {
                XmlNode nodeMRFPPublisherRequest = _requestXml.FirstChild;
                XmlNode nodeCompositionParameters = nodeMRFPPublisherRequest.SelectSingleNode("CompositionParameters");

                RequestID = nodeMRFPPublisherRequest.SelectSingleNode("RequestID").InnerText;
                _requestType = nodeMRFPPublisherRequest.SelectSingleNode("RequestType").InnerText;
                DocumentType = nodeCompositionParameters.SelectSingleNode("DocumentType") == null ? String.Empty : nodeMRFPPublisherRequest.SelectSingleNode("DocumentType").InnerText;
                _language = nodeCompositionParameters.SelectSingleNode("Language").InnerText;
                Layout = nodeCompositionParameters.SelectSingleNode("Layout").InnerText.Replace("_", "-");
                nodeCompositionParameters.SelectSingleNode("Layout").InnerText = Layout;
                TemplateCode = nodeCompositionParameters.SelectSingleNode("TemplateCode").InnerText;
                _batch = nodeMRFPPublisherRequest.SelectSingleNode("Batch") == null ? String.Empty : nodeMRFPPublisherRequest.SelectSingleNode("Batch").InnerText;

                //masterFundCode = nodeCompositionParameters("MasterFundCode").InnerText
                if ((nodeCompositionParameters.SelectSingleNode("DocumentCode") != null))
                    _masterFundCode = nodeCompositionParameters.SelectSingleNode("DocumentCode").InnerText;
                else
                    _masterFundCode = nodeCompositionParameters.SelectSingleNode("MasterFundCode").InnerText;
                //

                // ****** Text ******
                XmlNodeList nodelistText = nodeCompositionParameters.SelectNodes("Content/TextContent/Text");
                foreach (XmlNode nodeText in nodelistText)
                {
                    string docmapID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeText, "docmapID");
                    string v = nodeText.InnerText.Replace(Constants.vbLf, String.Empty);

                    Log(Code.Constants.DEBUG, docmapID + " Text = " + v);
                    v = blacklineTagCleaner.CleanText(v);
                    Log(Code.Constants.DEBUG, docmapID + " TextB= " + v);
                    //Log(Code.Constants.SEVERE, blacklineTagCleaner.getDebug())

                    nodeText.InnerText = v;

                    if ((docmapID.StartsWith("MFF1")))
                        if (!(v.StartsWith("<p>")))
                            nodeText.InnerText = "<p>" + v + "</p>";
                    //

                    _textDocmapIDs.Add(docmapID);

                    if ((docmapID.StartsWith("M15") | docmapID.StartsWith("M32")))
                        _graphText.Add(docmapID, v);
                    //
                }

                // ****** Table ******
                MRFPFinancialStatementTransformer transformer = new MRFPFinancialStatementTransformer(formatter, _language, _masterFundCode);
                XmlNodeList nodelistTable = nodeCompositionParameters.SelectNodes("Content/TableContent/Table");

                foreach (XmlNode nodeTable in nodelistTable)
                {
                    if ((nodeTable.Attributes.GetNamedItem("docmapID") == null))
                        continue;
                    //

                    string docmapID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeTable, "docmapID");
                    if ((docmapID.Equals("F2")))
                    {
                        transformer.F2TableNode = nodeTable;
                        continue;
                    }
                    else if ((docmapID.Equals("F3")))
                    {
                        transformer.F3TableNode = nodeTable;
                        continue;
                    }
                    else if ((docmapID.Equals("F4")))
                    {
                        transformer.F4TableNode = nodeTable;
                        continue;
                    }
                    else if ((docmapID.Equals("F6")))
                    {
                        transformer.F6TableNode = nodeTable;
                        continue;
                    }
                    else if ((docmapID.Equals("F20a")))
                    {
                        transformer.F20TableNode = nodeTable;
                        continue;
                    }

                    _tableDocmapIDs.Add(docmapID);

                    int maxCol = 0;

                    bool[] hasColumnValues = null;
                    hasColumnValues = new bool[1];
                    hasColumnValues[0] = false;
                    //Assume no content

                    XmlNodeList nodelistRow = nodeTable.SelectNodes("TableRows/row");
                    // Bug 51. Blacklining. Remove tables that have no rows.
                    if ((nodelistRow.Count < 1))
                    {
                        _tableDocmapIDs.Remove(docmapID);
                        nodeTable.Attributes["docmapID"].Value = docmapID + "-NOROWS-BLUEID";
                    }

                    foreach (XmlNode nodeRow in nodelistRow)
                    {
                        string @ref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeRow, "ref");
                        string headerFlag = nodeRow.Attributes["header"] == null ? "False" : Code.Utilities.GetNullableAttributeNamedItemValue(nodeRow, "header");

                        // Copy the docmapID to the <row>
                        XmlNode rowattr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-docmapID", String.Empty);
                        rowattr.Value = docmapID;
                        nodeRow.Attributes.SetNamedItem(rowattr);

                        XmlNodeList nodelistCell = nodeRow.SelectNodes("cell");
                        foreach (XmlNode nodeCell in nodelistCell)
                        {
                            string rowref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "rowref");
                            string colref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "colref");
                            string v = nodeCell.SelectSingleNode("v").InnerText.Replace("<p>", String.Empty).Replace("<P>", String.Empty).Replace("</p>", String.Empty).Replace("</P>", String.Empty).Replace(Constants.vbLf, String.Empty);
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

                            int col = int.Parse(colref);
                            // Capture the max col.
                            if ((col > maxCol))
                            {
                                maxCol = col;
                            }

                            // Do we need to expand our boolean array?
                            if ((col - 1 > Information.UBound(hasColumnValues)))
                            {
                                Array.Resize(ref hasColumnValues, col);
                                hasColumnValues[col - 1] = false;
                                //Assume no content
                            }

                            // Update if this column value is non-blank
                            if ((v.Length > 0 & !hasColumnValues[col - 1]))
                            {
                                hasColumnValues[col - 1] = true;
                            }

                            // Special BlueID logic on cell value:
                            // Copy value to attribute.
                            XmlNode attr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-v-original", String.Empty);
                            attr.Value = v;
                            nodeCell.SelectSingleNode("v").Attributes.SetNamedItem(attr);

                            // Process anything that looks like currency.
                            if ((v.StartsWith("$")))
                            {
                                //If docmapID.Equals("FF28") And (templateCode.Equals("16") Or templateCode.Equals("26") Or templateCode.Equals("36")) Then

                                if (docmapID.Equals("FF28"))
                                {
                                }
                                else if (TemplateCode.EndsWith("3"))
                                {
                                    // this code comes from the empire transformer.  Should rethink how this is done.
                                    nodeCell.SelectSingleNode("v").InnerText = (v.StartsWith("$") & _language.Equals("en-CA") ? "$" : String.Empty)
                                        + "{tab}" + formatter.PercentageAndNumbersNoAlignment(v.Substring(v.StartsWith("$") ? 1 : 0).Trim(), _language)
                                        + (v.StartsWith("$") & _language.Equals("fr-CA") ? " $" : String.Empty);

                                }
                                else if (docmapID.StartsWith("M20") & TemplateCode.StartsWith("4"))
                                {
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.Currency(v, _language);
                                }
                                else if (docmapID.StartsWith("M20"))
                                {
                                    string vNoDollar = v.Substring(1).Trim();
                                    nodeCell.SelectSingleNode("v").InnerText = vNoDollar;
                                }
                                else
                                {
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.Currency(v, _language);
                                }

                            }
                            else if (v.EndsWith("%"))
                            {

                                if (docmapID.Equals("FF28"))
                                {
                                }
                                else if ((docmapID.StartsWith("M11") | docmapID.StartsWith("M12") | docmapID.StartsWith("M17")))
                                {
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbers(v, _language);
                                }
                                else
                                {
                                    nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbersNoAlignment(v, _language);
                                }


                            }
                            else if ((docmapID.StartsWith("M12") | docmapID.StartsWith("M17")) & (col > 1) & (!rowref.Equals("1")) & headerFlag.Equals("False"))
                            {
                                // Process M12 and M17 for alignments.
                                nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbers(v, _language);

                            }
                            else if (docmapID.StartsWith("M20") & TemplateCode.StartsWith("4") & (col > 1) & (!rowref.Equals("1")) & headerFlag.Equals("False"))
                            {
                                // Process M20 percentages and numbers on Empire only.
                                nodeCell.SelectSingleNode("v").InnerText = formatter.PercentageAndNumbers(v, _language);
                            }
                            else if ((!(docmapID.ToUpper().Equals("FF28"))) & (!(docmapID.ToUpper().Equals("F9B") & colref.Equals("3"))) & (!(docmapID.ToUpper().Equals("F9C") & colref.Equals("3"))) & docmapID.StartsWith("F") & (col > 1) & (!rowref.Equals("1")) & headerFlag.Equals("False"))
                            {
                                // Process FS Notes.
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
                            break; // TODO: might not be correct. Was : Exit For
                        }
                    }
                    _tableRealColumns.Add(docmapID, realCol);
                    Log(Code.Constants.DEBUG, docmapID + " maxCol=" + maxCol.ToString() + ", realCol=" + realCol.ToString());

                    // Russell FS hack for Bug 313. Jan 12, 2013.
                    //If docmapID.Equals("F8A") Then
                    //    Try
                    //        Dim blue1 As New ArrayList()
                    //        Dim blue2 As New ArrayList()
                    //        Dim blue3 As New ArrayList()

                    //        Dim countF8rows As Integer = 0
                    //        Dim arraySelect As Integer = 1
                    //        For Each nodeRow As XmlNode In nodeTable.SelectNodes("TableRows/row")
                    //            countF8rows = countF8rows + 1

                    //            If Not nodeRow.Attributes["rowtype") Is Nothing Then

                    //            End If
                    //        Next
                    //        ' Find the last Level1.SubheaderFund unit transactions
                    //        'Dim lastLevel1SubheaderRef As String = String.Empty
                    //        'For Each nodeRow As XmlNode In nodeTable.SelectNodes("TableRows/row")
                    //        '    If Not nodeRow.Attributes["rowtype") Is Nothing Then
                    //        '        Dim rowtype As String = nodeRow.Attributes["rowtype").Value
                    //        '        If (rowtype.Equals("Level1.Subheader")) Then
                    //        '            lastLevel1SubheaderRef = nodeRow.Attributes["ref").Value
                    //        '        End If
                    //        '    End If
                    //        'Next

                    //        ' blueid1
                    //        Dim blueIDID = "1"

                    //        Dim nodeTableF8ABlueid As XmlNode = nodeTable.Clone()
                    //        nodeTableF8ABlueid.Attributes["docmapID").Value = "F8A-blueid"

                    //        Dim nodelistRows As XmlNodeList = nodeTableF8ABlueid.SelectNodes("TableRows/row")
                    //        Dim firstRow = nodelistRows(0)
                    //        Dim first2RowInsert As XmlNode

                    //        For Each nodeRow As XmlNode In nodelistRows
                    //            Dim nodelistCells As XmlNodeList = nodeRow.SelectNodes("cell")
                    //            For Each nodeCell As XmlNode In nodelistCells
                    //                If Not nodeCell.SelectSingleNode("v") Is Nothing Then
                    //                    Dim v As String = nodeCell.SelectSingleNode("v").InnerText

                    //                    If "Fund unit transactions".Equals(v) Then
                    //                        first2RowInsert = nodeRow
                    //                        blueIDID = "2"
                    //                    End If
                    //                End If

                    //                nodeCell.Attributes["ws-blueid-docmapID").Value = "F8A-blueid" + blueIDID
                    //            Next
                    //            nodeRow.Attributes["ws-blueid-docmapID").Value = "F8A-blueid" + blueIDID
                    //        Next

                    //        If Not first2RowInsert Is Nothing Then
                    //            'Dim
                    //        End If
                    //        nodeTable.ParentNode.InsertAfter(nodeTableF8ABlueid, nodeTable)

                    //    Catch ex As Exception
                    //        Log(Code.Constants.DEBUG, ex.ToString())

                    //    End Try
                    //End If
                }

                transformer.DoLogic();
                transformer.RenderXCDTables(_requestXml);

                // ****** Graph ******
                double yMaxAllFunds = 0;
                double yMinAllFunds = 0;
                foreach (XmlNode nodeGraphpoint in _requestXml.GetElementsByTagName("graphpoint"))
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
                        // Parsing exception.
                        Log(Code.Constants.SEVERE, "Failed to parse graphpoint y-value = " + y);
                    }

                }
                XmlNodeList nodelistChart = nodeCompositionParameters.SelectNodes("Content/ChartContent/Chart");
                foreach (XmlNode nodeChart in nodelistChart)
                {
                    string inputData = "Layout" + Code.Constants.TAB + "Language" + Code.Constants.TAB + "DocmapID" + Code.Constants.TAB + "Content" + Environment.NewLine;

                    string docmapID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeChart, "docmapID");
                    // Only addd unique entries (we can see the same docmapID if blacklining)
                    if ((!_graphDocmapIDs.Contains(docmapID)))
                    {
                        _graphDocmapIDs.Add(docmapID);
                    }

                    // See if we have one yet (this should be true when blackline)
                    if (_graphDataInputs.ContainsKey(docmapID))
                    {
                        inputData = _graphDataInputs[docmapID].ToString();
                        _graphDataInputs.Remove(docmapID);
                    }

                    string asOfDate = Code.Utilities.GetNullableAttributeNamedItemValue(nodeChart, "asOfDate");
                    // store the asOfDate
                    if (!_graphAsOfDates.ContainsKey(docmapID))
                    {
                        _graphAsOfDates.Add(docmapID, new ArrayList());
                    }
                    ArrayList asOfDateArray = _graphAsOfDates[docmapID] as ArrayList;
                    asOfDateArray.Add(asOfDate);

                    XmlNodeList nodelistGraphpoint = nodeChart.SelectNodes("ChartData/graphpoint");
                    double yMax = 0;
                    double yMin = 0;
                    int yLT0 = 0;
                    int col = 0;
                    foreach (XmlNode nodeGraphpoint in nodelistGraphpoint)
                    {
                        // Copy the docmapID to the graphpoint
                        XmlNode gpattr = _requestXml.CreateNode(XmlNodeType.Attribute, "ws-blueid-docmapID", String.Empty);
                        gpattr.Value = docmapID;
                        nodeGraphpoint.Attributes.SetNamedItem(gpattr);


                        string x = Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "x");
                        string y = Code.Utilities.GetNullableAttributeNamedItemValue(nodeGraphpoint, "y", "0");
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + x + Code.Constants.TAB + y + Code.Constants.TAB + asOfDate);
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + x + Code.Constants.TAB + y + Code.Constants.TAB + asOfDate + Environment.NewLine;

                        try
                        {
                            bool nonemptyY = y.Length > 0;
                            double yN = nonemptyY ? double.Parse(y) : 0;
                            yMax = yN > yMax ? yN : yMax;
                            yMin = yN < yMin ? yN : yMin;

                            if (nonemptyY)
                            {
                                if ((yN < 0))
                                {
                                    yLT0 = yLT0 + 1;
                                }
                                col = col + 1;
                            }
                        }
                        catch
                        {
                            // Parsing exception.
                            Log(Code.Constants.SEVERE, "Failed to parse Graph " + docmapID + " y-value = " + y);
                        }

                    }
                    // Store the columns and y-lessthan-zero in the Extras
                    string extrasKeySuffix = docmapID + (asOfDate.Equals(String.Empty) ? String.Empty : ("." + asOfDate));

                    _graphExtras.Add("xNum." + extrasKeySuffix, col.ToString());
                    _graphExtras.Add("yLT0." + extrasKeySuffix, yLT0.ToString());
                    Log(Code.Constants.DEBUG, "xNum:" + "xNum." + extrasKeySuffix + "=" + col.ToString());
                    Log(Code.Constants.DEBUG, "yLT0:" + "yLT0." + extrasKeySuffix + "=" + yLT0.ToString());

                    // These formulas determine a y-scale that is a multiple of 5
                    double yMaxscale = yMaxAllFunds;
                    int scale = 5;
                    if (yMaxAllFunds % scale > 0)
                        yMaxscale = scale * Code.Utilities.CustomRounding(yMaxAllFunds, scale) + scale;
                    //
                    double yMinscale = yMinAllFunds;
                    if (yMinAllFunds % scale < 0)
                        yMinscale = (scale * (int)(yMinAllFunds / scale)) - scale;
                    //

                    double yMid = yMinscale + ((yMaxscale - yMinscale) / 2);
                    double yLowerMid = yMinscale + ((yMaxscale - yMinscale) / 4);
                    double yUpperMid = yMaxscale - ((yMaxscale - yMinscale) / 4);

                    // Balance yMax to yMin
                    if ((yMaxscale > -yMinscale))
                    {
                        yMinscale = -yMaxscale;
                    }
                    else if ((yMinscale < -yMaxscale))
                    {
                        yMaxscale = -yMinscale;
                    }

                    Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".minscale" + Code.Constants.TAB + Strings.FormatNumber(yMinscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate);
                    Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".maxscale" + Code.Constants.TAB + Strings.FormatNumber(yMaxscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate);
                    inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".minscale" + Code.Constants.TAB + Strings.FormatNumber(yMinscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate + Environment.NewLine;
                    inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".maxscale" + Code.Constants.TAB + Strings.FormatNumber(yMaxscale, 1, TriState.True, TriState.False, TriState.False) + Code.Constants.TAB + asOfDate + Environment.NewLine;

                    XmlNodeList nodelistLabel = nodeChart.SelectNodes("ChartLabels/label");
                    col = 1;
                    foreach (XmlNode nodeLabel in nodelistLabel)
                    {
                        string nodeRef = Code.Utilities.GetNullableAttributeNamedItemValue(nodeLabel, "ref");
                        string v = nodeLabel.SelectSingleNode("v").InnerText;

                        if (_language.Equals("fr-CA") & nodeRef.EndsWith("_2"))
                        {
                            v = v.Replace(",", " ").Replace(".", ",");
                        }
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + nodeRef.Replace("_2", "U").Replace("_1", "L") + Code.Constants.TAB + v + Code.Constants.TAB + asOfDate);
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + "." + nodeRef.Replace("_2", "U").Replace("_1", "L") + Code.Constants.TAB + v + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        col = col + 1;
                    }

                    if (_language.Equals("fr-CA"))
                    {
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + "ANNÉE" + Code.Constants.TAB + asOfDate);
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "POURCENTAGE (%)" + Code.Constants.TAB + asOfDate);

                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + (Layout.Equals("EMPIRE-MRFP") ? "EXERCICE" : "ANNÉE") + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "POURCENTAGE (%)" + Code.Constants.TAB + asOfDate + Environment.NewLine;
                    }
                    else
                    {
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + "YEAR" + Code.Constants.TAB + asOfDate);
                        Log(Code.Constants.DEBUG, "chartline:" + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "PERCENTAGE (%)" + Code.Constants.TAB + asOfDate);
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".XAXIS" + Code.Constants.TAB + "YEAR" + Code.Constants.TAB + asOfDate + Environment.NewLine;
                        inputData = inputData + Layout + Code.Constants.TAB + _language + Code.Constants.TAB + docmapID + ".YAXIS" + Code.Constants.TAB + "PERCENTAGE (%)" + Code.Constants.TAB + asOfDate + Environment.NewLine;
                    }

                    Log(Code.Constants.DEBUG, "adding graphDataInputs:" + docmapID + " has inputData of count " + inputData.Length.ToString());
                    _graphDataInputs.Add(docmapID, inputData);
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
    }
}