using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.Web.Services;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using BlueIDWebServices.Code;
using BlueIDWebServices.MRFPPublisher;
using System.Net;
using System.Web;
using System.Configuration;
using System.Collections.Generic;
using BlueIDWebServices.Process;
using Microsoft.Practices.EnterpriseLibrary.TransientFaultHandling;

namespace BlueIDWebServices
{
    [WebService(Namespace = "http://www.blueid.ca/wsclient/distributech")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [ToolboxItem(false)]
    public class Services : WebService
    {
        #region Web Methods
        //public static Queue pdfQueue = new Queue();

        private RetryPolicy<AODATransientErrorDetectionStrategy> _retryPolicy = new RetryPolicy<AODATransientErrorDetectionStrategy>(2, new TimeSpan(0, 0, 5));

        [WebMethod()]
        public XElement CreateDocument(XmlDocument requestXml)
        {

            //StreamWriter w1 = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "jleeLog.txt"));
            //w1.WriteLine("CreateDocument start : " + DateTime.Now.ToString("hh:mm:ss.fff"));
            //w1.Close();

            #region Setup directories

            string webServiceFolder = Path.Combine(AppConfig.EnvironmentBaseDirectory, "Webservice");
            string workingDir = Path.Combine(webServiceFolder, DateTime.Now.ToString("yyyy-MM-dd"));
            string cacheDir = Path.Combine(webServiceFolder, "cache");

            Utilities.CreateDirectory(webServiceFolder);
            //DeleteOldFiles(webServiceFolder); //*** remove this frmo the WS

            Utilities.CreateDirectory(workingDir);
            Utilities.CreateDirectory(cacheDir);
            Utilities.CreateDirectory(Path.Combine(cacheDir, "pdf"));
            Utilities.CreateDirectory(Path.Combine(cacheDir, "info"));
            Utilities.CreateDirectory(Path.Combine(cacheDir, "xml"));

            #endregion

            DocumentEntity entity = new DocumentEntity(requestXml, workingDir, AppConfig.EnvironmentBaseDirectory, cacheDir);
            entity.DoLogic();

            #region Process any chart jobs

            try
            {
                entity.Log("SERVICES", "**** Running Chart Jobs ***");
                foreach (ChartJob chartjob in entity.GetAllChartJobs())
                {
                    chartjob.WriteInputs();

                    RunExstream("", entity, chartjob.ExstreamArgs(), false, entity.Layout, entity.TemplateCode);
                }
            }
            catch (Exception ex)
            {
                entity.Log("SERVICES", "Exception: " + ex.ToString());
            }

            #endregion

            #region Process the document job

            entity.Log("SERVICES", "**** Running Document Jobs ***");
            DocumentJob docjob = entity.DocumentJob;
            string exstreamStatus = String.Empty;
            try
            {
                if (docjob == null)
                {
                    entity.Log("SERVICES", "DocumentJob is not initialized.");
                }
                else
                {
                    docjob.WriteInputs();
                    exstreamStatus = RunExstream("",entity, docjob.ExstreamArgs(), false, entity.Layout, entity.TemplateCode);
                }
            }
            catch (Exception ex)
            {
                entity.Log("SERVICES", "Exception: " + ex.ToString());
            }

            ArrayList variantDocumentJobs = entity.GetVariantDocumentJobs();
            if (variantDocumentJobs.Count > 0)
            {
                entity.Log("SERVICES", "**** Running Variant Document Jobs ***");
                foreach (DocumentJob vardocjob in variantDocumentJobs)
                {
                    vardocjob.WriteInputs();
                    exstreamStatus = RunExstream("",entity, vardocjob.ExstreamArgs(), false, entity.Layout, entity.TemplateCode);
                }
            }

            #endregion

            #region Create the base64 string representation.

            string base64String = String.Empty;

            if (exstreamStatus.StartsWith("Success:") && docjob != null)
            {
                if (entity.IsBatch)
                {
                    exstreamStatus = "Batch Request " + exstreamStatus;

                    docjob.CopyToCache();
                    RunPdfinfo(docjob.CachePdfFileName, docjob.CacheInfoFileName, entity.Layout, entity.TemplateCode);

                    foreach (DocumentJob vardocjob in variantDocumentJobs)
                    {
                        vardocjob.CopyToCache();
                        RunPdfinfo(vardocjob.CachePdfFileName, vardocjob.CacheInfoFileName, entity.Layout, entity.TemplateCode);
                    }
                }
                else
                {
                    base64String = Convert.ToBase64String(File.ReadAllBytes(docjob.PdfFileName));
                }
            }

            entity.SaveLog();

            #endregion

            if (entity == null)
                throw new Exception("Entity is null");
            //

            // Create the return xml
            XElement xdoc = new XElement("Document", new XAttribute("type", "xsd:base64Binary"), new XAttribute("compositionID", entity.RequestID), new XAttribute("status", exstreamStatus), base64String);

            #region Cleanup Charts

            try
            {

                if (AppConfig.DeleteChartLogFiles)
                    foreach (ChartJob chartjob in entity.GetAllChartJobs())
                        chartjob.CleanupAll();
                //

                if (AppConfig.DeleteDocumentLogFiles)
                {
                    docjob.CleanupAll();
                    foreach (DocumentJob vardocjob in variantDocumentJobs)
                        vardocjob.CleanupAll();
                    //
                }
            }
            catch
            {
                // do nothing
            }

            #endregion
            docjob = null;
            base64String = null;
            entity = null;

            //w1 = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "jleeLog.txt"));
            //w1.WriteLine("CreateDocument is done : " + DateTime.Now.ToString("hh:mm:ss.fff"));
            //w1.Close();


            return xdoc;
        }

        [WebMethod()]
        public XElement BatchRequest(XmlDocument requestXml, bool runAsynchronously)
        {

            //Get the batchID from the requestXML. 

            string BatchID = requestXml.SelectSingleNode("BatchRequest/Details/ID") == null ? string.Empty : requestXml.SelectSingleNode("BatchRequest/Details/ID").InnerText;
            string BusinessName = requestXml.SelectNodes("BatchRequest/Files")[0].SelectSingleNode("IncludeFile/LineOfBusinessName") == null ? "" : requestXml.SelectNodes("BatchRequest/Files")[0].SelectSingleNode("IncludeFile/LineOfBusinessName").InnerText;
            string IsSinglePDF = requestXml.SelectSingleNode("BatchRequest/Details/SinglePDF") == null ? "True" : requestXml.SelectSingleNode("BatchRequest/Details/SinglePDF").InnerText;
            string IsAODA = requestXml.SelectSingleNode("BatchRequest/Details/AODA") == null ? "N" : requestXml.SelectSingleNode("BatchRequest/Details/AODA").InnerText;
            string UserDefaultFileName = requestXml.SelectSingleNode("BatchRequest/Details/FileNamePattern") == null ? "N" : requestXml.SelectSingleNode("BatchRequest/Details/FileNamePattern").InnerText;
            string CtiParameter = requestXml.SelectSingleNode("BatchRequest/Details/CTI_PARAMETER") == null ? string.Empty : requestXml.SelectSingleNode("BatchRequest/Details/CTI_PARAMETER").InnerText;
            string IcfParameter = requestXml.SelectSingleNode("BatchRequest/Details/ICF_PARAMETER") == null ? string.Empty : requestXml.SelectSingleNode("BatchRequest/Details/ICF_PARAMETER").InnerText;

            UserDefaultFileName = (UserDefaultFileName.ToUpper() == "DEFAULT" ? "Y" : "N");

            if (!ConfigurationManager.AppSettings["AODA"].ToString().Contains("|" + BusinessName + "|")) BusinessName = ""; //BusinessName updated to blank if the client doesn't have AODA feature
            
            //azure - J.L 20181113 need to add remote paty
            string webServiceFolder = Path.Combine(AppConfig.EnvironmentBaseDirectory, "Webservice");
            //string webServiceFolder = Path.Combine(ConfigurationManager.AppSettings["LocalBaseDirectory"], "Webservice");
            //DeleteOldFiles(webServiceFolder); //delete old files according to DeleteFilesAfterXDays setting in web.config   *** needs a scheduled job

            BatchEntity entity = new BatchEntity(requestXml,
                                                 Path.Combine(webServiceFolder,  DateTime.Today.ToString("yyyy-MM-dd")),
                                                 AppConfig.EnvironmentBaseDirectory,
                                                  Path.Combine(webServiceFolder ,"cache"));
            entity.DoLogic();

            string status = String.Empty;

            try
            {
                if (entity.RunnableJob == null)
                {
                    entity.Log("SERVICES", "Error: Job is Null");
                }
                else if (entity.RunnableJob.GetJobType().Equals(Code.Constants.JOB_TYPE_PACKAGE))
                {
                    entity.Log("SERVICES", "PackageJob being run.");

                    PackageJob p = entity.RunnableJob as PackageJob;
                    p.WriteInputs();

                    string args = p.ExstreamArgs();
                    //20190730 Batch with multiple pdfs skips below
                    if (args.Length > 0 && IsSinglePDF.ToLower() == "true")
                        status = RunExstream(BusinessName, entity, args, AppConfig.CompressFiles, entity.Layout, entity.TemplateCode, AppConfig.ForceBatchesToUseNewExstreamVersion);
                    //20181023 Send an alert there is no args. 
                    else if (args.Length < 1)
                        Utilities.SendEmail(BatchID, "RunExstream but No args - JOB_TYPE_PACKAGE");

                    args = p.CompressorArgs();
                    if (args.Length > 0)  
                        status = RunPDFCompressor(entity, args);

                    // make call to Crawford Api if batch is AODA for single pdf output
                    if (IsAODA == "Y" && IsSinglePDF.ToLower() == "true")
                    {
                        _retryPolicy.ExecuteAction(() =>
                        {
                            GenerateSingleAODAPdf(entity, CtiParameter, IcfParameter, BatchID);
                        });
                    }

                    // make call to Crawford Api if batch is AODA and multiple pdf
                    if (IsAODA == "Y" && IsSinglePDF.ToLower() != "true")
                    {
                        _retryPolicy.ExecuteAction(() =>
                        {
                            GenerateMultipleAODAPdf(entity, p, CtiParameter, IcfParameter, BatchID);
                        });
                    }

                    args = p.UploadToAzureJavaArgs();
                    if (args.Length > 0)
                    {
                        entity.Log("SERVICES", "Uploading to Azure with params: " + args);
                        //  return RunJava("-cp " + AppConfig.EnvironmentBaseDirectory + "..\\Bin\\java\\bin;" + AppConfig.EnvironmentBaseDirectory + "..\\Bin\\java\\lib ca.blueid.app.UploadToAzure " + " " + arguments);
                        
                        try
                        {
                            UploadToAzure app = new UploadToAzure();
                            app.IsAODA = IsAODA;
                            app.BatchId = Convert.ToInt32(BatchID);
                            app.UseDefaultFileName = UserDefaultFileName;
                            status = app.Excute(args, BatchID);
                            entity.Log("SERVICES: Compressor", status);
                        }
                        catch (Exception ex)
                        {
                            using (StreamWriter outputFile = new StreamWriter(Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "error.txt"), true))
                            {
                                outputFile.WriteLine(DateTime.Now.ToString("yyyyMMdd_hhmm") + " - Error - Upload to Azure error: " + args+  " * ***"  +  ex.ToString());
                            }

                        }

                        //UploadToAzure app = new UploadToAzure();
                        //status = app.Excute(args);
                        //entity.Log("SERVICES: Compressor", status);

                    }

                    // status = RunUploadToAzureJava(entity, args);
                    //
                }
                else if (entity.RunnableJob.GetJobType().Equals(Code.Constants.JOB_TYPE_BOOK))
                {
                    entity.Log("SERVICES", "BookJob being run.");

                    BookJob bookjob = entity.RunnableJob as BookJob;
                    bookjob.WriteInputs();

                    string args = bookjob.ExstreamArgs();
                    if (args.Length > 0)
                    {
                        //status = RunExstream(BusinessName, entity, args, AppConfig.CompressFiles, entity.Layout, entity.TemplateCode);
                        status = RunExstream(BusinessName, entity, args, true, entity.Layout, entity.TemplateCode); // book case, compress it. 

                        entity.Log("SERVICES: Exstream", status);
                    }
                    else
                        Utilities.SendEmail(BatchID, "RunExstream but No args - JOB_TYPE_BOOK");


                    args = bookjob.CompressorArgs();
                    if (args.Length > 0)
                    {
                        status = RunPDFCompressor(entity, args);
                        entity.Log("SERVICES: Compressor", status);
                    }

                    // make call to Crawford Api if batch is AODA for single pdf output
                    if (IsAODA == "Y" && IsSinglePDF.ToLower() == "true")
                    {
                        _retryPolicy.ExecuteAction(() =>
                        {
                            GenerateSingleAODAPdfBook(entity, CtiParameter, IcfParameter, BatchID);
                        });
                    }

                    args = bookjob.UploadToAzureJavaArgs();
                    if (args.Length > 0)
                    {
                        status = RunUploadToAzureJava(entity, args, BatchID, IsAODA, UserDefaultFileName);
                        entity.Log("SERVICES: Azure", status);
                    }
                }
                else if (entity.RunnableJob.GetJobType().Equals(Code.Constants.JOB_TYPE_MULTIBOOK))
                {
                    entity.Log("SERVICES", "MultibookJob being run.");

                    MultibookJob multibookjob = entity.RunnableJob as MultibookJob;
                    multibookjob.WriteInputs();

                    foreach (BookJob bookjob in entity.IndividualBookJobs)
                    {
                        entity.Log("SERVICES", "Starting a new individual book job.");
                        bookjob.WriteInputs(true);

                        string args = bookjob.ExstreamArgs();
                        if (args.Length > 0)
                        {
                            //status = RunExstream(BusinessName, entity, args, false, entity.Layout, entity.TemplateCode);
                            status = RunExstream(BusinessName, entity, args, true, entity.Layout, entity.TemplateCode); //20200130 compress the book
                        }
                         
                        args = bookjob.CompressorArgs();
                        if (args.Length > 0)
                            status = RunPDFCompressor(entity, args);
                    }

                    // Combine the reports
                    multibookjob.CombineReportParts();

                    // make call to Crawford Api if batch is AODA and multiple pdf book
                    if (IsAODA == "Y" && IsSinglePDF.ToLower() != "true")
                    {
                        _retryPolicy.ExecuteAction(() =>
                        {
                            GenerateMultipleAODAPdfBook(entity, multibookjob, CtiParameter, IcfParameter, BatchID);
                        });
                    }

                    string uploadToAzureJavaArg = multibookjob.UploadToAzureJavaArgs();
                    if (uploadToAzureJavaArg.Length > 0)
                        status = RunUploadToAzureJava(entity, uploadToAzureJavaArg, BatchID, IsAODA, UserDefaultFileName);
                    //
               
                }
            }
            catch (Exception ex)
            {
                entity.Log("SERVICES", "Exception: " + ex.ToString());                
            }

            entity.Log("SERVICES", "Service logic complete");
            entity.SaveLog();

            #region Create the return xml

            XElement xdoc = new XElement("BatchJob", new XAttribute("runAsynchronously", runAsynchronously.ToString()), new XAttribute("status", status), entity.GetStatusMessage());

            if (entity != null && entity.RunnableJob != null)
            {
                if (entity.RunnableJob.GetJobType().Equals(Code.Constants.JOB_TYPE_PACKAGE))
                    if (AppConfig.DeletePackageLogFiles)
                        entity.RunnableJob.CleanupAll();
                if (entity.RunnableJob.GetJobType().Equals(Code.Constants.JOB_TYPE_BOOK))
                    if (AppConfig.DeleteBookLogFiles)
                        entity.RunnableJob.CleanupAll();
            }

            #endregion


            return xdoc;
        }

        private static void GenerateSingleAODAPdf(BatchEntity entity, string ctmParm, string icfParm, string batchId)
        {
            try
            {
                var pdfFilePath = Path.Combine(entity._outputPath, "package", "output", entity.RequestID + ".pdf");
                string jsonReq = CrawfordAPI.PrepareJson(pdfFilePath, ctmParm, icfParm);

                var pdfAODAResult = CrawfordAPI.ConvertToAODAPdf(jsonReq, batchId); //call to api

                string pdfAODApath = Path.Combine(entity._outputPath, "package", "output", entity.RequestID + "-AODA" + ".pdf");

                using (var fs = new FileStream(pdfAODApath, FileMode.CreateNew))
                {
                    pdfAODAResult.CopyTo(fs);
                }
            }
            catch (Exception ex)
            {
                entity.Log("SERVICES", "Error while generating single AODA pdf " + ex.Message + " - " + ex.StackTrace);
                Utilities.SendEmail(batchId, "Error while generating single AODA pdf " + ex.Message + " - " + ex.StackTrace);
            }
        }

        private static void GenerateSingleAODAPdfBook(BatchEntity entity, string ctmParm, string icfParm, string batchId)
        {
            try
            {
                var pdfFilePath = Path.Combine(entity._outputPath, "book", "output", entity.RequestID + ".pdf");
                string jsonReq = CrawfordAPI.PrepareJson(pdfFilePath, ctmParm, icfParm);

                var pdfAODAResult = CrawfordAPI.ConvertToAODAPdf(jsonReq, batchId); //call to api

                string pdfAODApath = Path.Combine(entity._outputPath, "book", "output", entity.RequestID + "-AODA" + ".pdf");

                using (var fs = new FileStream(pdfAODApath, FileMode.CreateNew))
                {
                    pdfAODAResult.CopyTo(fs);
                }
            }
            catch (Exception ex)
            {
                entity.Log("SERVICES", "Error while generating single AODA book pdf " + ex.Message + " - " + ex.StackTrace);
                Utilities.SendEmail(batchId, "Error while generating single AODA book pdf " + ex.Message + " - " + ex.StackTrace);
            }
        }

        private static void GenerateMultipleAODAPdf(BatchEntity entity, PackageJob job, string ctmParm, string icfParm, string batchId)
        {
            try
            {
                foreach(var file in job.GetIncludeFiles())
                {
                    if(((BatchInclusion)file).CacheResource.PdfFileExists)
                    {
                        var pdfFilePath = ((BatchInclusion)file).CacheResource.PdfFileName.ToString();
                        string jsonReq = CrawfordAPI.PrepareJson(pdfFilePath, ctmParm, icfParm);

                        var pdfAODAResult = CrawfordAPI.ConvertToAODAPdf(jsonReq, batchId); //call to api

                        string pdfAODApath = pdfFilePath.Replace(".pdf", "-AODA.pdf");

                        using (var fs = new FileStream(pdfAODApath, FileMode.CreateNew))
                        {
                            pdfAODAResult.CopyTo(fs);
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                entity.Log("SERVICES", "Error while generating multiple AODA pdf " + ex.Message + " - " + ex.StackTrace);
                Utilities.SendEmail(batchId, "Error while generating multiple AODA pdf " + ex.Message + " - " + ex.StackTrace);
            }
        }

        private static void GenerateMultipleAODAPdfBook(BatchEntity entity, MultibookJob job, string ctmParm, string icfParm, string batchId)
        {
            try
            {
                foreach (var file in job.GetIncludeFiles())
                {
                    var pdfFilePath = ((BatchGeneratedInclusion)file).FileName;
                    string jsonReq = CrawfordAPI.PrepareJson(pdfFilePath, ctmParm, icfParm);

                    var pdfAODAResult = CrawfordAPI.ConvertToAODAPdf(jsonReq, batchId); //call to api

                    string pdfAODApath = pdfFilePath.Replace(".pdf", "-AODA.pdf");

                    using (var fs = new FileStream(pdfAODApath, FileMode.CreateNew))
                    {
                        pdfAODAResult.CopyTo(fs);
                    }
                }

            }
            catch (Exception ex)
            {
                entity.Log("SERVICES", "Error while generating multiple AODA book pdf " + ex.Message + " - " + ex.StackTrace);
                Utilities.SendEmail(batchId, "Error while generating multiple AODA book pdf " + ex.Message + " - " + ex.StackTrace);
            }
        }

        //private void WriteLog(string msg)
        //{
        //    using (StreamWriter outputFile = new StreamWriter(Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "error.txt"), true))
        //    {
        //        outputFile.WriteLine(DateTime.Now.ToString("yyyyMMdd_hhmm") + " " + msg);
        //    }
        //}

        #endregion

        #region Private Methods

        private void DeleteOldFiles(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    DateTime cutoffDate = DateTime.Now.AddDays(-1 * AppConfig.DeleteFilesAfterXDays);

                    foreach (string f in Directory.GetFiles(path))
                    {
                        if (new FileInfo(f).CreationTime < cutoffDate)
                        {
                            try
                            {
                                File.Delete(f);
                            }
                            catch
                            {

                            }
                        }
                    }

                    foreach (string d in Directory.GetDirectories(path))
                        DeleteOldFiles(d);
                    //

                    if (Directory.GetFiles(path, "*.*", SearchOption.AllDirectories).Length == 0 && new DirectoryInfo(path).CreationTime < cutoffDate)
                    {
                        try
                        {
                            Directory.Delete(path);
                        }
                        catch
                        {

                        }
                    }
                }
            }
            catch
            {
                // don't do anything if we can't delete this
            }
        }

        private string RunPdfinfo(string pdfFilename, string txtFilename, string layout, string templateCode)
        {
            string result = RunProcess(AppConfig.PdfInfoFilePath, pdfFilename, false);
            using (StreamWriter sw = new StreamWriter(txtFilename, false, Encoding.GetEncoding(1252)))
            {
                sw.WriteLine("Layout: " + layout);
                sw.WriteLine("TemplateCode: " + templateCode);
                sw.Write(result);
            }

            return result;
        }

        private string RunExstream(string businessName, Entity entity, string arguments, bool compressFile, string layoutName, string templateCode, bool forceNewExstreamVersion = false)
        {
            entity.Log("SERVICES", "Running Exstream with params: " + arguments);


            string exStreamFilePath = AppConfig.ExStreamFilePath;
            string combinedLookup = layoutName + "," + templateCode;
            bool useNewVersionOfExstream = forceNewExstreamVersion;
            if (!String.IsNullOrEmpty(combinedLookup) && !useNewVersionOfExstream)
            {
                combinedLookup = combinedLookup.ToUpper();
                layoutName = layoutName.ToUpper();
                templateCode = templateCode.ToUpper();

                string filePath = Server.MapPath("~/NewExstreamClients.txt");
                if (File.Exists(filePath))
                {
                    entity.Log("SERVICES", String.Format("Searching 'NewExstreamClients.txt' for match of '{0}', starts with '{1}' or ends with '{2}'", combinedLookup, layoutName, templateCode));

                    foreach (string line in File.ReadAllLines(filePath))
                    {
                        //20190731 Updated the logic from if (!line.StartsWith("//") && (line.Trim().ToUpper().Equals(combinedLookup) || line.StartsWith(layoutName) || line.EndsWith(templateCode)))
                        string[] lineDetail = line.Split(',');
                        //if (!line.StartsWith("//") && (line.Replace("-", "_").Trim().ToUpper().Equals(combinedLookup) || lineDetail[0].Replace("-", "_").Equals(layoutName) || lineDetail[1].Equals(templateCode)))
                        if (!line.StartsWith("//") && lineDetail[1].Equals(templateCode)) //20190802 updated to check only the template code
                        {
                            useNewVersionOfExstream = true;
                            entity.Log("SERVICES", "Found matching line in 'NewExstreamClients.txt': " + line);
                        }
                    }
                }
            }

            if (useNewVersionOfExstream)
            {
                exStreamFilePath = AppConfig.ExStreamFilePathNew;
                entity.Log("SERVICES", "Using new version of Exstream");
            }

            //string result = Utilities.RunProcess(exStreamFilePath, arguments, 30000);
            //Only extream process in the remote server(true). Other processes are in local server(false)
            string result = Utilities.RunProcess(exStreamFilePath, arguments, -1, true);
            entity.Log("RESULT", result);

            
            if (compressFile)
            {
                string filePath = String.Empty;
                //filePath = Path.Combine(entity._outputPath, "package", "output", entity.RequestID + ".pdf"); this doesn't work for all cases

                //20200226 it seems the arguments have been changed. It checks -messageFile=
                //string[] split = arguments.Split(new string[1] { "-outputfile=" }, StringSplitOptions.RemoveEmptyEntries);
                string[] split = arguments.Split(new string[1] { "-messagefile=" }, StringSplitOptions.RemoveEmptyEntries);

                if (split.Length > 1)
                {
                    //filePath = split[1].Substring(0, split[1].IndexOf(" -messagefile"));
                    filePath = split[1].Replace("\\exstream\\", "\\output\\").Replace(".log", ".pdf");
                }
                //else if (split.Length > 0)
                //{
                //    split = arguments.Split(new string[1] { "-filemap=BATCH," }, StringSplitOptions.RemoveEmptyEntries);

                //    filePath = split[0].Substring(0, split[0].IndexOf(" -messagefile"));
                //    //filePath = Path.Combine(entity._outputPath, "package", "output", entity.RequestID + ".pdf");
                //    string[] messageFileSplit = arguments.Split(new string[1] { "-filemap=BATCH," }, StringSplitOptions.RemoveEmptyEntries);
                //    string[] batchSplit = messageFileSplit[1].Split(new string[1] { "-filemap=" }, StringSplitOptions.RemoveEmptyEntries);
                //    filePath = Path.GetFileNameWithoutExtension(messageFileSplit[1]) + ".pdf";
                //    filePath = batchSplit[0].Replace("\\input\\", "\\output\\").Replace("batch.txt ", "pdf");
                //}


                if (!String.IsNullOrEmpty(filePath))
                {
                    entity.Log("SERVICES", "Compressing file: " + filePath);

                    Utilities.CompressPDF(filePath, filePath);
                }
            }

            return result;
        }
        
        private string RunPDFCompressor(Entity entity, string arguments)
        {
            if (AppConfig.EnableCompressor)
            {
                entity.Log("SERVICES", "Running Compressor with params: " + arguments);
                string status = RunProcess(AppConfig.PdfCompressorFilePath, "-$ 85XSD3234455P5CWET57 " + arguments, false);
                entity.Log("SERVICES", "Compressor results: " + status);
                return status;
            }
            else
            {
                entity.Log("SERVICES", "Compressor disabled");
                return "Compressor disabled";
            }
        }

        private string RunUploadToAzureJava(Entity entity, string arguments, string BatchID, string isAODA, string userDefaultFileName)
        {
            entity.Log("SERVICES", "Uploading to Azure with params: " + arguments);
            //J.L. GLC missed this line. Updated with similar logic
            //return RunJava("-cp " + AppConfig.EnvironmentBaseDirectory + "..\\Bin\\java\\bin;" + AppConfig.EnvironmentBaseDirectory + "..\\Bin\\java\\lib ca.blueid.app.UploadToAzure " + " " + arguments);
            
            UploadToAzure app = new UploadToAzure();
            app.IsAODA = isAODA;
            app.BatchId = Convert.ToInt32(BatchID);
            app.UseDefaultFileName = userDefaultFileName;
            return  app.Excute(arguments, BatchID);
           
        }

        //private string RunJava(string arguments)
        //{
        //    return RunProcess(AppConfig.JavaFilePath, arguments);
        //}

        private string RunProcess(string executable, string arguments, bool isInRemoteServer)
        {
            return Utilities.RunProcess(executable, arguments, -1, isInRemoteServer);
        }

        #endregion

        #region Not Used

        //private string RunGhostscript(string arguments)
        //{
        //    return RunProcess(AppConfig.GhostScriptFilePath, arguments);
        //}

        //private string RunNConvert(string arguments)
        //{
        //    return RunProcess(AppConfig.NConvertFilePath, arguments);
        //}

        #endregion



    
    }

    public class AODATransientErrorDetectionStrategy : ITransientErrorDetectionStrategy
    {
        /// <summary>
        /// Determines whether the specified exception represents a transient failure   
        /// that can be compensated by a retry.
        /// </summary>
        /// <param name="ex">The exception object to be verified.</param>
        /// <returns>True if the specified exception is considered as transient, 
        /// otherwise false.</returns>
        public bool IsTransient(Exception ex)
        {
            return ex.Message.Contains("AODA service was unable to process request") && ex.Message.Contains("Could not find file");
        }
    }


}