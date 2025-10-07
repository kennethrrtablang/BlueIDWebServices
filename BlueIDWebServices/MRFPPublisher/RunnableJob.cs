using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

namespace BlueIDWebServices.MRFPPublisher
{
    public abstract class RunnableJob
    {
        #region Private Members

        private ArrayList _logmsgs;

        #endregion

        #region Protected Members

        protected string _outputPath;
        protected string _envPath;
        protected string _cachePath;
        protected Hashtable _properties = new Hashtable();
        protected HashSet<FileOnDisk> _filesOnDisk = new HashSet<FileOnDisk>();

        #endregion

        #region Abstract Methods

        public abstract string GetJobType();

        #endregion

        #region Virtual Methods

        public virtual void WriteInputs()
        {
        }

        #endregion

        #region Constructor

        public RunnableJob(ref ArrayList logmsgs, string outputPath, string envPath, string cachePath)
        {
            _logmsgs = logmsgs;
            _outputPath = outputPath;
            _envPath = envPath;
            _cachePath = cachePath;
        }

        #endregion

        #region Public Methods

        public string GetProperty(string name)
        {
            return _properties[name].ToString();
        }

        public void AddProperty(string name, string value)
        {
            _properties[name] = value;
        }
        
        public void CleanupAll()
        {
            foreach (FileOnDisk fod in _filesOnDisk)
            {
                Log("Job", "Cleanup. " + fod.FileName);
                fod.Cleanup();
            }
        }

        public void Cleanup(string category)
        {
            foreach (FileOnDisk fod in _filesOnDisk)
                if (category.Equals(fod.Category))
                    fod.Cleanup();
            //
        }

        #endregion

        #region Protected Methods

        protected void Log(string level, string msg)
        {
            _logmsgs.Add("[" + level + "]" + Code.Constants.TAB + DateTime.Now.ToString("HH:mm:ss.fff") + Code.Constants.TAB + msg);
        }

        protected void TrackFileOnDisk(string filename, string category)
        {
            TrackFileOnDisk(filename, category, false);
        }

        protected void TrackFileOnDisk(string filename, string category, bool keep)
        {
            bool skipIt = false;
            foreach (FileOnDisk f in _filesOnDisk)
            {
                if (filename.Equals(f.FileName) & category.Equals(f.Category))
                {
                    skipIt = true;
                    break;
                }
            }

            if (!skipIt)
                _filesOnDisk.Add(new FileOnDisk(filename, category, keep));
            //
        }

        protected string ReadAdditionalParamsFromFile(string env, string controlFile)
        {
            string file = env + "additionalparam." + controlFile;
            if (File.Exists(file))
                return File.ReadAllText(file).Replace(Environment.NewLine, " ");
            else
                return String.Empty;
            //
        }

        #endregion
    }
}