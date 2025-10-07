using System;
using System.Collections;
using System.IO;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class TemplateDocumentDefault : TemplateDocument
    {
        #region Constructor

        public TemplateDocumentDefault(ref ArrayList logmsgs, string outputPath, string envPath) 
            : base(ref logmsgs, outputPath, envPath)
        {
        }

        #endregion

        #region Public Methods

        public void Initialize()
        {
            // Pass me specific items in this call.
        }

        public void WriteDefault(string outputFileName)
        {
            string templateName = FindTemplate("default-template", ".xml");

            try
            {
                if (templateName.Equals(String.Empty))
                {
                    // This is bad.
                    Log(Code.Constants.SEVERE_TEMPLATE, "No template found.");
                }
                else
                {
                    XmlDocument doc = new XmlDocument();
                    doc.LoadXml(File.ReadAllText(templateName, System.Text.Encoding.GetEncoding("utf-8")));

                    ArrayList removeNodes = new ArrayList();

                    XmlNode root = doc.FirstChild;

                    // Process any Algorithms
                    foreach (XmlNode nodeAlgorithm in doc.GetElementsByTagName("wsBlueidAlgorithm"))
                    {
                        removeNodes.Add(nodeAlgorithm);
                        string logic = nodeAlgorithm.Attributes.GetNamedItem("logic").Value;
                        string criteria = nodeAlgorithm.Attributes.GetNamedItem("criteria").Value;
                        string exclude = nodeAlgorithm.Attributes.GetNamedItem("exclude") == null ? "_NULL_" : nodeAlgorithm.Attributes.GetNamedItem("exclude").Value;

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
                                {
                                    continue;
                                }
                                if ((docmapID.StartsWith(keyDocmap)))
                                {
                                    matchingTables.Add(docmapID);
                                }
                            }

                            // Initialize some variables.
                            XmlNode insertAfterNode = nodeAlgorithm;

                            // Loop over these tables.
                            foreach (string docmapID in matchingTables)
                            {
                                int realCols = Convert.ToInt32(_realTableColumns[docmapID]);
                                string includeWhenMatch = realCols.ToString() + "DataColumns";

                                foreach (XmlNode testNodeForInclusion in nodeAlgorithm.SelectNodes("TableRowRules"))
                                {
                                    string includeWhen = testNodeForInclusion.Attributes.GetNamedItem("includeWhen").Value;

                                    if ((includeWhen.Equals(includeWhenMatch)))
                                    {
                                        XmlNode newNode = testNodeForInclusion.Clone();
                                        newNode.Attributes.GetNamedItem("docmapID").Value = docmapID;
                                        foreach (XmlNode subnode in newNode.SelectNodes("TableRowRule"))
                                        {
                                            subnode.Attributes.GetNamedItem("docmapID").Value = docmapID;
                                        }
                                        // Insert new node.
                                        nodeAlgorithm.ParentNode.InsertAfter(newNode, insertAfterNode);
                                        insertAfterNode = newNode;

                                    }
                                }
                            }
                        }
                    }

                    foreach (XmlNode NodeContainer in removeNodes)
                    {
                        NodeContainer.ParentNode.RemoveChild(NodeContainer);
                    }

                    // Process any Languages Algorithms
                    removeNodes.Clear();

                    foreach (XmlNode nodeTRR in doc.GetElementsByTagName("TableRowRule"))
                    {
                        string trrLanguage = nodeTRR.Attributes.GetNamedItem("language").Value;

                        if (trrLanguage.Equals("{Request:Language}"))
                        {
                            nodeTRR.Attributes.GetNamedItem("language").Value = _language;
                        }
                        else if (!trrLanguage.Equals(_language))
                        {
                            // Delete this TableRowRule.
                            removeNodes.Add(nodeTRR);
                        }
                    }

                    foreach (XmlNode NodeContainer in removeNodes)
                    {
                        NodeContainer.ParentNode.RemoveChild(NodeContainer);
                    }

                    doc.Save(outputFileName);

                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_TEMPLATE, "WriteDefault Exception " + ex.ToString());
            }
        }

        #endregion
    }
}