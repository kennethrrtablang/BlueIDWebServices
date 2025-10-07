using System;
using System.IO;

namespace BlueIDWebServices.MRFPPublisher
{
    public class CacheResource
    {
        #region Constructors

        public CacheResource()
        {
        }

        public CacheResource(string pdfFileName, string infoFileName, string requestXmlFileName, string defaultXmlFileName)
        {
            PdfFileName = pdfFileName;
            InfoFileName = infoFileName;
            RequestXmlFileName = requestXmlFileName;
            DefaultXmlFileName = defaultXmlFileName;
        }

        #endregion

        #region Public Properties

        public string PdfFileName { get; set; }
        public string InfoFileName { get; set; }
        public string RequestXmlFileName { get; set; }
        public string DefaultXmlFileName { get; set; }

        #endregion

        #region Public Methods

        public bool PdfFileExists
        {
            get { return CheckIfFileExists(PdfFileName); }
        }

        public bool InfoFileExists
        {
            get { return CheckIfFileExists(InfoFileName); }
        }

        public bool RequestXmlFileExists
        {
            get { return CheckIfFileExists(RequestXmlFileName); }
        }

        public bool DefaultXmlFileExists
        {
            get { return CheckIfFileExists(DefaultXmlFileName); }
        }

        public string GetPagesInPDF()
        {
            return ParseValueFromInfoFile("0", "Pages:");
        }

        public string GetLayoutFromInfo()
        {
            return ParseValueFromInfoFile(String.Empty, "Layout:");
        }

        public string GetTemplateCodeFromInfo()
        {
            return ParseValueFromInfoFile(String.Empty, "TemplateCode:");
        }

        public bool IsSuitableFor(string job)
        {
            if (job.Equals(Code.Constants.JOB_TYPE_PACKAGE))
                return PdfFileExists;
            else if (job.Equals(Code.Constants.JOB_TYPE_BOOK) | job.Equals(Code.Constants.JOB_TYPE_MULTIBOOK))
                return PdfFileExists && InfoFileExists && RequestXmlFileExists && DefaultXmlFileExists && !GetPagesInPDF().Equals("0");
            else
                return false;
            //
        }

        #endregion

        #region Private Methods

        private string ParseValueFromInfoFile(string returnValueIfNotExists, string searchText)
        {
            if (!InfoFileExists)
                return returnValueIfNotExists;
            else
            {
                string infocontent = File.ReadAllText(InfoFileName);
                int startpos = infocontent.IndexOf(searchText, 1) + searchText.Length + 1;
                int endpos = infocontent.IndexOf(Environment.NewLine, startpos);
                if ((startpos == 0 || endpos == 0 || startpos > endpos))
                    return returnValueIfNotExists;
                //

                return infocontent.Substring(startpos, endpos - startpos).Trim();
            }
        }

        private bool CheckIfFileExists(string fileName)
        {
            if (fileName == null)
                return false;
            else
                return File.Exists(fileName);
            //
        }

        #endregion
    }
}