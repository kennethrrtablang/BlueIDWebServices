using System;
using System.Collections;
using System.IO;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class TemplateDocumentBooklet : TemplateDocument
    {
        #region Constructor

        public TemplateDocumentBooklet(ref ArrayList logmsgs, string outputPath, string envPath)
            : base(ref logmsgs, outputPath, envPath)
        {
        }

        #endregion

        #region Public Methods

        public void Initialize()
        {

        }

        public void WriteBooklet(string outputFileName)
        {
            string templateName = FindTemplate("booklet-template", ".xml");

            try
            {
                if (templateName.Equals(String.Empty))
                {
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

                    // First remove nodes from XmlDocument.
                    foreach (XmlNode NodeContainer in removeNodes)
                        NodeContainer.ParentNode.RemoveChild(NodeContainer);
                    //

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