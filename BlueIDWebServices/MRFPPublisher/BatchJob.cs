using System;
using System.Collections;
using System.IO;

namespace BlueIDWebServices.MRFPPublisher
{
    public abstract class BatchJob : RunnableJob
    {
        #region Private Members

        private ArrayList _additionalFiles = new ArrayList();

        #endregion

        #region Constructor

        public BatchJob(ref ArrayList logmsgs, string outputPath, string envPath, string cachePath) 
            : base(ref logmsgs, outputPath, envPath, cachePath)
        {
        }

        #endregion

        #region Public Methods

        public void AddAdditionalFile(ref BatchAdditionalFile baf)
        {
            _additionalFiles.Add(baf);
        }

        #endregion

        #region Protected Methods

        protected void TrackFileOnDisk(CacheResource cacheRes)
        {
            if (cacheRes.PdfFileExists)
                TrackFileOnDisk(cacheRes.PdfFileName, Code.Constants.FILE_CATEGORY_CACHE);
            if (cacheRes.InfoFileExists)
                TrackFileOnDisk(cacheRes.InfoFileName, Code.Constants.FILE_CATEGORY_CACHE);
            if (cacheRes.RequestXmlFileExists)
                TrackFileOnDisk(cacheRes.RequestXmlFileName, Code.Constants.FILE_CATEGORY_CACHE);
            if (cacheRes.DefaultXmlFileExists)
                TrackFileOnDisk(cacheRes.DefaultXmlFileName, Code.Constants.FILE_CATEGORY_CACHE);
            //
        }

        protected string ClientReportFileName()
        {
            // Culture Code component
            string cultureCode = GetProperty(Code.Constants.CULTURE_CODE);
            if (cultureCode == null)
                cultureCode = String.Empty;
            else if ((cultureCode.ToLower().Contains("en")))
                cultureCode = "EN";
            else if ((cultureCode.ToLower().Contains("fr")))
                cultureCode = "FR";
            //

            // CreateDate component
            string createDate = GetProperty(Code.Constants.CREATE_DATE);
            if (createDate == null)
                createDate = String.Empty;
            else
            {
                // Apparently, i need .NET 4 to use a more elegant solution with DateTimeKind.Unspecified.
                // I will brute-force convert it.
                createDate = createDate.Replace("T", String.Empty).Replace("Z", String.Empty).Replace(":", String.Empty).Replace("-", String.Empty);
                if ((createDate.IndexOf(".") > 0))
                    createDate = createDate.Remove(createDate.IndexOf("."));
                //
            }

            // template layout commpont
            string templateLayout = GetProperty(Code.Constants.TEMPLATE_LAYOUT);
            if (templateLayout == null)
                templateLayout = String.Empty;
            //

            return "PAGECOUNT_" + templateLayout + "_" + cultureCode + "_" + createDate + ".txt";
        }

        protected ArrayList GetAdditionalFiles()
        {
            return _additionalFiles;
        }

        #endregion
    }
}