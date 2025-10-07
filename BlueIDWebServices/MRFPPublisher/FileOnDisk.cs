using System.IO;

namespace BlueIDWebServices.MRFPPublisher
{
    public class FileOnDisk
    {
        #region Public Properties

        public string FileName { get; private set; }
        public string Category { get; private set; }
        public bool Keep { get; private set; }
        public bool IsDeletable
        {
            get { return !Keep; }
        }

        #endregion

        #region Constructor

        public FileOnDisk(string filename, string category, bool keep)
        {
            FileName = filename;
            Category = category;
            Keep = keep;
        }

        #endregion

        #region Public Methods

        public void Cleanup()
        {
            if (!Keep && File.Exists(FileName))
                File.Delete(FileName);
            //
        }

        #endregion
    }
}