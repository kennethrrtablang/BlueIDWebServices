using BlueIDWebServices.Code;
using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class DocumentJob : RunnableJob
    {
        #region Private Members

        private ArrayList _graphsInputs = new ArrayList();

        #endregion

        #region Private Properties

        //private string DriverFileName { get { return _outputPath + "document/input/" + GetProperty(Constants.DOCUMENT_BASE_NAME) + ".driver.xml"; } }
        //private string RequestFileName { get { return _outputPath + "document/input/" + GetProperty(Constants.DOCUMENT_BASE_NAME) + ".request.xml"; } }
        //private string DefaultFileName { get { return _outputPath + "document/input/" + GetProperty(Constants.DOCUMENT_BASE_NAME) + ".default.xml"; } }
        //private string GraphsFileName { get { return _outputPath + "document/input/" + GetProperty(Constants.DOCUMENT_BASE_NAME) + ".graphs.txt"; } }
        //private string LogFileName { get { return _outputPath + "document/exstream/" + GetProperty(Constants.DOCUMENT_BASE_NAME) + ".log"; } }
        //private string TraceFileName { get { return _outputPath + "document/trace/" + GetProperty(Constants.DOCUMENT_BASE_NAME) + ".txt"; } }

        private string DriverFileName { get { return Path.Combine(_outputPath,  "document", "input" , GetProperty(Constants.DOCUMENT_BASE_NAME) + ".driver.xml"); } }
        private string RequestFileName { get { return Path.Combine(_outputPath, "document","input", GetProperty(Constants.DOCUMENT_BASE_NAME) + ".request.xml"); } }
        private string DefaultFileName { get { return Path.Combine(_outputPath, "document","input", GetProperty(Constants.DOCUMENT_BASE_NAME) + ".default.xml"); } }
        private string GraphsFileName { get { return Path.Combine(_outputPath, "document","input", GetProperty(Constants.DOCUMENT_BASE_NAME) + ".graphs.txt"); } }
        private string LogFileName { get { return Path.Combine(_outputPath, "document","exstream", GetProperty(Constants.DOCUMENT_BASE_NAME) + ".log"); } }
        private string TraceFileName { get { return Path.Combine(_outputPath, "document","trace", GetProperty(Constants.DOCUMENT_BASE_NAME) + ".txt"); } }


        #endregion

        #region Constructor

        public DocumentJob(ref ArrayList logmsgs, string outputPath, string envPath, string cachePath)
            : base(ref logmsgs, outputPath, envPath, cachePath)
        {
        }

        #endregion

        #region Public Properties

        public XmlDocument RequestXml { get; set; }
        public TemplateDocumentDefault DefaultTemplate { get; set; }
        public TemplateDocumentDriver DriverTemplate { get; set; }
        public string PdfFileName { get { return Path.Combine(_outputPath, "document", "output", GetProperty(Constants.DOCUMENT_BASE_NAME) + ".pdf"); } }
        public string CachePdfFileName { get { return Path.Combine(_cachePath, "pdf",  GetProperty(Constants.DOCUMENT_REQUEST_ID) + ".pdf"); } }
        public string CacheInfoFileName { get { return Path.Combine(_cachePath, "info", GetProperty(Constants.DOCUMENT_REQUEST_ID) + ".txt"); } }
        
        #endregion

        #region Public Methods

        public DocumentJob ShallowCopy()
        {
            Hashtable prop = (Hashtable)_properties.Clone();
            DocumentJob djob = (DocumentJob)MemberwiseClone();
            _properties = prop;
            return djob;
        }

        public void AddGraphInputColumns(string[] columns)
        {
            _graphsInputs.Add(columns);
        }

        #endregion

        #region Overrides

        public override void WriteInputs()
        {
            CreateDirectories();

            WriteRequest();
            WriteDriver();
            WriteDefault();
            WriteGraphsInputs();
            WriteTrace();
        }

        public override string GetJobType()
        {
            return Constants.JOB_TYPE_DOCUMENT;
        }

        #endregion

        #region Private Methods

        private void CreateDirectories()
        {
            //Utilities.CreateDirectory(_outputPath + "document");
            //Code.Utilities.CreateDirectory(_outputPath + "document/input");
            //Code.Utilities.CreateDirectory(_outputPath + "document/output");
            //Code.Utilities.CreateDirectory(_outputPath + "document/exstream");
            //Code.Utilities.CreateDirectory(_outputPath + "document/trace");


            Utilities.CreateDirectory(Path.Combine(_outputPath, "document"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "document", "input")); 
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "document", "output"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "document", "exstream")); 
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "document", "trace")); 


        }

        private void WriteRequest()
        {
            TrackFileOnDisk(RequestFileName, Code.Constants.FILE_CATEGORY_INPUT, true);

            try
            {
                using (StreamWriter sw = new StreamWriter(RequestFileName, false, Encoding.GetEncoding(1252)))
                    sw.Write(CleanRequestXml());
                //
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "WriteRequest Exception: " + ex.ToString());
            }
        }

        private string CleanRequestXml()
        {
            string payload = RequestXml.InnerXml;

            StringBuilder sb = new StringBuilder(payload.Length);
            try
            {
                for (int i = 0; i < payload.Length; i++)
                {
                    char c = payload[i];
                    int iv = Code.Utilities.RetAsciiCode(c);
                    if (iv > 127)
                    {
                        string htmlnum = "&#" + iv.ToString() + ";";
                        sb.Append(htmlnum);
                        Log(Code.Constants.DEBUG_JOB, "Cleaning character at position " + i.ToString() + ".  Converting Char " + c.ToString() + " to " + htmlnum);
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }

                payload = sb.ToString();
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "cleanRequestXml Exception: " + ex.ToString());
            }

            // Transform xml
            payload = payload.Replace("<PublisherRequest>", "<MRFPPublisherRequest>");
            payload = payload.Replace("<PublisherRequest ", "<MRFPPublisherRequest ");
            payload = payload.Replace("</PublisherRequest>", "</MRFPPublisherRequest>");
            payload = payload.Replace("<DocumentCode>", "<MasterFundCode>");
            payload = payload.Replace("</DocumentCode>", "</MasterFundCode>");

            return payload;
        }

        private void WriteDriver()
        {
            TrackFileOnDisk(DriverFileName, Code.Constants.FILE_CATEGORY_INPUT);
            DriverTemplate.WriteDriver(DriverFileName);
        }

        private void WriteDefault()
        {
            TrackFileOnDisk(DefaultFileName, Code.Constants.FILE_CATEGORY_INPUT);
            DefaultTemplate.WriteDefault(DefaultFileName);
        }

        private void WriteGraphsInputs()
        {
            try
            {
                TrackFileOnDisk(GraphsFileName, Code.Constants.FILE_CATEGORY_INPUT);

                using (StreamWriter sw = new StreamWriter(GraphsFileName, false, Encoding.GetEncoding(1252)))
                {
                    sw.Write("docmapID" + Code.Constants.TAB + "tifFile" + Code.Constants.TAB + "textAbove" + Code.Constants.TAB + "textBelow" + Code.Constants.TAB + "xNum" + Code.Constants.TAB + "yLT0" + Environment.NewLine);

                    int count = 0;
                    foreach (string[] columns in _graphsInputs)
                    {
                        try
                        {
                            sw.Write(columns[0] + Code.Constants.TAB 
                                   + columns[1] + Code.Constants.TAB 
                                   + columns[2] + Code.Constants.TAB 
                                   + columns[3] + Code.Constants.TAB 
                                   + columns[4] + Code.Constants.TAB 
                                   + columns[5] + Environment.NewLine);
                            count++;
                        }
                        catch (Exception ex)
                        {
                            Log(Code.Constants.DEBUG_JOB, "Exception when writing row for Graphs Inputs. " + ex.ToString());
                        }
                    }

                    if (count == 0)
                        sw.Write("X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Code.Constants.TAB + "X" + Environment.NewLine);
                    //

                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, ex.ToString());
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
                    sw.Write("pause" + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "WriteTrace Exception: " + ex.ToString());
            }
        }

        #endregion

        #region Public Methods
        
        public void CopyToCache()
        {
            string requestID = GetProperty(Constants.DOCUMENT_REQUEST_ID);

            //string cachePdfFileName = _cachePath + "pdf/" + requestID + ".pdf";
            //if (File.Exists(PdfFileName) & !File.Exists(cachePdfFileName))
            //    File.Copy(PdfFileName, cachePdfFileName);
            ////

            //string cacheRequestFileName = _cachePath + "xml/" + requestID + ".request.xml";
            //if (File.Exists(RequestFileName) & !File.Exists(cacheRequestFileName))
            //    File.Copy(RequestFileName, cacheRequestFileName);
            ////

            //string cacheDefaultFileName = _cachePath + "xml/" + requestID + ".default.xml";
            //if (File.Exists(DefaultFileName) & !File.Exists(cacheDefaultFileName))
            //    File.Copy(DefaultFileName, cacheDefaultFileName);



            string cachePdfFileName = Path.Combine(_cachePath , "pdf" , requestID + ".pdf");
            if (File.Exists(PdfFileName) & !File.Exists(cachePdfFileName))
                File.Copy(PdfFileName, cachePdfFileName);
            //

            string cacheRequestFileName = Path.Combine(_cachePath , "xml" , requestID + ".request.xml");
            if (File.Exists(RequestFileName) & !File.Exists(cacheRequestFileName))
                File.Copy(RequestFileName, cacheRequestFileName);
            //

            string cacheDefaultFileName = Path.Combine(_cachePath , "xml", requestID + ".default.xml");
            if (File.Exists(DefaultFileName) & !File.Exists(cacheDefaultFileName))
                File.Copy(DefaultFileName, cacheDefaultFileName);
        }
        
        public string ExstreamArgs()
        {
            string controlFile = Utilities.GetExstreamControlFilePath("document", GetProperty(Constants.DOCUMENT_TEMPLATE_CODE), _envPath);
            Log(Code.Constants.DEBUG_JOB, "Using template control file: " + controlFile);
            string controlArg = "-controlfile=" + Path.Combine( _envPath , controlFile);
            string filemapArg = "-filemap=DRIVER," + DriverFileName + " -filemap=REQUEST," + RequestFileName + " -filemap=DEFAULT," + DefaultFileName + " -filemap=GRAPHS," + GraphsFileName;
            string outputArg = "-filemap=SIMPLEX," + PdfFileName + " -filemap=DUPLEX,NUL";
            string msgArg = "-messagefile=" + LogFileName;

            TrackFileOnDisk(PdfFileName, Code.Constants.FILE_CATEGORY_OUTPUT);
            string addparam = ReadAdditionalParamsFromFile(_envPath, controlFile);

            return controlArg + " " + (addparam.Length > 0 ? addparam + " " : String.Empty) + filemapArg + " " + outputArg + " " + msgArg;
        }

        #endregion
    }
}