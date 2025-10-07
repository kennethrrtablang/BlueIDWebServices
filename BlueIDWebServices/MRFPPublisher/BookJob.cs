using BlueIDWebServices.Code;
using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class BookJob : BatchJob
    {
        #region Private Members

        private Hashtable _includeTheseBySections = new Hashtable();
        private XmlDocument _requestXml;
        private BatchInclusion _controllingBI;
        private string _linkedRequestFilename;

        #endregion

        #region Private Properties

        private string BatchReportInputFileName
        {
            //get { return _outputPath + "book/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".batch.xml"; }
            get { return Path.Combine(_outputPath , "book","input" , GetProperty(Code.Constants.REQUEST_ID) + ".batch.xml"); }
        }

        private string BookletXmlFileName
        {
            //get { return _outputPath + "book/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".booklet.xml"; }

            get { return Path.Combine(_outputPath, "book", "input", GetProperty(Code.Constants.REQUEST_ID) + ".booklet.xml"); }
        }

        private string RequestXmlFileName
        {
            //get { return _outputPath + "book/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".request.xml"; }

            get { return Path.Combine(_outputPath, "book", "input", GetProperty(Code.Constants.REQUEST_ID) + ".request.xml"); }
        }

        private string DefaultXmlFileName
        {
            //get { return _outputPath + "book/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".default.xml"; }
            get { return Path.Combine(_outputPath, "book", "input", GetProperty(Code.Constants.REQUEST_ID) + ".default.xml"); }
        
        }

        private string UploadToAzureFileName
        {
            //get { return _outputPath + "book/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".UploadToAzure.properties"; }
            get { return Path.Combine(_outputPath, "book", "input", GetProperty(Code.Constants.REQUEST_ID) + ".UploadToAzure.properties"); }
        }

        private string PdfFileName
        {
            //get { return _outputPath + "book/output/" + GetProperty(Code.Constants.REQUEST_ID) + ".pdf"; }
            get { return Path.Combine(_outputPath, "book", "output", GetProperty(Code.Constants.REQUEST_ID) + ".pdf"); }
        }

        private string ZipFileName
        {
            //get { return _outputPath + "book/output/" + GetProperty(Code.Constants.REQUEST_ID) + ".zip"; }
            get { return Path.Combine(_outputPath, "book", "output", GetProperty(Code.Constants.REQUEST_ID) + ".zip"); }
        }

        private string LogFileName
        {
            //get { return _outputPath + "book/exstream/" + GetProperty(Code.Constants.REQUEST_ID) + ".log"; }
            get { return Path.Combine(_outputPath, "book", "exstream", GetProperty(Code.Constants.REQUEST_ID) + ".log"); }
        }

        private string ReportFileName
        {
            //get { return _outputPath + "book/exstream/" + GetProperty(Code.Constants.REQUEST_ID) + ".report.csv"; }
            get { return Path.Combine(_outputPath, "book", "exstream", GetProperty(Code.Constants.REQUEST_ID) + ".report.csv"); }
        }

        private string ReportM1FileName
        {
            //get { return _outputPath + "book/exstream/" + GetProperty(Code.Constants.REQUEST_ID) + ".reportM1.csv"; }
            get { return Path.Combine(_outputPath, "book", "exstream", GetProperty(Code.Constants.REQUEST_ID) + ".reportM1.csv"); }
        }

        private string ReportM2FileName
        {
            //get { return _outputPath + "book/exstream/" + GetProperty(Code.Constants.REQUEST_ID) + ".reportM2.csv"; }
            get { return Path.Combine(_outputPath, "book", "exstream", GetProperty(Code.Constants.REQUEST_ID) + ".reportM2.csv"); }
        }

        private string UploadToAzureLogFileName
        {
            //get { return _outputPath + "book/azure/" + GetProperty(Code.Constants.REQUEST_ID) + ".log"; }
            get { return Path.Combine(_outputPath, "book", "azure", GetProperty(Code.Constants.REQUEST_ID) + ".log"); }            
        }

        private string TraceFileName
        {
           // get { return _outputPath + "book/trace/" + GetProperty(Code.Constants.REQUEST_ID) + ".txt"; }
            get { return Path.Combine(_outputPath, "book", "trace", GetProperty(Code.Constants.REQUEST_ID) + ".txt"); }
        }

        #endregion

        #region Constructor

        public BookJob(ref ArrayList _logmsgs, string _OutputPath, string _EnvPath, string _CachePath)
            : base(ref _logmsgs, _OutputPath, _EnvPath, _CachePath)
        {
        }

        #endregion

        #region Overrides

        public override string GetJobType()
        {
            return Code.Constants.JOB_TYPE_BOOK;
        }

        public override void WriteInputs()
        {
            WriteInputs(false);
        }

        #endregion

        #region Public Methods

        public void SetControllingBI(BatchInclusion bi)
        {
            _controllingBI = bi;
            TrackFileOnDisk(bi.CacheResource);
        }

        public void SetLinkedRequestFilename(string filename)
        {
            _linkedRequestFilename = filename;
        }

        public void AddBatchInclusion(BatchInclusion bi, string section)
        {
            if (bi.CacheResource.IsSuitableFor(Code.Constants.JOB_TYPE_BOOK))
            {
                ArrayList arraylist = _includeTheseBySections[section] as ArrayList;
                if (arraylist == null)
                {
                    arraylist = new ArrayList();
                    _includeTheseBySections[section] = arraylist;
                }
                arraylist.Add(bi);
                TrackFileOnDisk(bi.CacheResource);
            }
            else
            {
                Log(Code.Constants.DEBUG_JOB, "AddBatchInclusion. Unsuitable BI will be excluded. FileRequestID = " + bi.FileRequestID);
                Log(Code.Constants.DEBUG_JOB, "PdfFileExists = " + bi.CacheResource.PdfFileExists.ToString());
                Log(Code.Constants.DEBUG_JOB, "InfoFileExists = " + bi.CacheResource.InfoFileExists.ToString());
                Log(Code.Constants.DEBUG_JOB, "RequestXmlFileExists = " + bi.CacheResource.RequestXmlFileExists.ToString());
                Log(Code.Constants.DEBUG_JOB, "DefaultXmlFileExists = " + bi.CacheResource.DefaultXmlFileExists.ToString());
                Log(Code.Constants.DEBUG_JOB, "Pages = " + bi.CacheResource.GetPagesInPDF());
            }
        }

        public void SetRequestXml(ref XmlDocument requestXml)
        {
            _requestXml = requestXml;
        }

        public string GetComposedPdfFileName()
        {
            return PdfFileName;
        }

        public void WriteInputs(bool compositionOnly)
        {
            CreateDirectories();
            WriteRequestXml();
            WriteDefaultXml();
            WriteBookletXml();
            WriteBatchReportInput();

            if (!compositionOnly)
                WriteUploadToAzureProperties();
            //
            WriteTrace();
        }

        public string ExstreamArgs()
        {
            string singlePDF = GetProperty(Code.Constants.SINGLE_PDF);
            if (singlePDF.ToUpper().Equals("TRUE"))
            {
                string controlFile = Utilities.GetExstreamControlFilePath("booklet", _controllingBI.CacheResource.GetTemplateCodeFromInfo(), _envPath);
                Log(Code.Constants.DEBUG_JOB, "Using template control file: " + controlFile);
                string controlArg = "-controlfile=" + Path.Combine(_envPath,  controlFile);
                string filemapArg = "-filemap=BOOKLET," + BookletXmlFileName + " -filemap=REQUEST," + RequestXmlFileName + " -filemap=DEFAULT," + DefaultXmlFileName + " -filemap=BATCHREPORTINPUT," + BatchReportInputFileName + " -filemap=REPORTFILE," + ReportFileName + " -filemap=REPORTFILEMULTI1," + ReportM1FileName + " -filemap=REPORTFILEMULTI2," + ReportM2FileName;
                //string outputArg = "-outputfile=" + PdfFileName;
                string outputArg = "-filemap=SIMPLEX," + PdfFileName + " -filemap=DUPLEX,NUL";
                string msgArg = "-messagefile=" + LogFileName;

                TrackFileOnDisk(ReportFileName, Code.Constants.FILE_CATEGORY_OUTPUT);
                TrackFileOnDisk(ReportM1FileName, Code.Constants.FILE_CATEGORY_OUTPUT);
                TrackFileOnDisk(ReportM2FileName, Code.Constants.FILE_CATEGORY_OUTPUT);
                TrackFileOnDisk(PdfFileName, Code.Constants.FILE_CATEGORY_OUTPUT);
                TrackFileOnDisk(LogFileName, Code.Constants.FILE_CATEGORY_OUTPUT);

                string addparam = ReadAdditionalParamsFromFile(_envPath, controlFile);
                return controlArg + " " + (addparam.Length > 0 ? addparam + " " : String.Empty) + filemapArg + " " + outputArg + " " + msgArg;
            }
            else
            {
                return String.Empty;
            }
        }

        public string CompressorArgs()
        {
            string singlePDF = GetProperty(Code.Constants.SINGLE_PDF);
            if (singlePDF.ToUpper().Equals("TRUE"))
                return PdfFileName + " " + PdfFileName;
            else
                return String.Empty;
            //
        }

        public string UploadToAzureJavaArgs()
        {
            string storageAccount = GetProperty(Code.Constants.ACCOUNT_NAME);

            // Protect against the devstoreaccount (this account cannot be reached, and is a local account for investorpos dev)
            if (storageAccount.StartsWith("devstoreaccount"))
                return String.Empty;
            //

            // Return the properties file
            return UploadToAzureFileName;
        }

        #endregion

        #region Private Methods

        private void CreateDirectories()
        {
            //Code.Utilities.CreateDirectory(_outputPath + "book");
            //Code.Utilities.CreateDirectory(_outputPath + "book/input");
            //Code.Utilities.CreateDirectory(_outputPath + "book/output");
            //Code.Utilities.CreateDirectory(_outputPath + "book/exstream");
            //Code.Utilities.CreateDirectory(_outputPath + "book/azure");
            //Code.Utilities.CreateDirectory(_outputPath + "book/trace");


            Utilities.CreateDirectory(Path.Combine(_outputPath, "book"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "book", "input"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "book", "output"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "book", "exstream"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "book", "azure"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "book", "trace"));


        }

        private void WriteRequestXml()
        {
            TrackFileOnDisk(RequestXmlFileName, Code.Constants.FILE_CATEGORY_INPUT);

            if (File.Exists(_controllingBI.CacheResource.RequestXmlFileName))
                File.Copy(_controllingBI.CacheResource.RequestXmlFileName, RequestXmlFileName);
            //
        }

        private void WriteDefaultXml()
        {
            TrackFileOnDisk(DefaultXmlFileName, Code.Constants.FILE_CATEGORY_INPUT);

            if (File.Exists(_controllingBI.CacheResource.DefaultXmlFileName))
                File.Copy(_controllingBI.CacheResource.DefaultXmlFileName, DefaultXmlFileName);
            //
        }

        private void WriteBookletXml()
        {
            TrackFileOnDisk(BookletXmlFileName, Code.Constants.FILE_CATEGORY_INPUT, true);

            try
            {
                using (StreamWriter FileStr = new StreamWriter(BookletXmlFileName, false, Encoding.GetEncoding(1252)))
                {
                    // Case 10550: Nov 4 2015, added rule for CIBC
                    // 2018-06-19 (Miles): Also including SEI-FSCB to the list to ignore https://sandboxsoftware.teamwork.com/desk/#/tickets/1693852
                    List<string> layoutsToIgnore = new List<string>()
                    {
                        "CIBC-FSCB",
                        "CIBC-FSSEDAR",
                        "SEI-FSCB",
                        "HSBC-FSCB"    //user story 17167
                    };

                    string layout = _controllingBI.CacheResource.GetLayoutFromInfo();

                    FileStr.Write("<BookletDocument>" + Environment.NewLine);
                    FileStr.Write("<Layout>" + layout + "</Layout>" + Environment.NewLine);
                    FileStr.Write("<TemplateCode>" + _controllingBI.CacheResource.GetTemplateCodeFromInfo() + "</TemplateCode>" + Environment.NewLine);
                    FileStr.Write("<BookDocumentCode>" + _controllingBI.DocumentCode + "</BookDocumentCode>" + Environment.NewLine);
                    FileStr.Write("<Components>" + Environment.NewLine);
                    FileStr.Write("<Footer style=\"rectoverso\">" + Environment.NewLine);
                    FileStr.Write("<Text1>C37a</Text1>" + Environment.NewLine);
                    FileStr.Write("<Text2>C37b</Text2>" + Environment.NewLine);
                    FileStr.Write("</Footer>" + Environment.NewLine);
                    FileStr.Write("<Listing>" + Environment.NewLine);

                    dynamic s4Listing = _includeTheseBySections[Code.Constants.BOOK_SECTION_S4];
                    if ((s4Listing != null))
                    {
                        foreach (BatchInclusion bi in s4Listing)
                        {
                            FileStr.Write("<Text>" + Text2xml(bi.Name) + "</Text>" + Environment.NewLine);
                        }
                    }

                    FileStr.Write("</Listing>" + Environment.NewLine);

                    #region Sections

                    FileStr.Write("<Sections>" + Environment.NewLine);
                    FileStr.Write("<Text docmapID=\"C4a\" DocumentCode=\"RLPAEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4a\" DocumentCode=\"RLPBGP\"/>");
                    FileStr.Write("<Text docmapID=\"C4a\" DocumentCode=\"RLPBIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4a\" DocumentCode=\"RLPBP\"/>");
                    FileStr.Write("<Text docmapID=\"C4a\" DocumentCode=\"RLPCIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4a\" DocumentCode=\"RLPFIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4a\" DocumentCode=\"RLPLTGP\"/>");
                    FileStr.Write("<Text docmapID=\"C4b\" DocumentCode=\"RCCF\"/>");
                    FileStr.Write("<Text docmapID=\"C4b\" DocumentCode=\"RCEF\"/>");
                    FileStr.Write("<Text docmapID=\"C4b\" DocumentCode=\"RCFIF\"/>");
                    FileStr.Write("<Text docmapID=\"C4b\" DocumentCode=\"RGEF\"/>");
                    FileStr.Write("<Text docmapID=\"C4b\" DocumentCode=\"ROEF\"/>");
                    FileStr.Write("<Text docmapID=\"C4b\" DocumentCode=\"RUSEF\"/>");
                    FileStr.Write("<Text docmapID=\"C4c\" DocumentCode=\"RLPAECP\"/>");
                    FileStr.Write("<Text docmapID=\"C4c\" DocumentCode=\"RLPBCP\"/>");
                    FileStr.Write("<Text docmapID=\"C4c\" DocumentCode=\"RLPBGCP\"/>");
                    FileStr.Write("<Text docmapID=\"C4c\" DocumentCode=\"RLPBICP\"/>");
                    FileStr.Write("<Text docmapID=\"C4c\" DocumentCode=\"RLPCCP\"/>");
                    FileStr.Write("<Text docmapID=\"C4c\" DocumentCode=\"RLPFICP\"/>");
                    FileStr.Write("<Text docmapID=\"C4c\" DocumentCode=\"RLPLTGCP\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RCDC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RCEC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RCPFIC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RDMICP\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RECGICP\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"REMEC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RFCEC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RFUSEC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RGEC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RGHIBC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RIECP\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RMMC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RMYC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"ROEC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RSCC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RSTIC\"/>");
                    FileStr.Write("<Text docmapID=\"C4d\" DocumentCode=\"RUSEC\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RCDP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RCEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RCPFIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RDMIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RECGIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"REMEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RFCEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RFIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RFUSEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RGEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RGHYIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RGIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RGREP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RIEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RMMP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"ROEP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RRAP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RSCP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RSTIP\"/>");
                    FileStr.Write("<Text docmapID=\"C4e\" DocumentCode=\"RUSEP\"/>");
                    FileStr.Write("</Sections>" + Environment.NewLine);

                    #endregion

                    if ((_linkedRequestFilename != null))
                    {
                        string requestxml = String.Empty;
                        ArrayList textDocmapIDs = new ArrayList();
                        try
                        {
                            XmlDocument doc = new XmlDocument();
                            doc.LoadXml(File.ReadAllText(_linkedRequestFilename, Encoding.GetEncoding("utf-8")));
                            XmlNode root = doc.FirstChild;

                            // Build the list of docmap IDs
                            XmlNode nodeCompositionParameters = root.SelectSingleNode("CompositionParameters");
                            XmlNodeList nodelistText = nodeCompositionParameters.SelectNodes("Content/TextContent/Text");

                            foreach (XmlNode nodeText in nodelistText)
                                textDocmapIDs.Add(Utilities.GetNullableAttributeNamedItemValue(nodeText, "docmapID"));
                            //

                            #region Case 15098

                            /// Miles (2016-10-31)
                            /// Now reading in the linked file and manually removing the outer XML node 
                            /// instead of placing it in an XmlDoc as this was causing encoding issues

                            string xmlToClean = root.InnerXml;
                            KeyValuePair<bool, string> updatedCleanMethod = ReadLinkedFile();
                            if (updatedCleanMethod.Key)
                                xmlToClean = updatedCleanMethod.Value;
                            //

                            #endregion

                            requestxml = "<MRFPPublisherRequest>" + CleanLinkedRequestXml(xmlToClean) + "</MRFPPublisherRequest>";
                        }
                        catch (Exception ex)
                        {
                            // something went wrong, convert <LinkedRequest> into an error message.
                            requestxml = ex.Message;
                            textDocmapIDs.Clear();
                        }

                        FileStr.Write("<LinkedRequest>");
                        FileStr.Write("<AvailableDocmapIDs>");
                        foreach (string docmapID in textDocmapIDs)
                            FileStr.Write("<docmapID>" + docmapID + "</docmapID>");
                        //

                        FileStr.Write("</AvailableDocmapIDs>");
                        FileStr.Write(requestxml);
                        FileStr.Write("</LinkedRequest>");
                    }

                    FileStr.Write("</Components>" + Environment.NewLine);

                    #region Section S1

                    dynamic s1 = _includeTheseBySections[Code.Constants.BOOK_SECTION_S1];
                    if ((s1 != null))
                        foreach (BatchInclusion bi in s1)
                            FileStr.Write(BuildXmlIncludePDF("IncludePDFCover", bi, false, false, false, "S1") + Environment.NewLine);
                    //

                    #endregion

                    FileStr.Write(BuildXmlTOCPage() + Environment.NewLine);

                    #region Section S3 (except ignored layouts)

                    dynamic s3 = _includeTheseBySections[Code.Constants.BOOK_SECTION_S3];
                    string[] s3docmaps = { "C8", "C9" };
                    string[] mys3Constant = { "TOC_MANAGEMENT", "TOC_REPORTS" };
                    
                    if (!layoutsToIgnore.Contains(layout))
                        if ((s3 != null))
                            foreach (BatchInclusion bi in s3)
                                FileStr.Write(BuildXmlIncludePDFWithDocmapIDs("IncludePDF", ref s3docmaps, bi, true, false, true, mys3Constant, "S3") + Environment.NewLine);
                    //

                    #endregion

                    #region Section S4

                    dynamic s4 = _includeTheseBySections[Code.Constants.BOOK_SECTION_S4];
                    if ((s4 != null))
                        foreach (BatchInclusion bi in s4)
                            FileStr.Write(BuildXmlIncludePDF("IncludePDF", bi, true, false, true, "S4") + Environment.NewLine);
                    //

                    #endregion

                    #region Section S5

                    dynamic s5 = _includeTheseBySections[Code.Constants.BOOK_SECTION_S5];
                    string[] s5docmaps = { "C5" };
                    string[] mys5Constant = { "TOC_NOTES" };
                    if ((s5 != null))
                        foreach (BatchInclusion bi in s5)
                            FileStr.Write(BuildXmlIncludePDFWithDocmapIDs("IncludePDF", ref s5docmaps, bi, true, false, true, mys5Constant, "S5") + Environment.NewLine);
                    //

                    #endregion

                    #region Ignored Layouts

                    if (layoutsToIgnore.Contains(layout))
                        if (s3 != null)
                            foreach (BatchInclusion bi in s3)
                                FileStr.Write(BuildXmlIncludePDFWithDocmapIDs("IncludePDF", ref s3docmaps, bi, true, false, true, mys3Constant, "S3") + Environment.NewLine);
                    //

                    #endregion

                    #region Section S6

                    dynamic s6 = _includeTheseBySections[Code.Constants.BOOK_SECTION_S6];
                    if (s6 != null)
                        foreach (BatchInclusion bi in s6)
                            FileStr.Write(BuildXmlIncludePDF("IncludePDFBlankPage", bi, false, false, false, "S6") + Environment.NewLine);
                    //

                    #endregion

                    #region Section S7

                    dynamic s7 = _includeTheseBySections[Code.Constants.BOOK_SECTION_S7];
                    if ((s7 != null))
                        foreach (BatchInclusion bi in s7)
                            FileStr.Write(BuildXmlIncludePDF("IncludePDFBackCover", bi, false, false, false, "S7") + Environment.NewLine);
                    //

                    #endregion

                    FileStr.Write("</BookletDocument>" + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "Exception occured during WriteInput. " + ex.Message + ex.ToString());
            }
        }

        private void WriteBatchReportInput()
        {
            _requestXml.Save(BatchReportInputFileName);
            TrackFileOnDisk(BatchReportInputFileName, Code.Constants.FILE_CATEGORY_INPUT);
        }

        private void WriteUploadToAzureProperties()
        {
            string outputFileName = UploadToAzureFileName;
            TrackFileOnDisk(outputFileName, Code.Constants.FILE_CATEGORY_INPUT);

            string uploadToAzureLogFileName = UploadToAzureLogFileName;
            TrackFileOnDisk(uploadToAzureLogFileName, Code.Constants.FILE_CATEGORY_OUTPUT);

            try
            {
                using (StreamWriter sw = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
                {
                    sw.Write("UploadToAzure.LogFileName=" + uploadToAzureLogFileName + Environment.NewLine);
                    sw.Write("UploadToAzure.AccountName=" + GetProperty(Code.Constants.ACCOUNT_NAME) + Environment.NewLine);
                    sw.Write("UploadToAzure.ContainerName=" + GetProperty(Code.Constants.CONTAINER_NAME) + Environment.NewLine);
                    sw.Write("UploadToAzure.BlobName=" + GetProperty(Code.Constants.BLOB_NAME) + Environment.NewLine);
                    sw.Write("UploadToAzure.Compress=" + GetProperty(Code.Constants.COMPRESS) + Environment.NewLine);
                    sw.Write("UploadToAzure.ZipOutputFileName=" + ZipFileName + Environment.NewLine);

                    if (GetProperty(Code.Constants.SINGLE_PDF).ToUpper().Equals("TRUE"))
                    {
                        // When singlePDF, we'll be uploading the batch pdf.
                        sw.Write("UploadToAzure.Include.File.1=" + PdfFileName + Environment.NewLine);

                        // We'll provide a name.  FYI, it may not be used (if we're also zipping, then it will be used inside the zip; otherwise, the blob name is how it gets stored in Azure).
                        string name = GetProperty(Code.Constants.SINGLE_PDF_FILE_NAME);
                        if (name.EndsWith(".zip"))
                            name = name.Substring(0, name.Length - 4) + ".pdf";
                        //

                        sw.Write("UploadToAzure.Include.Name.1=" + name + Environment.NewLine);

                        if (GetProperty(Code.Constants.COMPRESS).ToUpper().Equals("TRUE"))
                        {
                            if (AppConfig.ReportInZipEnabled)
                            {
                                sw.Write("UploadToAzure.Include.File.2=" + ReportFileName + Environment.NewLine);
                                sw.Write("UploadToAzure.Include.Name.2=" + ClientReportFileName() + Environment.NewLine);
                            }
                        }
                    }
                    else
                    {
                        Log(Code.Constants.SEVERE_JOB, "Book request was not single PDF. Requirements error - not sure how to upload this.");
                    }
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "Exception occured during WriteUploadToAzureProperties. " + ex.ToString());
            }
        }

        private void WriteTrace()
        {
            TrackFileOnDisk(TraceFileName, Code.Constants.FILE_CATEGORY_TRACE);

            try
            {
                using (StreamWriter sw = new StreamWriter(TraceFileName, false, Encoding.GetEncoding(1252)))
                {
                    sw.Write("%EXSTREAMEXE% " + ExstreamArgs() + Environment.NewLine);
                    sw.Write("%COMPRESSOREXE% " + CompressorArgs() + Environment.NewLine);
                    sw.Write("%JAVAEXE% %CP_UPLOADTOAZURE% " + UploadToAzureJavaArgs() + Environment.NewLine);
                    sw.Write("pause" + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "WriteTrace Exception: " + ex.ToString());
            }
        }

        private string BuildXmlIncludePDF(string entityName, BatchInclusion bi, bool addTOCEntry, bool addListing, bool addFooter, string bookSection)
        {
            CacheResource res = bi.CacheResource;

            StringBuilder sb = new StringBuilder();
            sb.Append("<" + entityName + " file=\"" + res.PdfFileName + "\" bookSection=\"" + bookSection + "\" startPage=\"1\" pages=\"" + res.GetPagesInPDF() + "\">");
            if (addTOCEntry)
            {
                sb.Append("<TOCEntry include=\"true\">");
                sb.Append("<Text style=\"\" bookSection=\"" + bookSection + "\" pageOffset=\"0\" section=\"" + Text2xml(bi.DocumentCode, true) + "\" docmapID=\"\">" + Text2xml(bi.Name) + "</Text>");
                sb.Append("</TOCEntry>");
            }
            if (addListing)
                sb.Append("<Listing include=\"true\"/>");
            if (addFooter)
                sb.Append("<Footer include=\"true\" reset=\"false\"/>");
            //

            sb.Append("</" + entityName + ">");
            return sb.ToString();
        }

        private string BuildXmlIncludePDFWithDocmapIDs(string entityName, ref string[] docmapIDs, BatchInclusion bi, bool addTOCEntry, bool addListing, bool addFooter, string[] myConstant, string bookSection)
        {
            CacheResource res = bi.CacheResource;

            StringBuilder sb = new StringBuilder();
            sb.Append("<" + entityName + " file=\"" + res.PdfFileName + "\" bookSection=\"" + bookSection + "\" startPage=\"1\" pages=\"" + res.GetPagesInPDF() + "\">");
            if (addTOCEntry)
            {
                sb.Append("<TOCEntry include=\"true\">");

                for (int i = 0; i <= docmapIDs.Length - 1; i++)
                    sb.Append("<Text style=\"\" constantID=\"" + myConstant[i].ToString() + "\" bookSection=\"" + bookSection + "\" pageOffset=\"0\" section=\"\" docmapID=\"" + docmapIDs[i].ToString() + "\"></Text>");
                //

                sb.Append("</TOCEntry>");
            }
            if (addListing)
                sb.Append("<Listing include=\"true\"/>");
            if (addFooter)
                sb.Append("<Footer include=\"true\" reset=\"false\"/>");
            //

            sb.Append("</" + entityName + ">");
            return sb.ToString();
        }

        private string BuildXmlTOCPage()
        {
            return "<TOCPage>" + "<Title>C2</Title>" + "<Footer include=\"true\" reset=\"false\"/>" + "</TOCPage>";
        }

        private string Text2xml(string text)
        {
            return Text2xml(text, false);
        }

        private string Text2xml(string text, bool escapeQuote)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    int iv = Code.Utilities.RetAsciiCode(c);
                    if (iv == 38)
                        sb.Append("&amp;");
                    else if (iv == 34 & escapeQuote == true)
                        sb.Append("&quot;");
                    else if (iv == 60)
                        sb.Append("&lt;");
                    else if (iv == 62)
                        sb.Append("&gt;");
                    else if (iv > 127)
                    {
                        string htmlnum = "&#" + iv.ToString() + ";";
                        sb.Append(htmlnum);
                    }
                    else
                        sb.Append(c);
                    //
                }

                return sb.ToString();

            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "text2xml Exception: " + ex.ToString());
                return text;
            }
        }

        private string CleanLinkedRequestXml(string payload)
        {
            StringBuilder sb = new StringBuilder(payload.Length);
            try
            {
                for (int i = 0; i < payload.Length; i++)
                {
                    char c = payload[i];
                    int iv = Utilities.RetAsciiCode(c);
                    if (iv > 127)
                    {
                        string htmlnum = "&#" + iv.ToString() + ";";
                        sb.Append(htmlnum);
                        Log(Code.Constants.DEBUG_JOB, "Cleaning character at position " + i.ToString() + ".  Converting Char " + c.ToString() + " to " + htmlnum);
                    }
                    else
                        sb.Append(c);
                    //
                }

                payload = sb.ToString();
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "cleanRequestXml Exception: " + ex.ToString());
            }

            return payload;
        }

        private KeyValuePair<bool, string> ReadLinkedFile()
        {
            bool foundFirstCutLocation = false,
                 foundLastCutLocation = false;
            string fileContents = File.ReadAllText(_linkedRequestFilename);

            int indexToCutAt = 2;

            for (int i = indexToCutAt; i < 100; i++)
            {
                if (fileContents[i] == '<')
                {
                    indexToCutAt = i;
                    foundFirstCutLocation = true;
                    break;
                }
            }

            fileContents = fileContents.Substring(indexToCutAt);

            for (int i = fileContents.Length - 2; i > fileContents.Length - 100; i--)
            {
                if(fileContents[i] == '<')
                {
                    indexToCutAt = i;
                    foundLastCutLocation = true;
                    break;
                }
            }

            return new KeyValuePair<bool, string>(foundFirstCutLocation && foundLastCutLocation, fileContents.Substring(0, indexToCutAt));
        }

        #endregion
    }
}