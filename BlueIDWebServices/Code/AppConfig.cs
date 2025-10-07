using System;

namespace BlueIDWebServices.Code
{
    public static class AppConfig
    {
        public static string EnvironmentBaseDirectory
        {
            get { return System.Configuration.ConfigurationManager.AppSettings["EnvironmentBaseDirectory"]; }
        }

        public static int TrackActivityFileMaximumLength
        {
            get { return Int32.Parse(System.Configuration.ConfigurationManager.AppSettings["TrackActivityFileMaximumLength"]); }
        }

        public static string ExStreamFilePath
        {
            get { return System.Configuration.ConfigurationManager.AppSettings["ExStreamFilePath"]; }
        }

        public static string ExStreamFilePathNew
        {
            get { return System.Configuration.ConfigurationManager.AppSettings["ExStreamFilePathNew"]; }
        }

  
        //public static string GhostScriptFilePath
        //{
        //    get { return System.Configuration.ConfigurationManager.AppSettings["GhostScriptFilePath"]; }
        //}

        //public static string NConvertFilePath
        //{
        //    get { return System.Configuration.ConfigurationManager.AppSettings["NConvertFilePath"]; }
        //}

        public static string PdfCompressorFilePath
        {
            get { return System.Configuration.ConfigurationManager.AppSettings["PdfCompressorFilePath"]; }
        }

        //public static string JavaFilePath
        //{
        //    get { return System.Configuration.ConfigurationManager.AppSettings["JavaFilePath"]; }
        //}

        public static string PdfInfoFilePath
        {
            get { return System.Configuration.ConfigurationManager.AppSettings["PdfInfoFilePath"]; }
        }

        public static bool DeleteChartLogFiles
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["DeleteChartLogFiles"]); }
        }

        public static bool DeleteDocumentLogFiles
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["DeleteDocumentLogFiles"]); }
        }

        public static bool DeletePackageLogFiles
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["DeletePackageLogFiles"]); }
        }

        public static bool DeleteBookLogFiles
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["DeleteBookLogFiles"]); }
        }

        public static bool ReportInZipEnabled
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["ReportInZipEnabled"]); }
        }

        public static bool EnableCompressor
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["EnableCompressor"]); }
        }

        public static bool PngChartEnabled
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["PngChartEnabled"]); }
        }

        public static int DeleteFilesAfterXDays
        {
            get { return Int32.Parse(System.Configuration.ConfigurationManager.AppSettings["DeleteFilesAfterXDays"]); }
        }

        public static bool CompressFiles
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["CompressFiles"]); }
        }

        public static bool DebugMode
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["DebugMode"]); }
        }

        public static bool ForceBatchesToUseNewExstreamVersion
        {
            get { return Boolean.Parse(System.Configuration.ConfigurationManager.AppSettings["ForceBatchesToUseNewExstreamVersion"]); }
        }
    }
}