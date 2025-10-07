using BlueIDWebServices.Code;
using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.IO;
using System.Text;

namespace BlueIDWebServices.MRFPPublisher
{
    public class MultibookJob : BatchJob
    {
        #region Private Members

        private ArrayList _includeThese = new ArrayList();
        private BatchInclusion _controllingBI;

        #endregion

        #region Private Properties

        //private string UploadToAzureFileName { get { return _outputPath + "multibook/input/" + GetProperty(Code.Constants.REQUEST_ID) + ".UploadToAzure.properties"; } }
        //private string ZipFileName { get { return _outputPath + "multibook/output/" + GetProperty(Code.Constants.REQUEST_ID) + ".zip"; } }
        //private string ReportFileName { get { return _outputPath + "multibook/output/" + GetProperty(Code.Constants.REQUEST_ID) + ".report.csv"; } }
        //private string UploadToAzureLogFileName { get { return _outputPath + "multibook/azure/" + GetProperty(Code.Constants.REQUEST_ID) + ".log"; } }
        //private string TraceFileName { get { return _outputPath + "multibook/trace/" + GetProperty(Code.Constants.REQUEST_ID) + ".txt"; } }

        private string UploadToAzureFileName { get { return Path.Combine(_outputPath, "multibook","input", GetProperty(Code.Constants.REQUEST_ID) + ".UploadToAzure.properties" ); } }
        private string ZipFileName { get { return Path.Combine(_outputPath, "multibook", "output", GetProperty(Code.Constants.REQUEST_ID) + ".zip"); } }
        private string ReportFileName { get { return Path.Combine(_outputPath, "multibook", "output", GetProperty(Code.Constants.REQUEST_ID) + ".report.csv"); } }
        private string UploadToAzureLogFileName { get { return Path.Combine(_outputPath, "multibook", "azure", GetProperty(Code.Constants.REQUEST_ID) + ".log"); } }
        private string TraceFileName { get { return Path.Combine(_outputPath, "multibook", "trace", GetProperty(Code.Constants.REQUEST_ID) + ".txt"); } }

        #endregion

        #region Constructor

        public MultibookJob(ref ArrayList logmsgs, string outputPath, string envPath, string cachePath)
            : base(ref logmsgs, outputPath, envPath, cachePath)
        {
        }

        #endregion

        #region Overrides

        public override string GetJobType()
        {
            return Code.Constants.JOB_TYPE_MULTIBOOK;
        }

        #endregion

        #region Public Methods

        public void SetControllingBI(ref BatchInclusion bi)
        {
            _controllingBI = bi;
            TrackFileOnDisk(bi.CacheResource);
        }

        public void AddBatchGeneratedInclusion(ref BatchGeneratedInclusion bgi)
        {
            _includeThese.Add(bgi);
        }

        public override void WriteInputs()
        {
            CreateDirectories();
            WriteUploadToAzureProperties();
            WriteTrace();
        }

        public ArrayList GetIncludeFiles()
        {
            return _includeThese;
        }

        public string CombineReportParts()
        {
            if (AppConfig.ReportInZipEnabled)
            {
                bool processedM1 = false;

                StringBuilder sb = new StringBuilder();

                foreach (BatchGeneratedInclusion bgi in _includeThese)
                {
                    string file = Strings.Replace(bgi.FileName, "/output/", "/exstream/");

                    if (!processedM1)
                    {
                        string fileM1 = Strings.Replace(file, ".pdf", ".reportM1.csv");

                        if (File.Exists(fileM1))
                        {
                            Log(Code.Constants.DEBUG_JOB, "Reading M1 file into report: " + fileM1);
                            sb.Append(File.ReadAllText(fileM1));
                            processedM1 = true;
                        }
                    }

                    string fileM2 = Strings.Replace(file, ".pdf", ".reportM2.csv");

                    if (File.Exists(fileM2))
                    {
                        Log(Code.Constants.DEBUG_JOB, "Reading M2 file into report: " + fileM2);
                        sb.Append(File.ReadAllText(fileM2));
                    }
                }

                Log(Code.Constants.DEBUG_JOB, "Writing combined report file: " + ReportFileName);
                File.WriteAllText(ReportFileName, sb.ToString());
            }

            return String.Empty;
        }

        public string UploadToAzureJavaArgs()
        {
            // Protect against the devstoreaccount (this account cannot be reached, and is a local account for investorpos dev)
            if (GetProperty(Code.Constants.ACCOUNT_NAME).StartsWith("devstoreaccount"))
                return String.Empty;
            else
                return UploadToAzureFileName;
            //
        }

        #endregion

        #region Private Methods

        private void CreateDirectories()
        {
            //Code.Utilities.CreateDirectory(_outputPath + "multibook");
            //Code.Utilities.CreateDirectory(_outputPath + "multibook/input");
            //Code.Utilities.CreateDirectory(_outputPath + "multibook/output");
            //Code.Utilities.CreateDirectory(_outputPath + "multibook/azure");
            //Code.Utilities.CreateDirectory(_outputPath + "multibook/trace");



            Utilities.CreateDirectory(Path.Combine(_outputPath, "multibook"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "multibook", "input"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "multibook", "output"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "multibook", "azure"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "multibook", "trace"));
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
                    // hardcode compression to true
                    //FileStr.Write("UploadToAzure.Compress=" + GetProperty(COMPRESS) + vbNewLine)
                    FileStr.Write("UploadToAzure.Compress=True" + Environment.NewLine);

                    string zipOutputFileName = ZipFileName;
                    FileStr.Write("UploadToAzure.ZipOutputFileName=" + zipOutputFileName + Environment.NewLine);

                    string singlePDF = GetProperty(Code.Constants.SINGLE_PDF);
                    if (singlePDF.ToLower().Equals("true"))
                    {
                        Log(Code.Constants.SEVERE_JOB, "Multibook request was single PDF. Requirements error - not sure how to upload this.");
                    }
                    else
                    {
                        int count = 1;
                        foreach (BatchGeneratedInclusion bgi in _includeThese)
                        {
                            string file = bgi.FileName;
                            string name = bgi.Name;

                            FileStr.Write("UploadToAzure.Include.File." + count.ToString() + "=" + file + Environment.NewLine);
                            FileStr.Write("UploadToAzure.Include.Name." + count.ToString() + "=" + name + Environment.NewLine);
                            count = count + 1;
                        }
                        if (AppConfig.ReportInZipEnabled)
                        {
                            FileStr.Write("UploadToAzure.Include.File." + count.ToString() + "=" + ReportFileName + Environment.NewLine);
                            FileStr.Write("UploadToAzure.Include.Name." + count.ToString() + "=" + ClientReportFileName() + Environment.NewLine);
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