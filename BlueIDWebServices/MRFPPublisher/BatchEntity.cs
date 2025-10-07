using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using BlueIDWebServices.Code;

namespace BlueIDWebServices.MRFPPublisher
{
    public class BatchEntity : Entity
    {
        #region Private Members

        private PackageJob _packageJob;
        private BookJob _bookJob;
        private MultibookJob _multibookJob;
        private ArrayList _templateLayout = new ArrayList();

        private string _batchType;
        private string _batchID;
        private string _singlePDF;
        private string _compress;
        private string _cultureCode;
        private string _createDate;
        private string _isAODA;

        #endregion

        #region Constructor

        public BatchEntity(XmlDocument requestXml, string outputPath, string envPath, string cachePath)
            : base(requestXml, outputPath, envPath, cachePath)
        {
            IndividualBookJobs = new ArrayList();
        }

        #endregion

        #region Public Properties

        public RunnableJob RunnableJob { get; private set; }
        public ArrayList IndividualBookJobs { get; private set; }
        public string Layout { get; private set; }
        public string TemplateCode { get; private set; }

        #endregion

        #region Public Methods

        public string GetStatusMessage()
        {
            return "Hey,hey! Batch Status message.";
        }

        public void SaveLog()
        {
            //WriteLog(_outputPath + "ws-BatchRequest/debug/" + _batchType + _batchID + "." + RequestID + ".log", true);
            WriteLog(Path.Combine(_outputPath, "ws-BatchRequest", "debug", _batchType + _batchID + "." + RequestID + ".log"), true);
        }

        public void DoLogic()
        {
            CreateDirectories();
            CacheManager cacheManager = null;
            ArrayList biCandidates = null;


            try
            {
                XmlNode nodeBatchRequest = _requestXml.FirstChild;
              //  nodeBatchRequest = _requestXml.SelectSingleNode("PublisherRequest"); //Added to get xml element.
                XmlNode targetNode = nodeBatchRequest.SelectSingleNode("RequestID");

                if (targetNode == null)
                {
                    DoLogic2();
                    return;
                }

                RequestID = targetNode.InnerText;
                //  RequestID = targetNode.SelectSingleNode("RequestID").InnerText;//Added to get request ID
                //_requestXml.Save(_outputPath + "ws-BatchRequest/xml/" + RequestID + ".xml");
                _requestXml.Save(Path.Combine(_outputPath , "ws-BatchRequest","xml" ,RequestID + ".xml"));

                //Read the batch type. Default to package if it's not in the xml, for backwards compatibility.
                targetNode = nodeBatchRequest.SelectSingleNode("BatchType");
                _batchType = targetNode == null ? Constants.BATCH_TYPE_PACKAGE : targetNode.InnerText;

                 XmlNode nodeFiles = nodeBatchRequest.SelectSingleNode("Files");
                //  XmlNode nodeFiles = _requestXml.SelectSingleNode("DocumentName");
                //XmlNode nodeFilesVal = _requestXml.FirstChild;
                //nodeFilesVal = _requestXml.SelectSingleNode("PublisherRequest"); //Added to get xml element.
                //XmlNode nodeFiles = nodeFilesVal.SelectNodes(nodeFilesVal);
                //
                // XmlNode nodeMRFPPublisherRequest = _requestXml.FirstChild;

                //  nodeMRFPPublisherRequest = _requestXml.SelectSingleNode("PublisherRequest"); //Added to get xml element.

                //  XmlNode nodeCompositionParameters = nodeMRFPPublisherRequest.SelectSingleNode("CompositionParameters");
                //

                // XmlNode nodeFiles = nodeBatchRequest.SelectNodes("DocumentName"); //Toget file name
                _singlePDF = GetAttributeOrChildValue(nodeFiles, "singlePDF", "false");
                _compress = GetAttributeOrChildValue(nodeFiles, "compress", "true");
                _batchID = String.Empty;

                // Initialize a cache manager, and a holding array for the BI
                cacheManager = new CacheManager(_cachePath);
                biCandidates = new ArrayList();

                foreach (XmlNode nodeIncludeFile in nodeFiles.SelectNodes("IncludeFile"))
                {
                    string fileRequestID = GetAttributeOrChildValue(nodeIncludeFile, "fileRequestID", String.Empty);

                    // the GUID is mandatory.
                    if (String.IsNullOrEmpty(fileRequestID))
                    {
                        Log(Constants.DEBUG, "Skipping IncludeFile because it has no fileRequestID.");
                        continue;
                    }

                    string name = GetAttributeOrChildValue(nodeIncludeFile, "name", String.Empty);
                    string filename = GetAttributeOrChildValue(nodeIncludeFile, "filename", String.Empty);
                    string book = GetAttributeOrChildValue(nodeIncludeFile, "book", "false").ToLower();
                    string groupName = GetAttributeOrChildValue(nodeIncludeFile, "groupName", String.Empty);
                    string documentCode = GetAttributeOrChildValue(nodeIncludeFile, "documentCode", String.Empty);

                    // Create a candidate for this fileRequestID
                    // Remember, it is only a candidate, as we're not sure if it's valid in the cache yet, for this given job.
                    biCandidates.Add(new BatchInclusion(fileRequestID, name, filename, book, documentCode, cacheManager.LoadFromCache(fileRequestID)));
                }

                // Construct and initialzie the Job.
                if (_batchType.Equals(Constants.BATCH_TYPE_BOOK))
                {
                    if (_singlePDF.ToUpper().Equals("TRUE"))
                    {
                        _bookJob = new BookJob(ref _logmsgs, _outputPath, _envPath, _cachePath);
                        _bookJob.SetRequestXml(ref _requestXml);
                        RunnableJob = _bookJob;
                        InitBookJobBIs(ref biCandidates, ref cacheManager);
                    }
                    else
                    {
                        _multibookJob = new MultibookJob(ref _logmsgs, _outputPath, _envPath, _cachePath);
                        RunnableJob = _multibookJob;
                        InitMultibookJobBIs(ref biCandidates, ref cacheManager, ref _logmsgs, _outputPath, _envPath, _cachePath);
                    }
                }
                else if (_batchType.Equals(Constants.BATCH_TYPE_PACKAGE))
                {
                    _packageJob = new PackageJob(ref _logmsgs, _outputPath, _envPath, _cachePath);
                    _packageJob.SetRequestXml(ref _requestXml);
                    RunnableJob = _packageJob;
                    InitPackageJobBIs(ref biCandidates);
                }

                //string singlePdfFileName = nodeFiles.Attributes["filename"] == null ? "default" : nodeFiles.Attributes["filename"].Value;
                string singlePdfFileName = "default";

                if (nodeFiles.Attributes["filename"] != null)
                    singlePdfFileName = nodeFiles.Attributes["filename"].Value;
                if (nodeFiles.Attributes["name"] != null)
                {
                    string previousExtension = Path.GetExtension(singlePdfFileName);
                    singlePdfFileName = nodeFiles.Attributes["name"].Value + previousExtension;
                }


                XmlNode nodeDeliveryParameters = nodeBatchRequest.SelectSingleNode("DeliveryParameters");
                XmlNode nodeStorage = nodeDeliveryParameters.SelectSingleNode("Storage");

                string storageContainer = nodeStorage.SelectSingleNode("ContainerName").InnerText;
                string storageAccount = nodeStorage.SelectSingleNode("AccountName").InnerText;
                // default blob name to singlePdfFileName, if it doesn't exist.
                targetNode = nodeStorage.SelectSingleNode("BlobName");
                string storageBlob = targetNode == null ? singlePdfFileName : targetNode.InnerText;

                if (RunnableJob != null)
                {
                    RunnableJob.AddProperty(Constants.REQUEST_ID, RequestID);
                    RunnableJob.AddProperty(Constants.COMPRESS, _compress);
                    RunnableJob.AddProperty(Constants.SINGLE_PDF, _singlePDF);
                    RunnableJob.AddProperty(Constants.SINGLE_PDF_FILE_NAME, singlePdfFileName);
                    RunnableJob.AddProperty(Constants.CONTAINER_NAME, storageContainer);
                    RunnableJob.AddProperty(Constants.ACCOUNT_NAME, storageAccount);
                    RunnableJob.AddProperty(Constants.BLOB_NAME, storageBlob);
                }
            }
            catch (Exception ex)
            {
                Log(Constants.SEVERE, ex.Message + ex.StackTrace);
            }
            finally
            {
                cacheManager = null;
                biCandidates = null;
            }
        }

        public void DoLogic2()
        {
            CreateDirectories();
            CacheManager cacheManager = null;
            ArrayList biCandidates = null;


            try
            {
                XmlNode nodeBatchRequest = _requestXml.FirstChild;
                XmlNode nodeRequest = nodeBatchRequest.SelectSingleNode("Request");
                XmlNode nodeDetails = nodeBatchRequest.SelectSingleNode("Details");
                RequestID = nodeRequest.SelectSingleNode("ID").InnerText;
                //_requestXml.Save(_outputPath + "ws-BatchRequest/xml/" + RequestID + ".xml");
                _requestXml.Save(Path.Combine(_outputPath, "ws-BatchRequest","xml" , RequestID + ".xml"));

                _createDate = GetAttributeOrChildValue(nodeRequest, "CreatedDate", String.Empty);
                _batchType = GetAttributeOrChildValue(nodeDetails, "Type", Constants.BATCH_TYPE_PACKAGE);
                _singlePDF = GetAttributeOrChildValue(nodeDetails, "SinglePDF", "false").ToLower();
                _compress = GetAttributeOrChildValue(nodeDetails, "Compress", "true").ToLower();
                _batchID = GetAttributeOrChildValue(nodeDetails, "ID", "Unknown");
                _cultureCode = GetAttributeOrChildValue(nodeDetails, "CultureCode", String.Empty);
                _isAODA = GetAttributeOrChildValue(nodeDetails, "AODA", "N");

                // Initialize a cache manager, and a holding array for the BI
                cacheManager = new CacheManager(_cachePath);
                biCandidates = new ArrayList();


                foreach (XmlNode nodeIncludeFile in nodeBatchRequest.SelectSingleNode("Files").SelectNodes("IncludeFile"))
                {
                    string fileRequestID = GetAttributeOrChildValue(nodeIncludeFile, "FileRequestID", String.Empty);

                    // the GUID is mandatory.
                    if (fileRequestID.Equals(String.Empty))
                    {
                        Log(Constants.DEBUG, "Skipping IncludeFile because it has no fileRequestID.");
                        continue;
                    }

                    XmlNode nodeDocument = nodeIncludeFile.SelectSingleNode("Document");

                    biCandidates.Add(new BatchInclusion(fileRequestID,
                                                        GetAttributeOrChildValue(nodeDocument, "Name", String.Empty),
                                                        GetAttributeOrChildValue(nodeIncludeFile, "FileName", String.Empty),
                                                        GetAttributeOrChildValue(nodeIncludeFile, "Book", "false").ToLower(),
                                                        GetAttributeOrChildValue(nodeDocument, "Code", String.Empty),
                                                        cacheManager.LoadFromCache(fileRequestID)));


                    XmlNode nodeTemplate = nodeIncludeFile.SelectSingleNode("Template");
                    if ((nodeTemplate != null))
                    {
                        string layout = GetAttributeOrChildValue(nodeTemplate, "Layout", String.Empty),
                               templateCode = GetAttributeOrChildValue(nodeTemplate, "TemplateCode", String.Empty);
                        _templateLayout.Add(layout);
                        if (String.IsNullOrEmpty(Layout))
                            Layout = layout;
                        if (String.IsNullOrEmpty(TemplateCode))
                            TemplateCode = templateCode;
                        //
                    }
                }

                // Construct and initialzie the Job.
                if (_batchType.Equals(Constants.BATCH_TYPE_BOOK))
                {
                    if (_singlePDF.ToUpper().Equals("TRUE"))
                    {
                        _bookJob = new BookJob(ref _logmsgs, _outputPath, _envPath, _cachePath);
                        _bookJob.SetRequestXml(ref _requestXml);
                        RunnableJob = _bookJob;
                        InitBookJobBIs(ref biCandidates, ref cacheManager);
                    }
                    else
                    {
                        _multibookJob = new MultibookJob(ref _logmsgs, _outputPath, _envPath, _cachePath);
                        RunnableJob = _multibookJob;
                        InitMultibookJobBIs(ref biCandidates, ref cacheManager, ref _logmsgs, _outputPath, _envPath, _cachePath);
                    }

                }
                else if (_batchType.Equals(Constants.BATCH_TYPE_PACKAGE))
                {
                    _packageJob = new PackageJob(ref _logmsgs, _outputPath, _envPath, _cachePath);
                    _packageJob.SetRequestXml(ref _requestXml);
                    RunnableJob = _packageJob;
                    InitPackageJobBIs(ref biCandidates);

                }

                // Mar 6, 2015: Handle additional files.
                XmlNode targetNode = nodeBatchRequest.SelectSingleNode("AdditionalFiles");
                if (targetNode != null)
                {
                    // Cast the (runnable) job into a BatchJob, as only BatchJob can handle additional files.
                    BatchJob batchjob = (BatchJob)RunnableJob;

                    // Assume multiple additional files can exist.
                    foreach (XmlNode nodeAddFile in targetNode.SelectNodes("File"))
                    {
                        string afFileName = GetAttributeOrChildValue(nodeAddFile, "FileName", String.Empty);
                        string afMimeType = GetAttributeOrChildValue(nodeAddFile, "MimeType", String.Empty);
                        string afBase64content = nodeAddFile.InnerText;

                        // Reject empty content.
                        if (String.IsNullOrEmpty(afBase64content))
                        {
                            Log(Constants.DEBUG, "Rejecting additonal file because it has no content.");
                            continue;
                        }

                        // Add file to job.
                        BatchAdditionalFile baf = new BatchAdditionalFile(afFileName, afMimeType, afBase64content);
                        batchjob.AddAdditionalFile(ref baf);
                        Log(Constants.DEBUG, "Additonal file added to batch job. " + afFileName);
                    }
                }

                if (RunnableJob != null)
                {
                    RunnableJob.AddProperty(Constants.REQUEST_ID, RequestID);
                    RunnableJob.AddProperty(Constants.COMPRESS, _compress);
                    RunnableJob.AddProperty(Constants.SINGLE_PDF, _singlePDF);

                    XmlNode nodeDeliveryParameters = nodeBatchRequest.SelectSingleNode("DeliveryParameters");
                    XmlNode nodeStorage = nodeDeliveryParameters.SelectSingleNode("Storage");
                    string singlePdfFileName = GetAttributeOrChildValue(nodeDetails, "FileName", "default");
                    RunnableJob.AddProperty(Constants.COMPRESSED_FILE_NAME, singlePdfFileName);

                    bool changeFileName = _singlePDF.ToUpper().Equals("TRUE");

                    if (!changeFileName)
                        changeFileName = biCandidates.Count == 1;
                    if (!changeFileName && _bookJob != null)
                    {
                        int bookCount = 0;
                        for (int i = 0; i < biCandidates.Count; i++)
                            if ((biCandidates[i] as BatchInclusion) != null && (biCandidates[i] as BatchInclusion).Book.ToUpper().Equals("TRUE"))
                                bookCount++;

                        changeFileName = bookCount == 1;
                    }

                    if (changeFileName)
                    {
                        string previousExtension = Path.GetExtension(singlePdfFileName);
                        string singleFileName = GetAttributeOrChildValue(nodeDetails, "Name", String.Empty);
                        if (!String.IsNullOrEmpty(singleFileName))
                            singlePdfFileName = singleFileName + previousExtension;
                        //
                    }

                    RunnableJob.AddProperty(Constants.SINGLE_PDF_FILE_NAME, singlePdfFileName);
                    RunnableJob.AddProperty(Constants.CULTURE_CODE, _cultureCode);
                    RunnableJob.AddProperty(Constants.CREATE_DATE, _createDate);

                    if (_templateLayout.Count > 0)
                        RunnableJob.AddProperty(Constants.TEMPLATE_LAYOUT, _templateLayout[0].ToString());
                    else
                        RunnableJob.AddProperty(Constants.TEMPLATE_LAYOUT, String.Empty);
                    //

                    RunnableJob.AddProperty(Constants.CONTAINER_NAME, nodeStorage.SelectSingleNode("ContainerName").InnerText);
                    RunnableJob.AddProperty(Constants.ACCOUNT_NAME, nodeStorage.SelectSingleNode("AccountName").InnerText);
                    RunnableJob.AddProperty(Constants.BLOB_NAME, nodeStorage.SelectSingleNode("BlobName") == null ? singlePdfFileName : nodeStorage.SelectSingleNode("BlobName").InnerText);
                }
            }
            catch (Exception ex)
            {
                Log(Constants.SEVERE, ex.Message + ex.StackTrace);
            }
            finally
            {
                cacheManager = null;
                biCandidates = null;
            }
        }

        #endregion

        #region Private Methods

        private void WriteLog(string outputFileName, bool showValues)
        {
            try
            {
                Encoding EncodingOut = Encoding.GetEncoding(1252);
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, EncodingOut))
                {
                    if (showValues)
                    {
                        FileStr.Write("------------- values -------------------" + Environment.NewLine);
                        FileStr.Write("RequestID:" + Code.Constants.TAB + RequestID + Environment.NewLine);
                        FileStr.Write("BatchID:" + Code.Constants.TAB + _batchID + Environment.NewLine);
                        FileStr.Write("SinglePDF:" + Code.Constants.TAB + _singlePDF + Environment.NewLine);
                        FileStr.Write("Status:" + Code.Constants.TAB + GetStatusMessage() + Environment.NewLine);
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

        private string GetAttributeOrChildValue(XmlNode node, string nodeName, string defaultText)
        {
            XmlNode targetNode = node.SelectSingleNode(nodeName);
            if (targetNode == null)
            {
                if (node.Attributes[nodeName] == null)
                    return defaultText;
                else
                    return node.Attributes[nodeName].Value;
                //
            }
            else
                return node.SelectSingleNode(nodeName).InnerText;
            //
        }

        private void InitPackageJobBIs(ref ArrayList biCandidates)
        {
            foreach (BatchInclusion bi in biCandidates)
            {
                CacheResource cacheRes = bi.CacheResource;

                // Abort if we're not suitable
                if (!cacheRes.IsSuitableFor(Constants.JOB_TYPE_PACKAGE))
                    Log(Constants.DEBUG, "Initializing PackageJob BI's. Cache Resource not suitable for " + bi.FileRequestID);
                else
                    _packageJob.AddBatchInclusion(bi);// Add this BatchInclusion to the Package Job
                //
            }
        }

        private void InitBookJobBIs(ref ArrayList biCandidates, ref CacheManager cacheManager)
        {
            foreach (BatchInclusion bi in biCandidates)
            {
                // Which section should this be added to?
                if (bi.Book.ToUpper().Equals("TRUE"))
                {
                    // Abort if we're not suitable controlling BI
                    if (!bi.CacheResource.IsSuitableFor(Constants.JOB_TYPE_BOOK))
                    {
                        Log(Constants.DEBUG, "Initializing BookJob BI's. Cache Resource not suitable for " + bi.FileRequestID);
                        continue;
                    }

                    // The book BI is the controlling BI.
                    _bookJob.SetControllingBI(bi);

                    // We really should use the controlling BI to determine the sections.
                    // But for now, Hard code for FSCB!!
                    foreach (string type in new List<string>() {
                                                            Constants.BOOK_SECTION_S1,
                                                            Constants.BOOK_SECTION_S3,
                                                            Constants.BOOK_SECTION_S5,
                                                            Constants.BOOK_SECTION_S6,
                                                            Constants.BOOK_SECTION_S7
                                                        })
                    {
                        string typeKey = type.Substring(type.Length - 2);
                        _bookJob.AddBatchInclusion(new BatchInclusion(bi.FileRequestID + "-" + typeKey,
                                                                bi.Name,
                                                                bi.FileName,
                                                                bi.Book,
                                                                bi.DocumentCode,
                                                                cacheManager.LoadFromCache(bi.FileRequestID + "-" + typeKey)),
                                                    type);
                    }
                }
                else
                {
                    // Section 4. The Meat. No special logic needed.
                    _bookJob.AddBatchInclusion(bi, Constants.BOOK_SECTION_S4);
                }
            }
        }

        private void InitMultibookJobBIs(ref ArrayList biCandidates, ref CacheManager cacheManager, ref ArrayList logmsgs, string outputPath, string envPath, string cachePath)
        {
            BatchInclusion controllingBI = default(BatchInclusion);
            controllingBI = null;

            // Step 1. Find the controlling bi
            for (int i = 0; i < biCandidates.Count; i++)
            {
                BatchInclusion bi = biCandidates[i] as BatchInclusion;

                // Which section should this be added to?
                if (bi.Book.Equals("true"))
                {
                    // Abort if we're not suitable controlling BI
                    if (!bi.CacheResource.IsSuitableFor(Constants.JOB_TYPE_MULTIBOOK))
                    {
                        Log(Constants.DEBUG, "Initializing MultibookJob BI's. Cache Resource not suitable for " + bi.FileRequestID);
                        continue;
                    }

                    // The book BI is the controlling BI.
                    _multibookJob.SetControllingBI(ref bi);

                    // save it for step 2.
                    controllingBI = bi;
                }
            }

            // Step 2. Create the "book job" from this controlling BI.
            if (controllingBI == null | !controllingBI.CacheResource.IsSuitableFor(Constants.JOB_TYPE_BOOK))
            {
                Log(Constants.DEBUG, "Initializing BookJob BI's. Cache Resource not suitable for " + controllingBI.FileRequestID);
            }
            else
            {
                foreach (BatchInclusion bi in biCandidates)
                {
                    if (bi.Book.Equals("false"))
                    {
                        // The Meat. Create individual books.
                        BookJob aBookJob = new BookJob(ref logmsgs, outputPath, envPath, cachePath);
                        aBookJob.SetRequestXml(ref _requestXml);

                        // The book BI is the controlling BI.
                        aBookJob.SetControllingBI(controllingBI);

                        // We really should use the controlling BI to determine the sections.
                        // But for now, Hard code for FSCB!!
                        BatchInclusion biS1 = new BatchInclusion(controllingBI.FileRequestID + "-S1", controllingBI.Name, controllingBI.FileName, controllingBI.Book, controllingBI.DocumentCode, cacheManager.LoadFromCache(controllingBI.FileRequestID + "-S1"));
                        BatchInclusion biS3 = new BatchInclusion(controllingBI.FileRequestID + "-S3", controllingBI.Name, controllingBI.FileName, controllingBI.Book, controllingBI.DocumentCode, cacheManager.LoadFromCache(controllingBI.FileRequestID + "-S3"));
                        BatchInclusion biS5 = new BatchInclusion(controllingBI.FileRequestID + "-S5", controllingBI.Name, controllingBI.FileName, controllingBI.Book, controllingBI.DocumentCode, cacheManager.LoadFromCache(controllingBI.FileRequestID + "-S5"));
                        BatchInclusion biS6 = new BatchInclusion(controllingBI.FileRequestID + "-S6", controllingBI.Name, controllingBI.FileName, controllingBI.Book, controllingBI.DocumentCode, cacheManager.LoadFromCache(controllingBI.FileRequestID + "-S6"));
                        BatchInclusion biS7 = new BatchInclusion(controllingBI.FileRequestID + "-S7", controllingBI.Name, controllingBI.FileName, controllingBI.Book, controllingBI.DocumentCode, cacheManager.LoadFromCache(controllingBI.FileRequestID + "-S7"));

                        aBookJob.AddBatchInclusion(biS1, Constants.BOOK_SECTION_S1);
                        aBookJob.AddBatchInclusion(biS3, Constants.BOOK_SECTION_S3);
                        aBookJob.AddBatchInclusion(biS5, Constants.BOOK_SECTION_S5);
                        aBookJob.AddBatchInclusion(biS6, Constants.BOOK_SECTION_S6);
                        aBookJob.AddBatchInclusion(biS7, Constants.BOOK_SECTION_S7);

                        // Add this meat too. Compose by the meat's request ID.
                        aBookJob.AddBatchInclusion(bi, Constants.BOOK_SECTION_S4);
                        aBookJob.AddProperty(Constants.REQUEST_ID, bi.FileRequestID);
                        aBookJob.AddProperty(Constants.SINGLE_PDF, "true");
                        aBookJob.AddProperty(Constants.COMPRESS, "false");
                        aBookJob.AddProperty(Constants.SINGLE_PDF_FILE_NAME, "dummy");
                        aBookJob.AddProperty(Constants.COMPRESSED_FILE_NAME, "dummy");
                        aBookJob.AddProperty(Constants.CONTAINER_NAME, "dummy");
                        aBookJob.AddProperty(Constants.ACCOUNT_NAME, "dummy");
                        aBookJob.AddProperty(Constants.BLOB_NAME, "dummy");

                        // Give this book the meat's xml.
                        aBookJob.SetLinkedRequestFilename(bi.CacheResource.RequestXmlFileName);
                        // Add to the array for processing by entity.
                        IndividualBookJobs.Add(aBookJob);

                        // Add to job, as BatchGeneratedInclusion
                        BatchGeneratedInclusion bgi = new BatchGeneratedInclusion(bi.FileName, aBookJob.GetComposedPdfFileName());
                        _multibookJob.AddBatchGeneratedInclusion(ref bgi);
                    }
                }
            }
        }

        #endregion
    }
}