using BlueIDWebServices.Code;
using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Text;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class FSTransformer
    {
        #region Private Members

        private ArrayList _xcdList = new ArrayList();

        #endregion

        #region Public Properties

        public XmlNode F2TableNode { get; set; }
        public XmlNode F3TableNode { get; set; }

        #endregion

        #region Public Methods
        
        public void RenderXCDTables(XmlDocument requestXml)
        {
            XmlNodeList nodelistAlgorithms = requestXml.GetElementsByTagName("TableContent");

            XmlNode nodeMRFPPublisherRequest = requestXml.FirstChild;
            XmlNode nodeCompositionParameters = nodeMRFPPublisherRequest.SelectSingleNode("CompositionParameters");
            XmlNode nodeContent = nodeCompositionParameters.SelectSingleNode("Content");
            XmlNode nodeTableContent = nodeContent.SelectSingleNode("TableContent");

            foreach (TransformColumnData xcd in _xcdList)
            {
                XmlNode tableNode = requestXml.CreateNode(XmlNodeType.Element, "XTable", String.Empty);
                XmlNode tableDocmapID = requestXml.CreateNode(XmlNodeType.Attribute, "docmapID", String.Empty);
                tableDocmapID.Value = xcd.DocmapID;
                tableNode.Attributes.SetNamedItem(tableDocmapID);

                foreach (XmlNode nodeRow in xcd.RowNodes)
                {
                    string fsCell1 = String.Empty;
                    string fsCell2 = String.Empty;
                    string fsCell3 = String.Empty;
                    foreach (XmlNode nodeCell in nodeRow.SelectNodes("cell"))
                    {
                        string rowref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "rowref");
                        string colref = Code.Utilities.GetNullableAttributeNamedItemValue(nodeCell, "colref");
                        string v = nodeCell.SelectSingleNode("v").InnerText;

                        if (colref.Equals("1"))
                            fsCell1 = v;
                        else if (colref.Equals("2"))
                            fsCell2 = "{t3}" + v;
                        else if (colref.Equals("3"))
                            fsCell3 = "{t3}" + v;
                        //

                        nodeCell.ParentNode.RemoveChild(nodeCell);
                    }

                    nodeRow.Attributes.SetNamedItem(tableDocmapID);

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

                    tableNode.AppendChild(nodeRow);
                }

                nodeTableContent.AppendChild(tableNode);
            }
        }

        public void DoLogic()
        {
            TransformColumnData xcdF2 = AllocateXCD();

            if (F2TableNode != null)
            {
                foreach (XmlNode nodeRow in F2TableNode.SelectNodes("TableRows/row"))
                {
                    string nodeRef = Code.Utilities.GetNullableAttributeNamedItemValue(nodeRow, "ref");
                    xcdF2.RowNodes.Add(nodeRow.Clone());
                }
            }

            if (F3TableNode != null)
            {
                TransformColumnData xcdF3 = AllocateXCD();
                foreach (XmlNode nodeRow in F3TableNode.SelectNodes("TableRows/row"))
                {
                    string nodeRef = Code.Utilities.GetNullableAttributeNamedItemValue(nodeRow, "ref");
                    xcdF3.RowNodes.Add(nodeRow.Clone());
                }
            }
        }

        #endregion

        #region Private Methods
        
        private TransformColumnData AllocateXCD()
        {
            TransformColumnData xcd = new TransformColumnData();
            xcd.DocmapID = "BLUEID_XFS_C" + _xcdList.Count;
            _xcdList.Add(xcd);

            return xcd;
        }

        #endregion
    }
}