using System;
using System.Collections;
using System.IO;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class TemplateDocumentDriver : TemplateDocument
    {
        #region Constructor

        public TemplateDocumentDriver(ref ArrayList logmsgs, string outputPath, string envPath)
            : base(ref logmsgs, outputPath, envPath)
        {
        }

        #endregion

        #region Public Methods

        public void Initialize()
        {
            // Pass me specific items in this call.
        }

        public void WriteDriver(string outputFileName)
        {
            string templateName = FindTemplate("driver-template", ".xml");

            RulesEngine rulesEngine = new RulesEngine(ref _language, ref _masterFundCode, ref _textDocmapIDs, ref _tableDocmapIDs, ref _graphDocmapIDs);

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

                    string keyTracker = String.Empty;
                    ArrayList removeNodes = new ArrayList();

                    XmlNode root = doc.FirstChild;

                    // Process any Algorithms
                    XmlNodeList nodelistAlgorithms = doc.GetElementsByTagName("wsBlueidAlgorithm");
                    foreach (XmlNode nodeAlgorithm in nodelistAlgorithms)
                    {
                        removeNodes.Add(nodeAlgorithm);
                        string logic = nodeAlgorithm.Attributes.GetNamedItem("logic").Value;
                        string criteria = nodeAlgorithm.Attributes.GetNamedItem("criteria").Value;
                        string exclude = nodeAlgorithm.Attributes.GetNamedItem("exclude") == null ? "_NULL_" : nodeAlgorithm.Attributes.GetNamedItem("exclude").Value;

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
                                    {
                                        currEntity.InnerText = docmapID;
                                    }

                                    string includeWhen = currEntity.Attributes.GetNamedItem("includeWhen").Value;
                                    if ((includeWhen.Equals("Last") & tableCount > 1))
                                    {
                                        entitiesToRemove.Add(currEntity);
                                    }
                                    else if ((includeWhen.Equals("notLast") & tableCount == 1))
                                    {
                                        entitiesToRemove.Add(currEntity);
                                    }
                                    else if ((includeWhen.Equals("First") & tableCount < matchingTables.Count))
                                    {
                                        entitiesToRemove.Add(currEntity);
                                    }
                                    else if ((includeWhen.Equals("NotFirst") & tableCount == matchingTables.Count))
                                    {
                                        entitiesToRemove.Add(currEntity);
                                    }
                                }

                                // Remove any Entities
                                foreach (XmlNode removeEntity in entitiesToRemove)
                                {
                                    removeEntity.ParentNode.RemoveChild(removeEntity);
                                }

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
                                    string entityIncludeWhen = currEntity.Attributes.GetNamedItem("includeWhen").Value;
                                    if ((entityIncludeWhen.StartsWith("Table:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(6);
                                        if (_tableDocmapIDs.Contains(keyDocmap))
                                        {
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        }
                                        else
                                        {
                                            removeNodes.Add(currEntity);
                                        }
                                    }
                                    else if ((entityIncludeWhen.StartsWith("NoTable:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(8);
                                        if (!_tableDocmapIDs.Contains(keyDocmap))
                                        {
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        }
                                        else
                                        {
                                            removeNodes.Add(currEntity);
                                        }
                                    }
                                    else if (entityIncludeWhen.StartsWith("And(") & entityIncludeWhen.EndsWith(")"))
                                    {
                                        if (!rulesEngine.IncludeNode(currEntity))
                                        {
                                            removeNodes.Add(currEntity);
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
                                    if ((entityIncludeWhen.StartsWith("Table:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(6);
                                        if (_tableDocmapIDs.Contains(keyDocmap))
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        else
                                            removeNodes.Add(currEntity);
                                        //
                                    }
                                    else if ((entityIncludeWhen.StartsWith("NoTable:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(8);
                                        if (!_tableDocmapIDs.Contains(keyDocmap))
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        else
                                            removeNodes.Add(currEntity);
                                        //
                                    }
                                    else if ((entityIncludeWhen.StartsWith("Text:")))
                                    {
                                        string keyDocmap = entityIncludeWhen.Substring(5);
                                        if (_textDocmapIDs.Contains(keyDocmap))
                                            keyTracker = keyTracker + "." + keyDocmap;
                                        else
                                            removeNodes.Add(currEntity);
                                        //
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
                        }
                    }

                    // Evaluate TextContainer includeWhen logic
                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("TextContainer"))
                    {
                        string includeWhen = nodeContainer.Attributes.GetNamedItem("includeWhen").Value;
                        if ((includeWhen.StartsWith("Table:")))
                        {
                            string keyDocmap = includeWhen.Substring(6);
                            if (_tableDocmapIDs.Contains(keyDocmap))
                            {
                                keyTracker = keyTracker + "." + keyDocmap;
                            }
                            else
                            {
                                removeNodes.Add(nodeContainer);
                            }
                        }
                        else if ((includeWhen.StartsWith("Text:")))
                        {
                            string keyDocmap = includeWhen.Substring(5);
                            if (_textDocmapIDs.Contains(keyDocmap))
                            {
                                keyTracker = keyTracker + "." + keyDocmap;
                            }
                            else
                            {
                                removeNodes.Add(nodeContainer);
                            }
                        }
                    }

                    // Evaluate Container includeWhen logic
                    foreach (XmlNode nodeContainer in doc.GetElementsByTagName("Container"))
                    {
                        string includeWhen = nodeContainer.Attributes.GetNamedItem("includeWhen").Value;
                        if ((includeWhen.StartsWith("Table:")))
                        {
                            string keyDocmap = includeWhen.Substring(6);
                            if (_tableDocmapIDs.Contains(keyDocmap))
                            {
                                keyTracker = keyTracker + "." + keyDocmap;
                            }
                            else
                            {
                                removeNodes.Add(nodeContainer);
                            }
                        }
                        else if ((includeWhen.StartsWith("Text:")))
                        {
                            string keyDocmap = includeWhen.Substring(5);
                            if (_textDocmapIDs.Contains(keyDocmap))
                            {
                                keyTracker = keyTracker + "." + keyDocmap;
                            }
                            else
                            {
                                removeNodes.Add(nodeContainer);
                            }
                        }
                    }

                    // First remove nodes from XmlDocument.
                    foreach (XmlNode NodeContainer in removeNodes)
                    {
                        NodeContainer.ParentNode.RemoveChild(NodeContainer);
                    }

                    // Move into Section
                    foreach (XmlNode nodePage in doc.GetElementsByTagName("Page"))
                    {
                        if (nodePage.HasChildNodes)
                        {
                            XmlNode nodeSectionContainer = doc.CreateNode(XmlNodeType.Element, "SectionContainer", String.Empty);

                            foreach (XmlNode node in nodePage.ChildNodes)
                            {
                                if (!(node.Name.Equals("SectionContainer")))
                                {
                                    nodeSectionContainer.AppendChild(node.Clone());
                                    //node.ParentNode.RemoveChild(node)
                                }
                            }
                            // ***** Dec 3rd. Disable this from happening...!!!
                            nodePage.AppendChild(nodeSectionContainer);
                        }
                    }

                    doc.Save(outputFileName);
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_TEMPLATE, "WriteDriver Exception " + ex.ToString());
            }
        }

        #endregion
    }
}