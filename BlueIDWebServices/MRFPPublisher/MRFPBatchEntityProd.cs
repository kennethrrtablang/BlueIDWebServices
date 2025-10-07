using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class MRFPBatchEntityProd
    {
        #region Private Members

        private ArrayList _logmsgs = new ArrayList();
        private ArrayList _pdfFileNames = new ArrayList();
        private ArrayList _stitchData = new ArrayList();
        private XmlDocument _requestXml;
        private string _outputPath;
        private string _envPath;
        private string _singlePDF;
        private string _compress;

        #endregion

        #region Public Properties

        public string RequestID { get; private set; }
        public string StorageFileName { get; private set; }
        public string StorageContainer { get; private set; }
        public string StorageAccount { get; private set; }

        public bool IsSinglePDF { get { return _singlePDF.ToLower().Equals("true"); } }
        public bool IsCompress { get { return _compress.ToLower().Equals("true"); } }

        public string StatusMessage
        {
            get
            {
                return "Single PDF is " + _singlePDF + " and found " + _stitchData.Count.ToString() + " files to include for " + StorageAccount + "/" + StorageContainer + ".";
            }
        }

        #endregion

        #region Constructor

        public MRFPBatchEntityProd(XmlDocument requestXml, string outputPath, string envPath)
        {
            _requestXml = requestXml;
            _outputPath = outputPath;
            _envPath = envPath;
        }

        #endregion

        #region Public Methods

        public string SaveToDisk()
        {
            string baseName = GetBaseName();
            //_requestXml.Save(_outputPath + "batch/xml/" + baseName + ".xml");
            //WriteStitchData(_outputPath + "batch/input/" + baseName + ".txt");
            //WriteLog(_outputPath + "batch/debug/" + baseName + ".log", true);

            _requestXml.Save(Path.Combine(_outputPath, "batch","xml", baseName + ".xml"));
            WriteStitchData(Path.Combine(_outputPath, "batch","input", baseName + ".txt"));
            WriteLog(Path.Combine(_outputPath, "batch","debug" , baseName + ".log"), true);

            return baseName;
        }

        public string Cleanup()
        {
            foreach (string pdfFileName in _pdfFileNames)
                if (File.Exists(pdfFileName))
                    File.Delete(pdfFileName);
            //

            return "done.";
        }

        public int DoLogic()
        {
            try
            {
                XmlNode nodeBatchRequest = _requestXml.FirstChild;
                RequestID = nodeBatchRequest.SelectSingleNode("RequestID").InnerText;
                XmlNode nodeFiles = nodeBatchRequest.SelectSingleNode("Files");

                _singlePDF = Code.Utilities.GetNullableAttributeNamedItemValue(nodeFiles, "singlePDF", "false");
                _compress = Code.Utilities.GetNullableAttributeNamedItemValue(nodeFiles, "compress", "true");

                foreach (XmlNode nodeIncludeFile in nodeFiles.SelectNodes("IncludeFile"))
                {
                    if (String.IsNullOrEmpty(Code.Utilities.GetNullableAttributeNamedItemValue(nodeIncludeFile, "fileRequestID")))
                        continue;
                    //

                    string fileRequestID = Code.Utilities.GetNullableAttributeNamedItemValue(nodeIncludeFile, "fileRequestID");
                    string name = Code.Utilities.GetNullableAttributeNamedItemValue(nodeIncludeFile, "name");
                    string filename = Code.Utilities.GetNullableAttributeNamedItemValue(nodeIncludeFile, "filename");

                    string pdfFileName = _outputPath + "batch/pdf/" + fileRequestID + ".pdf";
                    if (!File.Exists(pdfFileName))
                        continue;
                    //

                    _stitchData.Add(pdfFileName + Code.Constants.TAB + name + Code.Constants.TAB + filename);
                    _pdfFileNames.Add(pdfFileName);
                }

                StorageFileName = Code.Utilities.GetNullableAttributeNamedItemValue(nodeFiles, "filename", "default");

                XmlNode nodeDeliveryParameters = nodeBatchRequest.SelectSingleNode("DeliveryParameters");
                XmlNode nodeStorage = nodeDeliveryParameters.SelectSingleNode("Storage");

                StorageContainer = nodeStorage.SelectSingleNode("ContainerName").InnerText;
                StorageAccount = nodeStorage.SelectSingleNode("AccountName").InnerText;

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
                        FileStr.Write("SinglePDF:" + Code.Constants.TAB + _singlePDF + Environment.NewLine);
                        foreach (string line in _stitchData)
                            FileStr.Write("StitchData: " + Code.Constants.TAB + line + Environment.NewLine);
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

        private void WriteStitchData(string outputFileName)
        {
            try
            {
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
                    foreach (string line in _stitchData)
                        FileStr.Write(line + Environment.NewLine);
                //
            }
            catch
            {
            }
        }

        private string GetBaseName()
        {
            return RequestID + "." + _singlePDF + "." + DateTime.Now.Ticks.ToString();
        }

        #endregion
    }
}