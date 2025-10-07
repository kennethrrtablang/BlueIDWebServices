using BlueIDWebServices.Code;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Xml;

namespace BlueIDWebServices.MRFPPublisher
{
    public class Entity
    {
        public string _outputPath;
        protected string _envPath;
        protected string _cachePath;
        protected XmlDocument _requestXml;

        protected ArrayList _logmsgs = new ArrayList();

        public Entity(XmlDocument requestXml, string outputPath, string envPath, string cachePath)
        {
            //if (!outputPath.EndsWith("/") && !outputPath.EndsWith("\\"))
            //    outputPath += "/";
            //if (!envPath.EndsWith("/") && !envPath.EndsWith("\\"))
            //    envPath += "/";
            //if (!cachePath.EndsWith("/") && !cachePath.EndsWith("\\"))
            //    cachePath += "/";

           // what happens if commented out below
            //if (!outputPath.EndsWith("/") && !outputPath.EndsWith("\\"))
            //    outputPath += "\\";
            //if (!envPath.EndsWith("/") && !envPath.EndsWith("\\"))
            //    envPath += "\\";
            //if (!cachePath.EndsWith("/") && !cachePath.EndsWith("\\"))
            //    cachePath += "\\";

            _requestXml = requestXml;
            _outputPath = outputPath;
            _envPath = envPath;
            _cachePath = cachePath;
        }

        public void Log(string level, string message)
        {
            _logmsgs.Add("[" + level + "]" + Code.Constants.TAB + DateTime.Now.ToString("HH:mm:ss.fff") + Code.Constants.TAB + message);
        }

        public string RequestID { get; protected set; }

        protected void CreateDirectories()
        {
            Utilities.CreateDirectory(Path.Combine(_outputPath, "controlfiles"));
            Utilities.CreateDirectory(Path.Combine(_outputPath, "ws-BatchRequest"));
            Utilities.CreateDirectory(Path.Combine(_outputPath, "ws-BatchRequest", "xml"));
            Utilities.CreateDirectory(Path.Combine(_outputPath, "ws-BatchRequest","debug"));
            Utilities.CreateDirectory(Path.Combine(_outputPath, "ws-CreateDocument","xml"));
            Utilities.CreateDirectory(Path.Combine(_outputPath, "ws-CreateDocument","debug"));
        }
    }
}