using BlueIDWebServices.Code;
using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class PackageJob : BatchJob
    {
        #region Private Members

        private XmlDocument _requestXml;
        public ArrayList _includeThese = new ArrayList();

        #endregion

        #region Private Properties

        //private string BatchAdditionalFilePathAndPrefix { get { return _outputPath + "package/input/" + GetProperty(Code.Constants.REQUEST_ID); } }
        //private string BatchInputFileName { get { return _outputPath + "package/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".batch.txt"; } }
        //private string BatchReportInputFileName { get { return _outputPath + "package/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".batch.xml"; } }
        //private string UploadToAzureFileName { get { return _outputPath + "package/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".UploadToAzure.properties"; } }
        //private string PdfFileName { get { return _outputPath + "package/output/" + GetProperty(Code.Constants.REQUEST_ID) + ".pdf"; } }
        //private string CsvFileName { get { return _outputPath + "package/output/" + GetProperty(Code.Constants.REQUEST_ID) + ".csv"; } }
        //private string ZipFileName { get { return _outputPath + "package/output/" + GetProperty(Code.Constants.REQUEST_ID) + ".zip"; } }
        //private string LogFileName { get { return _outputPath + "package/exstream/" + GetProperty(Code.Constants.REQUEST_ID) + ".log"; } }
        //private string ReportFileName { get { return _outputPath + "package/exstream/" + GetProperty(Code.Constants.REQUEST_ID) + ".report.csv"; } }
        //private string UploadToAzureLogFileName { get { return _outputPath + "package/azure/" + GetProperty(Code.Constants.REQUEST_ID) + ".log"; } }
        //private string TraceFileName { get { return _outputPath + "package/trace/" + GetProperty(Code.Constants.REQUEST_ID) + ".txt"; } }


        private string BatchAdditionalFilePathAndPrefix    { get{return Path.Combine(_outputPath, "package", "input",  GetProperty(Code.Constants.REQUEST_ID));}}
        private string BatchInputFileName { get {   return Path.Combine(_outputPath, "package", "input",  GetProperty(Code.Constants.REQUEST_ID) + ".batch.txt");}}
        private string BatchReportInputFileName  {   get {    return Path.Combine(_outputPath, "package", "input",  GetProperty(Code.Constants.REQUEST_ID) + ".batch.xml");}}
        private string UploadToAzureFileName { get  {    return Path.Combine(_outputPath, "package", "input",  GetProperty(Code.Constants.REQUEST_ID) + ".UploadToAzure.properties");}}
        private string PdfFileName{  get  {    return Path.Combine(_outputPath, "package", "output",  GetProperty(Code.Constants.REQUEST_ID) + ".pdf");}}
        private string CsvFileName {  get  {     return Path.Combine(_outputPath, "package", "output",  GetProperty(Code.Constants.REQUEST_ID) + ".csv");}}
        private string ZipFileName  {get { return Path.Combine(_outputPath, "package", "output",  GetProperty(Code.Constants.REQUEST_ID) + ".zip");}}
        private string LogFileName{  get {return Path.Combine(_outputPath, "package", "exstream",  GetProperty(Code.Constants.REQUEST_ID) + ".log");}}
        private string ReportFileName{get{return Path.Combine(_outputPath, "package", "exstream",  GetProperty(Code.Constants.REQUEST_ID) + ".report.csv");}}
        private string UploadToAzureLogFileName { get { return Path.Combine(_outputPath, "package", "azure", GetProperty(Code.Constants.REQUEST_ID) + ".log"); } }
        private string TraceFileName { get { return Path.Combine(_outputPath, "package", "trace" + GetProperty(Code.Constants.REQUEST_ID) + ".txt"); } }
        #endregion

        #region Constructor

        public PackageJob(ref ArrayList logmsgs, string outputPath, string envPath, string cachePath)
            : base(ref logmsgs, outputPath, envPath, cachePath)
        {
        }

        #endregion

        #region Overrides

        public override string GetJobType()
        {
            return Code.Constants.JOB_TYPE_PACKAGE;
        }

        public override void WriteInputs()
        {
            CreateDirectories();
            WriteBatchInput();
            WriteBatchReportInput();
            WriteUploadToAzureProperties();
            WriteTrace();
        }


        #endregion

        #region Public Methods

        public void AddBatchInclusion(BatchInclusion bi)
        {
            if (bi.CacheResource.IsSuitableFor(Code.Constants.JOB_TYPE_PACKAGE))
            {
                _includeThese.Add(bi);
                TrackFileOnDisk(bi.CacheResource);
            }
            else
            {
                Log(Code.Constants.DEBUG_JOB, "AddBatchInclusion. Unsuitable BI will be excluded. FileRequestID = " + bi.FileRequestID);
            }
        }

        public void SetRequestXml(ref XmlDocument requestXml)
        {
            _requestXml = requestXml;
        }

        public string ExstreamArgs()
        {
            string templateCode = String.Empty;
            if (_includeThese.Count > 0)
                templateCode = (_includeThese[0] as BatchInclusion).CacheResource.GetTemplateCodeFromInfo();
            //

            string controlFile = Utilities.GetExstreamControlFilePath("package", templateCode, _envPath);
            Log(Code.Constants.DEBUG_JOB, "Using template control file: " + controlFile);

            string controlArg = "-controlfile=" + _envPath + controlFile;
            string filemapArg = "-filemap=BATCH," + BatchInputFileName + " -filemap=BATCHREPORTINPUT," + BatchReportInputFileName + " -filemap=REPORTFILE," + ReportFileName;
            //string outputArg = "-outputfile=" + PdfFileName;
            string outputArg = "-filemap=SIMPLEX," + PdfFileName + " -filemap=DUPLEX,NUL";
            string msgArg = "-messagefile=" + LogFileName;

            TrackFileOnDisk(ReportFileName, Code.Constants.FILE_CATEGORY_OUTPUT);
            TrackFileOnDisk(PdfFileName, Code.Constants.FILE_CATEGORY_OUTPUT);
            TrackFileOnDisk(LogFileName, Code.Constants.FILE_CATEGORY_OUTPUT);

            string addparam = ReadAdditionalParamsFromFile(_envPath, controlFile);

            return controlArg + " " + (addparam.Length > 0 ? addparam + " " : String.Empty) + filemapArg + " " + outputArg + " " + msgArg;
        }

        public string CompressorArgs()
        {
            string singlePDF = GetProperty(Code.Constants.SINGLE_PDF);
            if (singlePDF.ToLower().Equals("true"))
            {
                string pdfFileName = PdfFileName;
                return pdfFileName + " " + pdfFileName;
            }
            else
            {
                return String.Empty;
            }
        }

        public string UploadToAzureJavaArgs()
        {
            string storageAccount = GetProperty(Code.Constants.ACCOUNT_NAME);

            // Protect against the devstoreaccount (this account cannot be reached, and is a local account for investorpos dev)
            if (storageAccount.StartsWith("devstoreaccount"))
                return String.Empty;
            //

            // Track the zip file.
            TrackFileOnDisk(ZipFileName, Code.Constants.FILE_CATEGORY_OUTPUT);

            // Return the properties file
            return UploadToAzureFileName;
        }

        public ArrayList GetIncludeFiles()
        {
            return _includeThese;
        }

        #endregion

        #region Private Methods

        private void CreateDirectories()
        {
            //Code.Utilities.CreateDirectory(_outputPath + "package");
            //Code.Utilities.CreateDirectory(_outputPath + "package/input");
            //Code.Utilities.CreateDirectory(_outputPath + "package/output");
            //Code.Utilities.CreateDirectory(_outputPath + "package/exstream");
            //Code.Utilities.CreateDirectory(_outputPath + "package/trace");
            //Code.Utilities.CreateDirectory(_outputPath + "package/addfile");


            Code.Utilities.CreateDirectory(Path.Combine(_outputPath , "package"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath , "package","input"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath , "package","output"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath , "package","exstream"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath , "package","trace"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath , "package","addfile"));
        }

        private void WriteBatchInput()
        {
            string outputFileName = BatchInputFileName;
            TrackFileOnDisk(outputFileName, Code.Constants.FILE_CATEGORY_INPUT, true);

            try
            {
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
                    foreach (BatchInclusion bi in _includeThese)
                        FileStr.Write(bi.CacheResource.PdfFileName + Code.Constants.TAB + bi.Name + Code.Constants.TAB + bi.FileName + Environment.NewLine);
                //

                // March 6, 2015: Save the additional files.
                foreach (BatchAdditionalFile baf in GetAdditionalFiles())
                {
                    string logmsg = String.Empty;
                    baf.SaveToDisk(BatchAdditionalFilePathAndPrefix, ref logmsg);

                    if (baf.IsSaved)
                        TrackFileOnDisk(baf.LocalFileName, Code.Constants.FILE_CATEGORY_INPUT);
                    else
                        Log(Code.Constants.SEVERE_JOB, logmsg);
                    //
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "Exception occured during WriteBatchInput. " + ex.ToString());
            }
        }

        private void WriteBatchReportInput()
        {
            string outputFileName = BatchReportInputFileName;
            _requestXml.Save(outputFileName);
            TrackFileOnDisk(outputFileName, Code.Constants.FILE_CATEGORY_INPUT);
        }

        private void WriteUploadToAzureProperties()
        {
            string outputFileName = UploadToAzureFileName;
            TrackFileOnDisk(outputFileName, Code.Constants.FILE_CATEGORY_INPUT);

            string uploadToAzureLogFileName = UploadToAzureLogFileName;
            TrackFileOnDisk(uploadToAzureLogFileName, Code.Constants.FILE_CATEGORY_OUTPUT);

            try
            {
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
                {
                    FileStr.Write("UploadToAzure.LogFileName=" + uploadToAzureLogFileName + Environment.NewLine);
                    FileStr.Write("UploadToAzure.AccountName=" + GetProperty(Code.Constants.ACCOUNT_NAME) + Environment.NewLine);
                    FileStr.Write("UploadToAzure.ContainerName=" + GetProperty(Code.Constants.CONTAINER_NAME) + Environment.NewLine);
                    FileStr.Write("UploadToAzure.BlobName=" + GetProperty(Code.Constants.BLOB_NAME) + Environment.NewLine);
                    FileStr.Write("UploadToAzure.Compress=" + GetProperty(Code.Constants.COMPRESS) + Environment.NewLine);
                    FileStr.Write("UploadToAzure.ZipOutputFileName=" + ZipFileName + Environment.NewLine);

                    string singlePDF = GetProperty(Code.Constants.SINGLE_PDF);
                    if (singlePDF.ToLower().Equals("true"))
                    {
                        // When singlePDF, we'll be uploading the batch pdf.
                        FileStr.Write("UploadToAzure.Include.File.1=" + PdfFileName + Environment.NewLine);

                        // We'll provide a name.  FYI, it may not be used (if we're also zipping, then it will be used inside the zip; otherwise, the blob name is how it gets stored in Azure).
                        string name = GetProperty(Code.Constants.SINGLE_PDF_FILE_NAME);
                        if ((name.EndsWith(".zip")))
                            name = name.Substring(0, name.Length - 4) + ".pdf";
                        //

                        FileStr.Write("UploadToAzure.Include.Name.1=" + name + Environment.NewLine);

                        int count = 2;
                        if (GetProperty(Code.Constants.COMPRESS).ToLower().Equals("true"))
                        {
                            // Include the report if it is enabled in the environment.
                            if (AppConfig.ReportInZipEnabled)
                            {
                                FileStr.Write("UploadToAzure.Include.File." + count.ToString() + "=" + ReportFileName + Environment.NewLine);
                                FileStr.Write("UploadToAzure.Include.Name." + count.ToString() + "=" + ClientReportFileName() + Environment.NewLine);
                                count = count + 1;
                            }
                        }

                        // March 6, 2015: Add additional files to zip.
                        foreach (BatchAdditionalFile baf in GetAdditionalFiles())
                        {
                            if (baf.IsSaved)
                            {
                                FileStr.Write("UploadToAzure.Include.File." + count.ToString() + "=" + baf.LocalFileName + Environment.NewLine);
                                FileStr.Write("UploadToAzure.Include.Name." + count.ToString() + "=" + baf.FileName + Environment.NewLine);
                                count = count + 1;
                            }
                        }
                    }
                    else
                    {
                        int count = 1;
                        foreach (BatchInclusion bi in _includeThese)
                        {
                            string file = bi.CacheResource.PdfFileName;
                            string name = bi.FileName;

                            FileStr.Write("UploadToAzure.Include.File." + count.ToString() + "=" + file + Environment.NewLine);
                            FileStr.Write("UploadToAzure.Include.Name." + count.ToString() + "=" + name + Environment.NewLine);
                            count = count + 1;
                        }
                        // Include the report if it is enabled in the environment.
                        if (AppConfig.ReportInZipEnabled)
                        {
                            FileStr.Write("UploadToAzure.Include.File." + count.ToString() + "=" + ReportFileName + Environment.NewLine);
                            FileStr.Write("UploadToAzure.Include.Name." + count.ToString() + "=" + ClientReportFileName() + Environment.NewLine);
                        }

                        // March 6, 2015: Add additional files to zip.
                        foreach (BatchAdditionalFile baf in GetAdditionalFiles())
                        {
                            if (baf.IsSaved)
                            {
                                FileStr.Write("UploadToAzure.Include.File." + count.ToString() + "=" + baf.LocalFileName + Environment.NewLine);
                                FileStr.Write("UploadToAzure.Include.Name." + count.ToString() + "=" + baf.FileName + Environment.NewLine);
                                count = count + 1;
                            }
                        }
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
            string outputFileName = TraceFileName;
            TrackFileOnDisk(outputFileName, Code.Constants.FILE_CATEGORY_TRACE);
            try
            {
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
                {
                    FileStr.Write("%EXSTREAMEXE% " + ExstreamArgs() + Environment.NewLine);
                    FileStr.Write("%COMPRESSOREXE% " + CompressorArgs() + Environment.NewLine);
                    FileStr.Write("%JAVAEXE% %CP_UPLOADTOAZURE% " + UploadToAzureJavaArgs() + Environment.NewLine);
                    FileStr.Write("pause" + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "WriteTrace Exception: " + ex.ToString());
            }
        }

        #endregion
    }
}