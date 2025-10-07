using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.IO;

namespace BlueIDWebServices.MRFPPublisher
{
    public class TemplateDocument
    {
        #region Private Members

        private ArrayList _logmsgs;

        #endregion

        #region Protected Members

        protected string _language;
        protected string _layout;
        protected string _templateCode;
        protected string _masterFundCode;
        protected string _outputPath;
        protected string _envPath;

        protected ArrayList _textDocmapIDs;
        protected ArrayList _tableDocmapIDs;
        protected ArrayList _graphDocmapIDs;
        protected Hashtable _realTableColumns;

        #endregion

        #region Constructor

        public TemplateDocument(ref ArrayList logmsgs, string outputPath, string envPath)
        {
            _logmsgs = logmsgs;
            _outputPath = outputPath;
            _envPath = envPath;
        }

        #endregion

        #region Public Methods

        public void InitializeCoreMetaData(string language, string layout, string ttemplateCode, string masterFundCode, ref ArrayList textDocmapIDs, ref ArrayList tableDocmapIDs, ref ArrayList graphDocmapIDs, ref Hashtable realTableColumns)
        {
            _language = language;
            _layout = layout;
            _templateCode = ttemplateCode;
            _masterFundCode = masterFundCode;
            _textDocmapIDs = textDocmapIDs;
            _tableDocmapIDs = tableDocmapIDs;
            _graphDocmapIDs = graphDocmapIDs;
            _realTableColumns = realTableColumns;
        }

        #endregion

        #region Protected Methods

        protected void Log(string level, string msg)
        {
            _logmsgs.Add("[" + level + "]" + Code.Constants.TAB + msg);
        }

        protected string FindTemplate(string prefix, string extension)
        {
            // Evaluate a subdir based on the layout.
            string templatesDir = "Templates/";

            string subdir = String.Empty;
            // Parse the layout by the "-" character.
            string[] layoutSplit = Strings.Split(_layout, "-");
            if (layoutSplit.Length == 2)
                subdir = layoutSplit[1] + "/";
            //

            string subdirLayout = subdir + _layout + "/";

            // envPath -> has endslash ie: ENV_X/
            // subdir  -> has endslash ie: FF/
            // subdirLayout -> has endslash ie: FF/VPI-FF/
            // prefix  -> "default-template" or "driver-template"
            // templateCode -> number
            // extension -> has . ie: .xml, might have prefix Blackline.xml
            string layoutTemplateName = _envPath + templatesDir + subdirLayout + prefix + _templateCode + extension;

            if (File.Exists(layoutTemplateName))
            {
                Log(Code.Constants.DEBUG_TEMPLATE, "FindTemplate found " + layoutTemplateName);
                return layoutTemplateName;
            }

            string knownTemplateName = _envPath + templatesDir + subdir + prefix + _templateCode + extension;

            if (File.Exists(knownTemplateName))
            {
                Log(Code.Constants.DEBUG_TEMPLATE, "FindTemplate found " + knownTemplateName);
                return knownTemplateName;
            }

            // try without subdir
            string generalTemplateName = _envPath + templatesDir + prefix + _templateCode + extension;

            if (File.Exists(generalTemplateName))
            {
                Log(Code.Constants.DEBUG_TEMPLATE, "FindTemplate found " + generalTemplateName);
                return generalTemplateName;
            }

            // Previous logic.
            string defaultTemplateName = _envPath + prefix + _templateCode + extension;

            if (File.Exists(defaultTemplateName))
            {
                Log(Code.Constants.DEBUG_TEMPLATE, "FindTemplate found " + defaultTemplateName);
                return defaultTemplateName;
            }

            // Not found.
            Log(Code.Constants.SEVERE_TEMPLATE, "FindTemplate did not find a template.");
            return String.Empty;
        }

        #endregion
    }
}