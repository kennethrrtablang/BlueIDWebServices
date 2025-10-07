using System;
using System.IO;

namespace BlueIDWebServices.MRFPPublisher
{
    public class BatchAdditionalFile
    {
        #region Constructor

        public BatchAdditionalFile(string filename, string mimetype, string base64content)
        {
            FileName = filename;
            MimeType = mimetype;
            Base64Content = base64content;
            LocalFileName = String.Empty;
            IsSaved = false;
        }

        #endregion

        #region Public Properties

        public string MimeType { get; private set; }
        public string FileName { get; private set; }
        public string Base64Content { get; private set; }
        public string LocalFileName { get; private set; }
        public bool IsSaved { get; private set; }

        #endregion

        #region Public Methods

        public void SaveToDisk(string pathAndPrefix, ref string logmsg)
        {
            try
            {
                LocalFileName = pathAndPrefix + "." + FileName;
                File.WriteAllBytes(LocalFileName, Convert.FromBase64String(Base64Content));
                IsSaved = true;
            }
            catch (Exception ex)
            {
                logmsg = "Exception occured during BatchAdditionalFile SaveToDisk: " + ex.ToString();
                IsSaved = false;
            }
        }

        #endregion
    }
}